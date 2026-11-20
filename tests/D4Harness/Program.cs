using System;
using System.Collections.Generic;
using CadMcp.Server.Config;
using CadMcp.Server.Discovery;
using CadMcp.Server.Client;
using CadMcp.Server.Orchestration;

// ===== M2.3 十六条全量真机帧测试 =====
var cfg = DwgMcpConfig.Load([]);
var resolver = new TargetResolver();
var resolve = resolver.Resolve("latest");
if (!resolve.Ok) { Console.WriteLine("STOP: " + resolve.Error); return; }
var owner = new LoggedCall.TargetBindingOwner { Pid = resolve.Match!.Pid.ToString(), DocumentId = "Drawing1.dwg" };
var client = PluginClient.FromDiscovery(resolve.Match!, owner);
var pass = 0; var fail = 0;

void Test(string name, string tool, Dictionary<string, object>? args = null, Func<Dictionary<string, object?>, bool>? assertFn = null)
{
    var r = LoggedCall.Run(tool, args ?? new Dictionary<string, object>(), new DwgMcpConfig { ReadOnlyPolicy = false }, client);
    Dictionary<string, object?>? payload = null;
    if (r.DispatchPayload is Dictionary<string, object> dp && dp.TryGetValue("raw", out var rawObj))
    {
        // 二次解析 raw（PluginClient 返回 NDJSON 字符串）
        var inner = System.Text.Json.JsonDocument.Parse(rawObj.ToString()!).RootElement;
        var dict = new Dictionary<string, object?>();
        if (inner.TryGetProperty("result", out var resultEl))
            foreach (var prop in resultEl.EnumerateObject()) dict[prop.Name] = prop.Value.ToString();
        if (inner.TryGetProperty("ok", out var okEl)) dict["ok"] = okEl.GetBoolean();
        if (inner.TryGetProperty("error", out var errEl)) dict["error"] = errEl.GetRawText();
        payload = dict;
    }
    else payload = r.DispatchPayload as Dictionary<string, object?>;
    var ok = payload is not null && payload.TryGetValue("ok", out var okV) && (okV is bool b ? b : okV?.ToString() == "True");
    string detail = "";
    if (ok && assertFn is not null)
    {
        try { ok = assertFn(payload!); } catch (Exception ex) { ok = false; detail = ex.Message; }
    }
    if (r.FoldedError is not null) { ok = false; detail = r.FoldedError.Code; }
    Console.WriteLine((ok ? "  PASS " : "  FAIL ") + name + (detail.Length > 0 ? " — " + detail : ""));
    if (ok) pass++; else fail++;
    if (!ok && payload is not null)
        Console.WriteLine("        payload: " + System.Text.Json.JsonSerializer.Serialize(payload).Substring(0, Math.Min(180, System.Text.Json.JsonSerializer.Serialize(payload).Length)));
}

// 先画三条测试线（供查询族）
for (var i = 0; i < 3; i++)
    Test($"setup line{i+1}", "acad_create_line", new Dictionary<string, object>
    {
        ["p1"] = new Dictionary<string, object> { ["x"] = 100 + i * 50, ["y"] = 100 },
        ["p2"] = new Dictionary<string, object> { ["x"] = 150 + i * 50, ["y"] = 140 },
    });

// ===== D2 元数据族 =====
Test("get_doc_info", "acad_get_doc_info", null, p => p.ContainsKey("name"));
Test("list_layers", "acad_list_layers", null, p => Convert.ToInt32(p["count"]) > 0);
Test("list_blocks", "acad_list_blocks", null, p => p.ContainsKey("blocks"));
Test("list_layouts", "acad_list_layouts", null, p => p.ContainsKey("layouts"));
Test("list_text_styles", "acad_list_text_styles", null, p => p.ContainsKey("text_styles"));

// ===== D3 实体族 =====
Dictionary<string, object?>? queryResult = null;
Test("query_entities", "acad_query_entities", new Dictionary<string, object>
{
    ["limit"] = 10,
}, p => { queryResult = p; return Convert.ToInt32(p["count"]) >= 3; });
var firstHandle = "";
if (queryResult is not null && queryResult.TryGetValue("entities", out var entObj))
{
    var entities = System.Text.Json.JsonDocument.Parse(entObj.ToString()!).RootElement;
    if (entities.GetArrayLength() > 0)
        firstHandle = entities[0].GetProperty("handle").GetString() ?? "";
}
Test("get_entity", "acad_get_entity", new Dictionary<string, object> { ["handle"] = firstHandle }, p => p["handle"].ToString() == firstHandle);

// ===== D4 扩展族 =====
Test("read_xdata(空)", "acad_read_xdata", new Dictionary<string, object> { ["handle"] = firstHandle }, p => p.ContainsKey("xdata"));
Test("read_xrecord(缺)", "acad_read_xrecord", new Dictionary<string, object> { ["handle"] = "nonexistent" }, p => p.ContainsKey("found"));
Test("search_text(无文字)", "acad_search_text", new Dictionary<string, object> { ["text"] = "zzz" }, p => Convert.ToInt32(p["count"]) == 0);

// ===== D5 视图族 =====
Test("highlight", "acad_highlight_entities", new Dictionary<string, object> { ["handles"] = new List<string> { firstHandle } }, p => Convert.ToInt32(p["highlighted"]) == 1);
Test("zoom_extents", "acad_zoom_extents", null, p => p["zoomed"].ToString() == "extents");
Test("zoom_window", "acad_zoom_window", new Dictionary<string, object>
{
    ["p1"] = new Dictionary<string, object> { ["x"] = 0, ["y"] = 0 },
    ["p2"] = new Dictionary<string, object> { ["x"] = 500, ["y"] = 500 },
}, p => p["zoomed"].ToString() == "window");
Test("zoom_to_entity", "acad_zoom_to_entity", new Dictionary<string, object> { ["handle"] = firstHandle }, p => p["zoomed"].ToString() == "entity");

Console.WriteLine($"\n=== M2.3 全量: PASS {pass} / FAIL {fail} ===");
if (fail > 0) Environment.Exit(1);
