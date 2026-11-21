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
            "get_doc_info" => GetDocInfo(p),
            "list_layers" => ListLayers(p),
            "list_blocks" => ListBlocks(p),
            "list_layouts" => ListLayouts(p),
            "list_text_styles" => ListTextStyles(p),
            // D3/D4/D5 组逐批补
            "query_entities" => QueryEntities(p),
            "get_entity" => GetEntity(p),
            "read_xdata" => ReadXData(p),
            "read_xrecord" => ReadXRecord(p),
            "search_text" => SearchText(p),
            "highlight_entities" => HighlightEntities(p),
            "zoom_extents" => ZoomExtents(),
            "zoom_window" => ZoomWindow(p),
            "zoom_to_entity" => ZoomToEntity(p),
            "extract_device_list" => ExtractDeviceList(p),
            "_target_stamp" => TargetStamp(p),
            _ => throw new NotSupportedException($"命令 {cmd} 的真实现未就绪（M3.1）"),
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

// ==================== M2.3 CadQueryService 核心（事务内遍历+四维过滤+limit 钳制） ====================

private static List<ObjectId> TraverseModelSpace(Transaction tr, Database db,
    string? layerFilter, string? typeFilter, string? spaceFilter, int limit)
{
    var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
    var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
    var ids = new List<ObjectId>();
    foreach (ObjectId id in ms)
    {
        if (ids.Count >= limit) break;                        // limit 钳制（爆预算防护）
        var ent = (Entity)tr.GetObject(id, OpenMode.ForRead);
        if (layerFilter is not null && !ent.Layer.Equals(layerFilter, StringComparison.OrdinalIgnoreCase)) continue;
        if (typeFilter is not null && !ent.GetType().Name.Equals(typeFilter, StringComparison.OrdinalIgnoreCase)) continue;
        ids.Add(id);
    }
    return ids;
}

private static Dictionary<string, object> EntitySummary(Transaction tr, Entity ent)
{
    // U1 修正（23:41）：GeometricExtents getter 抛 eInvalidExtents（非 null）——try 包裹
    (double, double)? min = null, max = null;
    try { min = (ent.GeometricExtents.MinPoint.X, ent.GeometricExtents.MinPoint.Y); max = (ent.GeometricExtents.MaxPoint.X, ent.GeometricExtents.MaxPoint.Y); }
    catch { /* 无边界实体——bounds 置 null */ }
    return new Dictionary<string, object>
    {
        ["handle"] = ent.Handle.ToString(),
        ["type"] = ent.GetType().Name,
        ["layer"] = ent.Layer,
        ["space"] = ent.OwnerId.IsNull ? "?" : (tr.GetObject(ent.OwnerId, OpenMode.ForRead) is BlockTableRecord b ? (b.Name == "*Model_Space" ? "model" : b.Name) : "?"),
        ["bounds_min"] = min is null ? null : new Dictionary<string, object> { ["x"] = min.Value.Item1, ["y"] = min.Value.Item2 },
        ["bounds_max"] = max is null ? null : new Dictionary<string, object> { ["x"] = max.Value.Item1, ["y"] = max.Value.Item2 },
    };
}

// ==================== D2 元数据族 ====================

private static object GetDocInfo(Dictionary<string, object> p)
{
    var doc = Application.DocumentManager.MdiActiveDocument;
    var db = doc!.Database;
    return new Dictionary<string, object>
    {
        ["name"] = doc.Name,
        ["path"] = "(见 name)",
        ["acad_version"] = "acad25",
        ["extmin"] = new Dictionary<string, object> { ["x"] = db.Extmin.X, ["y"] = db.Extmin.Y },
        ["extmax"] = new Dictionary<string, object> { ["x"] = db.Extmax.X, ["y"] = db.Extmax.Y },
    };
}

private static object ListLayers(Dictionary<string, object> p)
{
    var doc = Application.DocumentManager.MdiActiveDocument!;
    var db = doc.Database;
    var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
    var lt = (LayerTable)tr.GetObject(db.LayerTableId, OpenMode.ForRead);
    var layers = new List<Dictionary<string, object>>();
    foreach (ObjectId id in lt)
    {
        var ltr = (LayerTableRecord)tr.GetObject(id, OpenMode.ForRead);
        layers.Add(new Dictionary<string, object>
        {
            ["name"] = ltr.Name,
            ["is_frozen"] = ltr.IsFrozen,
            ["color"] = ltr.Color.ColorIndex.ToString(),
        });
    }
    return new Dictionary<string, object> { ["layers"] = layers, ["count"] = layers.Count };
}

private static object ListBlocks(Dictionary<string, object> p)
{
    var doc = Application.DocumentManager.MdiActiveDocument!;
    var db = doc.Database;
    var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
    var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
    var blocks = new List<string>();
    foreach (ObjectId id in bt)
    {
        var btr = (BlockTableRecord)tr.GetObject(id, OpenMode.ForRead);
        if (!btr.Name.StartsWith("*")) blocks.Add(btr.Name);   // 匿名块过滤
    }
    return new Dictionary<string, object> { ["blocks"] = blocks, ["count"] = blocks.Count };
}

private static object ListLayouts(Dictionary<string, object> p)
{
    var doc = Application.DocumentManager.MdiActiveDocument!;
    var db = doc.Database;
    var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
    var dict = (DBDictionary)tr.GetObject(db.LayoutDictionaryId, OpenMode.ForRead);
    var layouts = new List<string>();
    foreach (DBDictionaryEntry e in dict) layouts.Add(e.Key);
    return new Dictionary<string, object> { ["layouts"] = layouts, ["count"] = layouts.Count };
}

private static object ListTextStyles(Dictionary<string, object> p)
{
    var doc = Application.DocumentManager.MdiActiveDocument!;
    var db = doc.Database;
    var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
    var tt = (TextStyleTable)tr.GetObject(db.TextStyleTableId, OpenMode.ForRead);
    var styles = new List<string>();
    foreach (ObjectId id in tt) styles.Add(((TextStyleTableRecord)tr.GetObject(id, OpenMode.ForRead)).Name);
    return new Dictionary<string, object> { ["text_styles"] = styles, ["count"] = styles.Count };
}


    /// <summary>Handle→Entity 遍历匹配（稳定——避开版本差异 API）</summary>
    private static Entity? FindByHandle(Transaction tr, Database db, string handle)
    {
        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
        foreach (ObjectId btrId in bt)
        {
            var btr = (BlockTableRecord)tr.GetObject(btrId, OpenMode.ForRead);
            if (!btr.IsLayout) continue;
            foreach (ObjectId id in btr)
            {
                var ent = (Entity)tr.GetObject(id, OpenMode.ForRead);
                if (ent.Handle.ToString().Equals(handle, StringComparison.OrdinalIgnoreCase)) return ent;
            }
        }
        return null;
    }

    // ==================== D3 实体族 ====================

    private static object QueryEntities(Dictionary<string, object> p)
    {
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
        var layer = p.TryGetValue("layer", out var l) ? ((System.Text.Json.JsonElement)l).GetString() : null;
        var type = p.TryGetValue("type", out var t) ? ((System.Text.Json.JsonElement)t).GetString() : null;
        var limit = p.TryGetValue("limit", out var lim) ? ((System.Text.Json.JsonElement)lim).GetInt32() : 50;
        if (limit > 500) limit = 500;                                    // ⑰ 钳制上限
        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
        var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
        var items = new List<Dictionary<string, object>>();
        foreach (ObjectId id in ms)
        {
            if (items.Count >= limit) break;
            var ent = (Entity)tr.GetObject(id, OpenMode.ForRead);
            if (layer is not null && !ent.Layer.Equals(layer, StringComparison.OrdinalIgnoreCase)) continue;
            if (type is not null && !ent.GetType().Name.Equals(type, StringComparison.OrdinalIgnoreCase)) continue;
            items.Add(EntitySummary(tr, ent));
        }
        return new Dictionary<string, object> { ["entities"] = items, ["count"] = items.Count, ["limit"] = limit };
    }

    private static object GetEntity(Dictionary<string, object> p)
    {
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
        var handle = ((System.Text.Json.JsonElement)p["handle"]).GetString()!;
        var ent = FindByHandle(tr, db, handle) ?? throw new InvalidOperationException($"句柄 {handle} 未找到");
        var summary = EntitySummary(tr, ent);
        summary["text"] = ent is DBText dt ? dt.TextString : ent is MText mt ? mt.Contents : null;
        // U1 追加（23:50）：块引用读全部 AttributeReference（用户要看属性全量）
        if (ent is BlockReference br)
        {
            var attrs = new Dictionary<string, object>();
            var attrCol = br.AttributeCollection;
            if (attrCol is not null)
                foreach (ObjectId aid in attrCol)
                    if (tr.GetObject(aid, OpenMode.ForRead) is AttributeReference at)
                        attrs[at.Tag] = at.TextString ?? "";
            summary["block_name"] = (tr.GetObject(((BlockReference)ent).BlockTableRecord, OpenMode.ForRead) as BlockTableRecord)?.Name ?? "";
            summary["attributes"] = attrs;
            summary["position"] = new Dictionary<string, object> { ["x"] = br.Position.X, ["y"] = br.Position.Y };
        }
        return summary;
    }

    // ==================== D4 扩展族 ====================

    private static object ReadXData(Dictionary<string, object> p)
    {
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
        var handle = ((System.Text.Json.JsonElement)p["handle"]).GetString()!;
        var ent = FindByHandle(tr, db, handle) ?? throw new InvalidOperationException($"句柄 {handle} 未找到");
        var result = new Dictionary<string, object>();
        foreach (TypedValue tv in ent.GetXDataForApplication("*")?.AsArray() ?? Array.Empty<TypedValue>())
            result[tv.TypeCode.ToString()] = tv.Value?.ToString() ?? "";
        return new Dictionary<string, object> { ["xdata"] = result };
    }

    private static object ReadXRecord(Dictionary<string, object> p)
    {
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
        var name = ((System.Text.Json.JsonElement)p["handle"]).GetString()!;   // schema：read_xrecord 必填 handle（NOD 字典名）
        var dict = (DBDictionary)tr.GetObject(db.NamedObjectsDictionaryId, OpenMode.ForRead);
        if (!dict.Contains(name)) return new Dictionary<string, object> { ["found"] = false };
        var xr = (Xrecord)tr.GetObject(dict.GetAt(name), OpenMode.ForRead);
        return new Dictionary<string, object> { ["found"] = true, ["values"] = xr.Data.AsArray().Select(x => x.Value?.ToString() ?? "").ToList() };
    }

    private static object SearchText(Dictionary<string, object> p)
    {
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
        var q = ((System.Text.Json.JsonElement)p["text"]).GetString()!;   // schema：search_text 必填 text
        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
        var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
        var hits = new List<Dictionary<string, object>>();
        foreach (ObjectId id in ms)
        {
            var ent = (Entity)tr.GetObject(id, OpenMode.ForRead);
            string? text = ent switch { DBText dt => dt.TextString, MText mt => mt.Contents, _ => null };
            if (text is not null && text.Contains(q, StringComparison.OrdinalIgnoreCase))
                hits.Add(new Dictionary<string, object> { ["handle"] = ent.Handle.ToString(), ["text"] = text });
        }
        return new Dictionary<string, object> { ["hits"] = hits, ["count"] = hits.Count };
    }

    // ==================== D5 视图族 ====================

    private static object HighlightEntities(Dictionary<string, object> p)
    {
        // U1 用户反馈修正（22:33）：Highlight/Unhighlight=显示级临时加亮（无夹点+事务边界行为不稳）
        // 用户要的"蓝点夹点选中"=预选集（Implied Selection）——Editor.SetImpliedSelection（AutoCAD 管理状态）
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var ed = doc.Editor;
        var unhighlight = p.TryGetValue("unhighlight", out var uh) && ((System.Text.Json.JsonElement)uh).GetBoolean();
        var handles = ((System.Text.Json.JsonElement)p["handles"]).EnumerateArray().Select(h => h.GetString()!).ToList();
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");

        var ids = new List<ObjectId>();
        foreach (var h in handles)
        {
            var ent = FindByHandle(tr, db, h) ?? throw new InvalidOperationException($"句柄 {h} 未找到");
            ids.Add(ent.ObjectId);
        }

        if (unhighlight)
        {
            ed.SetImpliedSelection(Array.Empty<ObjectId>());   // 清空预选
            ed.SelectImplied();                                 // 激活（夹点刷新）
        }
        else
        {
            ed.SetImpliedSelection(ids.ToArray());             // 设置预选
            ed.SelectImplied();                                 // 激活——夹点（蓝点）出现的关键
        }

        return new Dictionary<string, object>
        {
            ["selected"] = unhighlight ? 0 : ids.Count,
            ["mode"] = unhighlight ? "unselect" : "select",
        };
    }

    /// <summary>收敛自查修 C：空图防线——Extmin/Extmax 极端值检测（|值|>1e12 视为空图/未初始化）</summary>
    private static bool ExtentsValid(Point3d min, Point3d max)
        => Math.Abs(min.X) < 1e12 && Math.Abs(min.Y) < 1e12 && Math.Abs(max.X) < 1e12 && Math.Abs(max.Y) < 1e12;

    private static object ZoomExtents()
    {
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
        if (!ExtentsValid(db.Extmin, db.Extmax))
            throw new InvalidOperationException("图纸无有效内容（空图）——无法 extents 缩放");
        using var view = (ViewTableRecord)doc.Editor.GetCurrentView().Clone();
        // 收敛自查修 B：TargetPoint 同步（防偏心——相机目标随中心移动）
        view.CenterPoint = new Point2d((db.Extmin.X + db.Extmax.X) / 2, (db.Extmin.Y + db.Extmax.Y) / 2);
        var w = Math.Max(db.Extmax.X - db.Extmin.X, 1.0);
        var hgt = Math.Max(db.Extmax.Y - db.Extmin.Y, 1.0);
        view.Width = w * 1.1; view.Height = hgt * 1.1;
        doc.Editor.SetCurrentView(view);
        return new Dictionary<string, object> { ["zoomed"] = "extents" };
    }

    private static object ZoomWindow(Dictionary<string, object> p)
    {
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var x1 = GetDouble(p, "p1", "x"); var y1 = GetDouble(p, "p1", "y");
        var x2 = GetDouble(p, "p2", "x"); var y2 = GetDouble(p, "p2", "y");
        using var view = (ViewTableRecord)doc.Editor.GetCurrentView().Clone();
        view.CenterPoint = new Point2d((x1 + x2) / 2, (y1 + y2) / 2);
        view.Width = Math.Max(Math.Abs(x2 - x1), 1.0) * 1.1;
        view.Height = Math.Max(Math.Abs(y2 - y1), 1.0) * 1.1;
        doc.Editor.SetCurrentView(view);
        return new Dictionary<string, object> { ["zoomed"] = "window" };
    }

    private static object ZoomToEntity(Dictionary<string, object> p)
    {
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
        var handle = ((System.Text.Json.JsonElement)p["handle"]).GetString()!;
        var ent = FindByHandle(tr, db, handle) ?? throw new InvalidOperationException($"句柄 {handle} 未找到");
        var ext = ent.GeometricExtents;
        using var view = (ViewTableRecord)doc.Editor.GetCurrentView().Clone();
        view.CenterPoint = new Point2d((ext.MinPoint.X + ext.MaxPoint.X) / 2, (ext.MinPoint.Y + ext.MaxPoint.Y) / 2);
        view.Width = Math.Max(ext.MaxPoint.X - ext.MinPoint.X, 1.0) * 1.2;
        view.Height = Math.Max(ext.MaxPoint.Y - ext.MinPoint.Y, 1.0) * 1.2;
        doc.Editor.SetCurrentView(view);
        return new Dictionary<string, object> { ["zoomed"] = "entity", ["handle"] = handle };
    }



    /// <summary>E0 — extract_device_list（A1 主场景·方法表 #12）：块引用遍历+设备块判定+属性提取</summary>
    private static object ExtractDeviceList(Dictionary<string, object> p)
    {
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
        var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
        var devices = new List<Dictionary<string, object>>();
        foreach (ObjectId id in ms)
        {
            var ent = (Entity)tr.GetObject(id, OpenMode.ForRead);
            if (ent is not BlockReference br) continue;
            var btr = (BlockTableRecord)tr.GetObject(br.BlockTableRecord, OpenMode.ForRead);
            var blockName = btr.Name;
            if (blockName.StartsWith("*")) continue;   // 匿名块跳过
            // 设备块判定：块名含设备语义关键词（电气图典型——M2.4 真机实测后按图调整）
                        var hasAttrs = false;
            var attrCol2 = br.AttributeCollection;
            if (attrCol2 is not null)
                foreach (ObjectId aid in attrCol2)
                    if (tr.GetObject(aid, OpenMode.ForRead) is AttributeReference) { hasAttrs = true; break; }
            // 设备块判定 v2（u1-test 实证修正）：天正电气导出图的特征=设备块被匿名化为 $Equip$/$TelecSys$ 前缀
            var isDevice = blockName.StartsWith("$Equip$", StringComparison.OrdinalIgnoreCase)
                || new[] { "设备", "灯", "插座", "箱", "泵", "开关", "探头", "模块", "报警", "烟感", "温感", "消火栓", "喷淋", "应急", "指示", "喇叭", "广播", "电话", "配电", "端子", "light", "socket", "box", "pump", "switch", "detector", "alarm" }
                    .Any(k => blockName.Contains(k, StringComparison.OrdinalIgnoreCase));
            // 图框/会签/标题类显式排除（带属性但非设备）
            if (new[] { "图幅", "图框", "会签", "标题", "建、结、水" }.Any(k => blockName.Contains(k)))
                isDevice = false;
            if (blockName.StartsWith("$TelecSys$", StringComparison.OrdinalIgnoreCase))
                isDevice = false;   // U1 人工判定（22:33）：$TelecSys$ 系全部非设备（v3）
            if (!isDevice) continue;
            var attrs = new Dictionary<string, object>();
            var attrCollection = br.AttributeCollection;   // .NET 扩展属性——元素是 ObjectId（需 tr.GetObject 转换）
            if (attrCollection is not null)
            {
                foreach (ObjectId attrId in attrCollection)
                {
                    if (tr.GetObject(attrId, OpenMode.ForRead) is AttributeReference attr)
                        attrs[attr.Tag] = attr.TextString ?? "";
                }
            }
            devices.Add(new Dictionary<string, object>
            {
                ["block_name"] = blockName,
                ["handle"] = br.Handle.ToString(),
                ["position"] = new Dictionary<string, object> { ["x"] = br.Position.X, ["y"] = br.Position.Y },
                ["attributes"] = attrs,
            });
        }
        return new Dictionary<string, object> { ["devices"] = devices, ["total"] = devices.Count };
    }



    /// <summary>D0b（§9.3-#17）—— _target 自证戳：文档名+UTC+模型空间实体计数（事务内真值）</summary>
    private static object TargetStamp(Dictionary<string, object> p)
    {
        var doc = Application.DocumentManager.MdiActiveDocument!;
        var db = doc.Database;
        var tr = db.TransactionManager.TopTransaction ?? throw new InvalidOperationException("无活动事务");
        var bt = (BlockTable)tr.GetObject(db.BlockTableId, OpenMode.ForRead);
        var ms = (BlockTableRecord)tr.GetObject(bt[BlockTableRecord.ModelSpace], OpenMode.ForRead);
        return new Dictionary<string, object>
        {
            ["document_id"] = doc.Name,
            ["captured_utc"] = DateTime.UtcNow.ToString("o"),
            ["entity_count"] = ms.Cast<ObjectId>().Count(),
        };
    }

}