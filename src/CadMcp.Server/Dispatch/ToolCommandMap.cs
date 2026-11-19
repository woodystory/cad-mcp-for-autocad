namespace CadMcp.Server.Dispatch;

/// <summary>SDP §4.5-C / M1.1-6 — 工具名↔命令名映射表（42 条·Server 侧硬编码·一致性测试②断言源）</summary>
public static class ToolCommandMap
{
    /// <summary>dwg_ 前缀工具名 → 薄桥命令名（方法表 §4.6-C 逐条对应）</summary>
    public static IReadOnlyDictionary<string, string> Map { get; } = new Dictionary<string, string>
    {
        // C 族 20
        ["dwg_health"] = "health",
        ["dwg_get_doc_info"] = "get_doc_info",
        ["dwg_list_layers"] = "list_layers",
        ["dwg_list_blocks"] = "list_blocks",
        ["dwg_list_layouts"] = "list_layouts",
        ["dwg_list_text_styles"] = "list_text_styles",
        ["dwg_query_entities"] = "query_entities",
        ["dwg_get_entity"] = "get_entity",
        ["dwg_read_xdata"] = "read_xdata",
        ["dwg_read_xrecord"] = "read_xrecord",
        ["dwg_search_text"] = "search_text",
        ["dwg_extract_device_list"] = "extract_device_list",
        ["dwg_read_dwg_offline"] = "read_dwg_offline",
        ["dwg_measure_distance"] = "measure_distance",
        ["dwg_intersect_with"] = "intersect_with",
        ["dwg_point_in_poly"] = "point_in_poly",
        ["dwg_highlight_entities"] = "highlight_entities",
        ["dwg_zoom_extents"] = "zoom_extents",
        ["dwg_zoom_window"] = "zoom_window",
        ["dwg_zoom_to_entity"] = "zoom_to_entity",
        // B 族 22
        ["dwg_select_by_filter"] = "select_by_filter",
        ["dwg_create_line"] = "create_line",
        ["dwg_create_circle"] = "create_circle",
        ["dwg_create_arc"] = "create_arc",
        ["dwg_create_polyline"] = "create_polyline",
        ["dwg_create_spline"] = "create_spline",
        ["dwg_create_ellipse"] = "create_ellipse",
        ["dwg_create_hatch"] = "create_hatch",
        ["dwg_create_text"] = "create_text",
        ["dwg_create_dimension"] = "create_dimension",
        ["dwg_create_block"] = "create_block",
        ["dwg_insert_block"] = "insert_block",
        ["dwg_block_intersect"] = "block_intersect",
        ["dwg_set_layer_props"] = "set_layer_props",
        ["dwg_modify_entity"] = "modify_entity",
        ["dwg_write_xdata"] = "write_xdata",
        ["dwg_add_group"] = "add_group",
        ["dwg_delete_group"] = "delete_group",
        ["dwg_create_dwg"] = "create_dwg",
        ["dwg_create_dwg2"] = "create_dwg2",
        ["dwg_set_entity_visibility"] = "set_entity_visibility",
        ["dwg_resume_batch"] = "resume_batch",
    };

    /// <summary>映射查询（未知工具→null，LoggedCall 折返 McpException）</summary>
    public static string? CommandFor(string toolName)
        => Map.TryGetValue(toolName, out var cmd) ? cmd : null;
}
