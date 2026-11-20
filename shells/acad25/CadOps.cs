using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;
using Autodesk.AutoCAD.Geometry;

namespace AcadShell;

/// <summary>SDP §7.1.6 壳④ — 真 CadOp 回调（M1.7-D3）：create_line 画线（真事务内）</summary>
public static class CadOps
{
    /// <summary>CAD 操作路由（cmd → 真实现；M2.3/M3.1 逐条补齐）</summary>
    public static object Execute(string cmd, Dictionary<string, object> p)
    {
        return cmd switch
        {
            "create_line" => CreateLine(p),
            "health" => HealthRead(p),
            _ => throw new NotSupportedException($"命令 {cmd} 的真实现未就绪（M2.3/M3.1）"),
        };
    }

    /// <summary>收敛批项 1 — health 真值读取（身份戳+pid+图指纹——⑭对账真值源）</summary>
    private static object HealthRead(Dictionary<string, object> p)
    {
        var doc = Application.DocumentManager.MdiActiveDocument;
        return new Dictionary<string, object>
        {
            ["ok"] = true,
            ["pid"] = Environment.ProcessId,
            ["document_id"] = doc?.Name ?? "(无活动文档)",
            ["acad_version"] = "acad25",
        };
    }

    private static object CreateLine(Dictionary<string, object> p)
    {
        var x1 = GetDouble(p, "p1", "x");
        var y1 = GetDouble(p, "p1", "y");
        var x2 = GetDouble(p, "p2", "x");
        var y2 = GetDouble(p, "p2", "y");

        CadMcp.Bridge.Transport.LoopLog.Write("CadOps: 取文档");
        var doc = Application.DocumentManager.MdiActiveDocument
                  ?? throw new InvalidOperationException("无活动文档");
        CadMcp.Bridge.Transport.LoopLog.Write("CadOps: TopTransaction 检查");
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction
                 ?? throw new InvalidOperationException("无活动事务——画线必须在事务内");
        CadMcp.Bridge.Transport.LoopLog.Write("CadOps: 构造 Line");

        var line = new Line(new Point3d(x1, y1, 0), new Point3d(x2, y2, 0));
        CadMcp.Bridge.Transport.LoopLog.Write("CadOps: BlockTable");
        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
        CadMcp.Bridge.Transport.LoopLog.Write("CadOps: ModelSpace");
        var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
        CadMcp.Bridge.Transport.LoopLog.Write("CadOps: AppendEntity");
        var id = ms.AppendEntity(line);
        CadMcp.Bridge.Transport.LoopLog.Write("CadOps: AddNewlyCreatedDBObject");
        tr.AddNewlyCreatedDBObject(line, true);
        CadMcp.Bridge.Transport.LoopLog.Write("CadOps: 完成");
        // D-3 实测注入点：force_fail=true → 事务内异常 → 触发 Rollback（验证 UNDO 零痕迹）
        if (p.TryGetValue("force_fail", out var ff) && ((System.Text.Json.JsonElement)ff).GetBoolean())
        {
            CadMcp.Bridge.Transport.LoopLog.Write("CadOps: force_fail 触发——事务内抛异常");
            throw new InvalidOperationException("D-3 测试注入：事务内失败");
        }

        return new Dictionary<string, object>
        {
            ["handle"] = line.Handle.ToString(),
            ["entity"] = "Line",
        };
    }

    /// <summary>嵌套取值：params.point.x——JsonElement/Dictionary 双态兼容</summary>
    private static double GetDouble(Dictionary<string, object> p, string outer, string inner)
    {
        if (!p.TryGetValue(outer, out var v)) throw new ArgumentException($"缺少参数 {outer}");
        if (v is System.Text.Json.JsonElement je)
        {
            if (je.ValueKind == System.Text.Json.JsonValueKind.Object)
                return je.GetProperty(inner).GetDouble();
            return je.GetDouble();
        }
        if (v is Dictionary<string, object> d && d.TryGetValue(inner, out var inner2))
            return Convert.ToDouble(inner2);
        throw new ArgumentException($"参数 {outer}.{inner} 类型异常");
    }
}
