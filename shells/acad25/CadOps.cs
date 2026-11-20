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
            _ => throw new NotSupportedException($"命令 {cmd} 的真实现未就绪（M2.3/M3.1）"),
        };
    }

    private static object CreateLine(Dictionary<string, object> p)
    {
        var x1 = GetDouble(p, "p1", "x");
        var y1 = GetDouble(p, "p1", "y");
        var x2 = GetDouble(p, "p2", "x");
        var y2 = GetDouble(p, "p2", "y");

        var doc = Application.DocumentManager.MdiActiveDocument
                  ?? throw new InvalidOperationException("无活动文档");
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction
                 ?? throw new InvalidOperationException("无活动事务——画线必须在事务内");

        doc.Editor.Command("_.UNDO", "_MARK");      // M1.7-C5：UNDO MARK（文档上下文内·连续事务不合并）——v1.0 实测：Idle 触发的 Editor.Command 需在主线程有效上下文
        var line = new Line(new Point3d(x1, y1, 0), new Point3d(x2, y2, 0));
        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
        var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForWrite);
        var id = ms.AppendEntity(line);
        tr.AddNewlyCreatedDBObject(line, true);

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
