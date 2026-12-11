using CadMcp.Bridge.Dispatch;
using CadMcp.Bridge.Execution;
using CadMcp.Shared.Envelope;
using Xunit;

namespace CadMcp.Tests;

/// <summary>M3.1-D1 · BatchExecutor 六禁/软提示/暂停态/resume</summary>
[Collection("BatchExecutor-Serial")]
public class BatchExecutorTests
{
    private static BatchExecutor NewExec(Func<string, Dictionary<string, object>, McpResponse>? single = null)
    {
        var exec = new BatchExecutor((cmd, p) => single?.Invoke(cmd, p).Result as Dictionary<string, object> ?? new Dictionary<string, object> { ["cmd"] = cmd });
        exec.SetSkipRunner(remaining => exec.Execute(remaining, (cmd, p) => exec.RunSinglePublic(cmd, p), () => new Dictionary<string, object>()));   // 闭包捕获 exec（已赋值）
        return exec;
    }

    [Fact]
    public void Preflight_Empty_Ops_Rejected() =>
        Assert.NotNull(NewExec().Preflight(new List<Dictionary<string, object>>()));

    [Fact]
    public void Preflight_Missing_Cmd_Rejected()
    {
        var ops = new List<Dictionary<string, object>> { new() };
        Assert.NotNull(NewExec().Preflight(ops));
    }

    [Theory]
    [InlineData("batch_execute")]
    [InlineData("resume_batch")]
    [InlineData("run_baked_tool")]
    [InlineData("read_dwg_offline")]
    [InlineData("run_lisp")]
    [InlineData("send_code")]
    public void Preflight_Six_Forbidden(string cmd)
    {
        var ops = new List<Dictionary<string, object>> { new() { ["cmd"] = cmd } };
        var err = NewExec().Preflight(ops);
        Assert.NotNull(err);
        Assert.Contains("禁令", err!.Message);
    }

    [Fact]
    public void Preflight_Legal_Ops_Pass()
    {
        var ops = new List<Dictionary<string, object>>
        {
            new() { ["cmd"] = "create_line", ["params"] = new Dictionary<string, object>() },
        };
        Assert.Null(NewExec().Preflight(ops));
    }

    [Fact]
    public void Execute_All_Success_Summary()
    {
        var ops = new List<Dictionary<string, object>>
        {
            new() { ["cmd"] = "create_line", ["params"] = new Dictionary<string, object>() },
            new() { ["cmd"] = "create_circle", ["params"] = new Dictionary<string, object>() },
        };
        var r = NewExec().Execute(ops, (cmd, p) => new Dictionary<string, object>(), () => new Dictionary<string, object>());
        Assert.True(r.Ok);
        Assert.Equal("completed", ((Dictionary<string, object>)r.Result!)["status"]);
        Assert.Equal(2, ((Dictionary<string, object>)r.Result!)["total"]);
    }

    [Fact]
    public void Execute_SoftLimit_Warning_Not_Reject()
    {
        // 501 op 全成功——回执附 warning 不硬拒
        var ops = new List<Dictionary<string, object>>();
        for (var i = 0; i < 501; i++) ops.Add(new Dictionary<string, object> { ["cmd"] = "noop_test" });
        var r = NewExec().Execute(ops, (cmd, p) => new Dictionary<string, object>(), () => new Dictionary<string, object>());
        Assert.True(r.Ok);
        var result = (Dictionary<string, object>)r.Result!;
        Assert.True(((List<string>)result["warnings"]).Count > 0, "超 500 应附 warning");
    }

    [Fact]
    public void Execute_Hard_Fail_Pauses_With_Options()
    {
        var calls = 0;
        var exec = NewExec((cmd, p) =>
        {
            calls++;
            if (calls == 2) throw new InvalidOperationException("第 2 项爆炸");
            return new McpResponse { Id = "", Ok = true, Result = new Dictionary<string, object>() };
        });
        // 用例修正（第 1 轮纪律：预计结果先于执行）——原版误用 NewExec()（无注入，全成功不会暂停）
        var ops = new List<Dictionary<string, object>>
        {
            new() { ["cmd"] = "a1" }, new() { ["cmd"] = "a2" }, new() { ["cmd"] = "a3" },
        };
        var r = exec.Execute(ops, (cmd, p) => exec.RunSinglePublic(cmd, p), () => new Dictionary<string, object>());
        var batch = (Dictionary<string, object>)((Dictionary<string, object>)r.Result!)["batch"];
        Assert.Equal("paused", batch["status"]);
        Assert.Equal(1, batch["completed"]);
        Assert.NotNull(BatchExecutor.CurrentPaused);
        Assert.Equal(1, BatchExecutor.CurrentPaused!.RemainingOps.Count);   // 3 项失败在 idx1 → 剩 1
    }

    [Fact]
    public void Resume_Skip_Continues_Remaining()
    {
        var exec = NewExec((cmd, p) =>
            cmd == "boom"
                ? throw new InvalidOperationException("boom")
                : new McpResponse { Id = "", Ok = true, Result = new Dictionary<string, object>() });
        var ops = new List<Dictionary<string, object>> { new() { ["cmd"] = "ok1" }, new() { ["cmd"] = "boom" }, new() { ["cmd"] = "ok2" } };
        Func<string, Dictionary<string, object>, Dictionary<string, object>> stepFn = (cmd, p) => exec.RunSinglePublic(cmd, p);
        Func<Dictionary<string, object>> capFn = () => new Dictionary<string, object>();
        exec.Execute(ops, stepFn, capFn);   // 暂停在 boom（index 1）
        var batchId = BatchExecutor.CurrentPaused!.BatchId;
        McpResponse r;
        try { r = exec.Resume(batchId, "skip"); }
        catch (NullReferenceException nre) { throw new Exception("Resume NullRef 堆栈: " + nre.StackTrace); }
        Assert.True(r.Ok);
        var result = (Dictionary<string, object>)r.Result!;
        Assert.Equal("completed", result["status"]);   // 剩余 ok2 完成
        Assert.Equal(0, (int)result["failed"]!);
    }

    [Fact]
    public void Resume_Rollback_Notes_Undo()
    {
        var exec = NewExec();
        var ops = new List<Dictionary<string, object>> { new() { ["cmd"] = "x" }, new() { ["cmd"] = "boom" } };
        var bad = NewExec((cmd, p) => cmd == "boom" ? throw new InvalidOperationException("e") : new McpResponse { Id = "", Ok = true, Result = new Dictionary<string, object>() });
        bad.Execute(ops, (cmd, p) => bad.RunSinglePublic(cmd, p), () => new Dictionary<string, object>());
        var batchId = BatchExecutor.CurrentPaused!.BatchId;
        var r = exec.Resume(batchId, "rollback");
        var result = (Dictionary<string, object>)r.Result!;
        Assert.Contains("UNDO", result["note"].ToString()!);
    }

    [Fact]
    public void Resume_Stop_Keeps_Completed()
    {
        var bad = NewExec((cmd, p) => cmd == "boom" ? throw new InvalidOperationException("e") : new McpResponse { Id = "", Ok = true, Result = new Dictionary<string, object>() });
        bad.Execute(new List<Dictionary<string, object>> { new() { ["cmd"] = "a" }, new() { ["cmd"] = "boom" } }, (cmd, p) => bad.RunSinglePublic(cmd, p), () => new Dictionary<string, object>());
        var batchId = BatchExecutor.CurrentPaused!.BatchId;
        var r = bad.Resume(batchId, "stop");
        var result = (Dictionary<string, object>)r.Result!;
        Assert.Contains("保留已完成", result["note"].ToString()!);
    }

    [Fact]
    public void Resume_Wrong_BatchId_Rejected()
    {
        var bad = NewExec((cmd, p) => cmd == "boom" ? throw new InvalidOperationException("e") : new McpResponse { Id = "", Ok = true, Result = new Dictionary<string, object>() });
        bad.Execute(new List<Dictionary<string, object>> { new() { ["cmd"] = "boom" } }, (cmd, p) => bad.RunSinglePublic(cmd, p), () => new Dictionary<string, object>());
        var r = bad.Resume("wrong-id", "skip");
        Assert.False(r.Ok);
    }

    // ===== SDP #50 C 件：batch 只读 op（六禁不含 query_entities/get_entity 等 C 族命令——能力存在且需测试锚定）=====

    [Fact]
    public void Execute_ReadOnly_Ops_Mixed_Pass_With_Results()
    {
        // 只读 op 与写 op 混排：只读项走同一 CadOp 分发表返回真数据，不产生变更
        var readOnlyData = new Dictionary<string, object>
        {
            ["entities"] = new List<Dictionary<string, object>>
            {
                new() { ["handle"] = "2A1", ["entity"] = "Line" },
                new() { ["handle"] = "2A2", ["entity"] = "Circle" },
            },
            ["count"] = 2L,
        };
        var exec = NewExec((cmd, p) =>
            cmd == "query_entities"
                ? new McpResponse { Id = "", Ok = true, Result = readOnlyData }
                : new McpResponse { Id = "", Ok = true, Result = new Dictionary<string, object>() });
        var ops = new List<Dictionary<string, object>>
        {
            new() { ["cmd"] = "query_entities", ["params"] = new Dictionary<string, object> { ["layer"] = "E-POWER" } },
            new() { ["cmd"] = "get_entity", ["params"] = new Dictionary<string, object> { ["handle"] = "2A1" } },
            new() { ["cmd"] = "create_line", ["params"] = new Dictionary<string, object>() },
        };
        Assert.Null(exec.Preflight(ops));   // 只读 op 不在六禁——preflight 通过
        var r = exec.Execute(ops, (cmd, p) => exec.RunSinglePublic(cmd, p), () => new Dictionary<string, object>());
        Assert.True(r.Ok);
        var payload = (Dictionary<string, object>)r.Result!;
        Assert.Equal("completed", payload["status"]);
        Assert.Equal(3, payload["total"]);
        var results = (List<Dictionary<string, object>>)payload["results"];
        var readOnlyItem = results.First(i => (string)i["cmd"] == "query_entities");
        Assert.Equal("ok", readOnlyItem["status"]);
        Assert.Equal(2L, ((Dictionary<string, object>)readOnlyItem["result"])["count"]);   // 只读项回执带真数据
    }

    [Fact]
    public void Execute_ReadOnly_Ops_No_Handle_No_Rollback_Entry()
    {
        // 只读 op 无 handle 产出 → snapshot 空串不进 _currentHandles（删除式回退只撤写项）
        var exec = NewExec((cmd, p) =>
            cmd == "query_entities"
                ? new McpResponse { Id = "", Ok = true, Result = new Dictionary<string, object>() }
                : new McpResponse { Id = "", Ok = true, Result = new Dictionary<string, object> { ["handle"] = "2B1" } });
        var ops = new List<Dictionary<string, object>>
        {
            new() { ["cmd"] = "query_entities", ["params"] = new Dictionary<string, object>() },
            new() { ["cmd"] = "query_entities", ["params"] = new Dictionary<string, object>() },
            new() { ["cmd"] = "create_line", ["params"] = new Dictionary<string, object>() },
        };
        var r = exec.Execute(ops, (cmd, p) => exec.RunSinglePublic(cmd, p), () => new Dictionary<string, object>());
        var payload = (Dictionary<string, object>)r.Result!;
        var results = (List<Dictionary<string, object>>)payload["results"];
        // 只读项 snapshot 为空串（result 无 handle 键）；写项 snapshot 收集 handle
        Assert.Equal("", results[0]["snapshot"]);
        Assert.Equal("", results[1]["snapshot"]);
        Assert.Equal("2B1", results[2]["snapshot"]);
    }
}
