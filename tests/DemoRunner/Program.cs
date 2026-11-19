using System;
using System.Linq;
using CadMcp.Bridge.Commands;
using CadMcp.Bridge.Dispatch;

var table = typeof(IAcadCommand).Assembly
    .GetTypes().Where(t => typeof(IAcadCommand).IsAssignableFrom(t) && !t.IsInterface)
    .Select(t => (IAcadCommand)Activator.CreateInstance(t)!)
    .ToDictionary(c => c.Name, c => c);
var d = new CommandDispatcher(table, "tok-correct");

var scenarios = new (string no, string desc, string frame)[]
{
    ("1", "合法请求进分流", """{"id":"d1","cmd":"create_line","auth_token":"tok-correct","params":{"p1":{"x":0,"y":0},"p2":{"x":1,"y":1}},"target":{"protocol":1,"pid":1,"process_start_utc":"2026-01-01T00:00:00Z","document_id":"d"}}"""),
    ("2", "token 错（快速失败先于四闸）", """{"id":"d2","cmd":"health","auth_token":"bad"}"""),
    ("3", "闸1 红线 run_lisp", """{"id":"d3","cmd":"run_lisp","auth_token":"tok-correct"}"""),
    ("4", "闸2 占位 send_code", """{"id":"d4","cmd":"send_code","auth_token":"tok-correct"}"""),
    ("5", "闸3 未注册命令", """{"id":"d5","cmd":"not_a_command","auth_token":"tok-correct"}"""),
    ("6", "闸4 参数缺 p2", """{"id":"d6","cmd":"create_line","auth_token":"tok-correct","params":{"p1":{"x":0,"y":0}}}"""),
    ("7", "写命令无门牌", """{"id":"d7","cmd":"create_line","auth_token":"tok-correct","params":{"p1":{"x":0,"y":0},"p2":{"x":1,"y":1}}}"""),
    ("8", "坏 JSON", "not-json-at-all"),
    ("9", "读命令无门牌放行", """{"id":"d9","cmd":"health","auth_token":"tok-correct"}"""),
};

Console.WriteLine("cad-mcp 编排域行为演示（M1.4 暂停点①）");
Console.WriteLine("命令: 编号=跑该场景 / f=自定义帧(粘贴 JSON) / q=退出");
Console.WriteLine();

while (true)
{
    Console.Write("输入场景编号 (1-9, f=自定义, q=退出) > ");
    var input = Console.ReadLine()?.Trim() ?? "q";
    if (input == "q") break;
    string frame;
    if (input == "f")
    {
        Console.Write("粘贴 NDJSON 帧 > ");
        frame = Console.ReadLine() ?? "";
    }
    else
    {
        var sc = scenarios.FirstOrDefault(s => s.no == input);
        if (sc.no is null) { Console.WriteLine("无效编号"); continue; }
        Console.WriteLine($"场景 {sc.no}: {sc.desc}");
        frame = sc.frame;
    }
    Console.WriteLine("输入帧:  " + frame);
    var resp = d.Dispatch(frame);
    var json = System.Text.Json.JsonSerializer.Serialize(resp,
        new System.Text.Json.JsonSerializerOptions { WriteIndented = true, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
          Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
    Console.WriteLine("响应:    " + json.Replace("\n", "\n          "));
    Console.WriteLine();
}
