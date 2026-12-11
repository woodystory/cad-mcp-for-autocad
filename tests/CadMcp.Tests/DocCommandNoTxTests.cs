using CadMcp.Bridge.Commands;
using CadMcp.Bridge.Dispatch;
using CadMcp.Bridge.Execution;
using Xunit;

namespace CadMcp.Tests;

/// <summary>
/// SDP #54②（2026-12-11）——open_doc/new_doc/saveas_doc 不进事务特判回归锁。
/// 原缺陷：文档管理命令被通用直通段包进 Invoker.Invoke(tx=>TxFactory.Begin())，
/// Begin() 无活动文档即抛——open_doc 本来就是「获得活动文档」的命令，却因
/// 「没有活动文档」被拒（状态机倒置，开始页场景必现，十图实测实证）。
/// 修复：与 health 特判（M5-#44）同款——主线程执行但不进事务。
/// </summary>
public class DocCommandNoTxTests
{
    private sealed class FakeIdle : IIdleScheduler
    {
        public Action? Pending { get; private set; }
        public void OnIdle(Action work) => Pending = work;
        public void Reattach() { }
        public void Fire() => Pending?.Invoke();
    }

    private sealed class FakeTxFactory : ICadTransactionFactory
    {
        public int BeginCount;
        public ICadTransaction Begin() { BeginCount++; return new FakeTx(); }
    }

    private sealed class FakeTx : ICadTransaction
    {
        public T Run<T>(Func<T> work) => work();
        public void Commit() { }
        public void Rollback() { }
        public void Dispose() { }
    }

    private static Dictionary<string, IAcadCommand> BuildTable()
        => typeof(IAcadCommand).Assembly
            .GetTypes().Where(t => typeof(IAcadCommand).IsAssignableFrom(t) && !t.IsInterface)
            .Select(t => (IAcadCommand)Activator.CreateInstance(t)!)
            .ToDictionary(c => c.Name, c => c);

    [Fact]
    public void OpenDoc_NoActiveDocument_DoesNotEnterTransaction_And_ReachesCadOp()
    {
        // 核心回归：无活动文档（开始页）时 open_doc 必须抵达 CadOp（不因 TxFactory.Begin 抛「无活动文档」）
        var idle = new FakeIdle();
        var reached = false;
        var executor = new MainThreadExecutor(idle);
        var factory = new FakeTxFactory();
        var invoker = new DocumentInvoker(() => true);
        var ctx = new CadOpContext
        {
            Executor = executor,
            Invoker = invoker,
            TxFactory = factory,
            CadOp = (cmd, p) =>
            {
                reached = true;
                return new Dictionary<string, object> { ["opened"] = true, ["document_id"] = "E:\\x.dwg" };
            },
        };
        var d = new CommandDispatcher(BuildTable(), "tok-correct", ctx);
        executor.Initialize();

        var frame = """{"id":"t1","cmd":"open_doc","auth_token":"tok-correct","params":{"path":"E:\\x.dwg"}}""";
        var fireTask = System.Threading.Tasks.Task.Run(() => { Thread.Sleep(100); idle.Fire(); });
        var resp = d.Dispatch(frame);
        fireTask.Wait();

        Assert.True(resp.Ok, $"open_doc 应成功——实际 {resp.Error?.Code}: {resp.Error?.Message}");
        Assert.True(reached, "CadOp 未被调用——特判未生效");
        Assert.Equal(0, factory.BeginCount);   // 关键断言：不进事务
    }

    [Fact]
    public void NewDoc_Still_Treated_As_DocCommand_Path()
    {
        // new_doc 同款特判路径——CadOp 返回 queued 软提示也应成功回执
        var idle = new FakeIdle();
        var executor = new MainThreadExecutor(idle);
        var ctx = new CadOpContext
        {
            Executor = executor,
            Invoker = new DocumentInvoker(() => true),
            TxFactory = new FakeTxFactory(),
            CadOp = (cmd, p) => new Dictionary<string, object> { ["queued"] = true, ["note"] = "NEW 已入主线程队列（异步新建）" },
        };
        var d = new CommandDispatcher(BuildTable(), "tok-correct", ctx);
        executor.Initialize();

        var frame = """{"id":"t2","cmd":"new_doc","auth_token":"tok-correct","params":{}}""";
        var fireTask = System.Threading.Tasks.Task.Run(() => { Thread.Sleep(100); idle.Fire(); });
        var resp = d.Dispatch(frame);
        fireTask.Wait();

        Assert.True(resp.Ok, $"new_doc 应成功——实际 {resp.Error?.Code}: {resp.Error?.Message}");
    }
}
