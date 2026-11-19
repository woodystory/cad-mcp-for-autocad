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
        var p1 = (Dictionary<string, object>)p["p1"];
        var p2 = (Dictionary<string, object>)p["p2"];
        var x1 = GetDouble(p1, "x");
        var y1 = GetDouble(p1, "y");
        var x2 = GetDouble(p2, "x");
        var y2 = GetDouble(p2, "y");

        var doc = Application.DocumentManager.MdiActiveDocument
                  ?? throw new InvalidOperationException("无活动文档");
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction
                 ?? throw new InvalidOperationException("无活动事务——画线必须在事务内");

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

    private static double GetDouble(Dictionary<string, object> p, string key)
    {
        if (!p.TryGetValue(key, out var v)) throw new ArgumentException($"缺少参数 {key}");
        if (v is System.Text.Json.JsonElement je) return je.GetDouble();
        return Convert.ToDouble(v);
    }
}
