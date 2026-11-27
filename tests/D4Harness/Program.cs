using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using CadMcp.Server.Config;
using CadMcp.Server.Discovery;
using CadMcp.Server.Client;
using CadMcp.Server.Orchestration;

// ===== U1 交互演示（server 全链：LoggedCall 六步→PluginClient→薄桥）=====
var cfg = DwgMcpConfig.Load([]);
var resolver = new TargetResolver();
var resolve = resolver.Resolve("latest");
if (!resolve.Ok) { Console.WriteLine("STOP: " + resolve.Error); return; }
var owner = new LoggedCall.TargetBindingOwner { Pid = resolve.Match!.Pid.ToString(), DocumentId = "u1-test.dwg" };
var client = PluginClient.FromDiscovery(resolve.Match!, owner);

// 步骤 1：取消全部选中（清空预选）
var r1 = LoggedCall.Run("acad_highlight_entities", new Dictionary<string, object>
{
    ["handles"] = new List<string> { "0" },   // 占位（清空模式不用句柄）
    ["unhighlight"] = true,
}, new DwgMcpConfig { ReadOnlyPolicy = false }, client, owner);
var p1 = (r1.DispatchPayload as Dictionary<string, object>)?["raw"];
Console.WriteLine("[1] 清空选中: " + (p1 is null ? "FAIL" : "OK"));

// 步骤 2：选中 181 个无 A 值块（人工识别用）
var noa = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "e0-noa-handles.json"))).RootElement.GetProperty("handles");
var noaList = new List<string>();
foreach (var hh in noa.EnumerateArray()) noaList.Add(hh.GetString()!);
var r2 = LoggedCall.Run("acad_highlight_entities", new Dictionary<string, object>
{
    ["handles"] = noaList,
}, new DwgMcpConfig { ReadOnlyPolicy = false }, client, owner);
var p2 = (r2.DispatchPayload as Dictionary<string, object>)?["raw"];
Console.WriteLine("[2] 选中无A值块 181 个: " + (p2 is null ? "FAIL" : "OK"));
