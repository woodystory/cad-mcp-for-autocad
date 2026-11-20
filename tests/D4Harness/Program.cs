using System;
using System.Collections.Generic;
using CadMcp.Server.Config;
using CadMcp.Server.Discovery;
using CadMcp.Server.Client;
using CadMcp.Server.Orchestration;
using CadMcp.Server.Policies;

// ===== D4 真机联调 harness =====
var cfg = DwgMcpConfig.Load([]);

var resolver = new TargetResolver();
var available = resolver.ListAvailable();
Console.WriteLine("[1] ListAvailable: " + available.Count + " instances");
foreach (var a in available)
    Console.WriteLine("    pid=" + a.Pid + " endpoint=" + a.Endpoint + " acad=" + a.AcadVersion);

var resolve = resolver.Resolve("latest");
Console.WriteLine("[2] Resolve(latest): ok=" + resolve.Ok + " error=" + (resolve.Error ?? "-"));
if (!resolve.Ok) { Console.WriteLine("STOP: resolve fail"); return; }

var tool = "acad_health";
var verdict = CallGates.Check(tool, cfg);
Console.WriteLine("[3] Gate: " + verdict + " (" + CallGates.ErrorCode(verdict) + ")");
if (verdict != GateVerdict.Pass) { Console.WriteLine("STOP: gate reject"); return; }

var client = PluginClient.FromDiscovery(resolve.Match!);
Console.WriteLine("[4] PluginClient pipe: " + resolve.Match!.Endpoint);

var binding = new TargetBinding();
var owner = new LoggedCall.TargetBindingOwner
{
    Binding = binding,
    Pid = resolve.Match!.Pid.ToString(),
    DocumentId = "Drawing1",
};
var result = LoggedCall.Run(tool, new Dictionary<string, object>(), cfg, client, owner);

Console.WriteLine("[5] Six-step log:");
foreach (var s in result.StepLog) Console.WriteLine("    " + s);
Console.WriteLine("[6] Payload=" + (result.DispatchPayload is null ? "NULL" : "OK") + " Folded=" + (result.FoldedError?.Code ?? "none"));
Console.WriteLine(result.DispatchPayload is not null ? "=== D4 PASS ===" : "=== D4 FAIL ===");
