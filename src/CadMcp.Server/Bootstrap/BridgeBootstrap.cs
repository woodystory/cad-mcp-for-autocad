using System.Xml.Linq;

namespace CadMcp.Server.Bootstrap;

/// <summary>M5-#21 C+B 复合——薄桥 bundle 自检/安装/升级/降级（server 入口同步执行）</summary>
public static class BridgeBootstrap
{
    /// <summary>最近一次自检结果（FailureMatrix TARGET_NOT_FOUND 文案与 health note 引用）</summary>
    public static BootstrapResult? LastResult { get; private set; }

    public sealed record BootstrapResult(
        string Action,          // Skip | Installed | Upgraded | Degraded
        string? SourceVersion,
        string? TargetVersion,
        string? DegradedReason,
        string? ManualGuide)
    {
        public string Summary => Action switch
        {
            "Skip" => "薄桥自检跳过（server 目录无内嵌 bundle——开发模式）",
            "Installed" => $"薄桥全新安装成功（v{SourceVersion}）——请重启 AutoCAD 完成加载",
            "Upgraded" => $"薄桥升级成功（v{TargetVersion} → v{SourceVersion}）——请重启 AutoCAD 完成加载",
            "Degraded" => $"薄桥自动安装失败：{DegradedReason}。手动补救：{ManualGuide}",
            _ => Action
        };
    }

    /// <summary>目标位置（AutoCAD ApplicationPlugins 约定目录）</summary>
    public static string TargetDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Autodesk", "ApplicationPlugins", "cad-mcp-autocad.bundle");

    /// <summary>
    /// 薄桥版本（**代码内唯一真源**）。
    /// M5-#21d：不再从源 PackageContents.xml 读版本——企业 DLP/加密软件会在文件落盘瞬间把 .xml 加密成密文
    /// （实测 1734B、可打印率 35%、连 git blob 都是密文），一旦读到密文就 version=null，
    /// 既判不出"要不要升级"，复制出去的也是废文件（AutoCAD 解析不了 → 静默不加载）。
    /// </summary>
    public const string BridgeVersion = "0.1.2";

    /// <summary>
    /// PackageContents.xml 模板（代码内生成，不读磁盘）。
    /// 说明：Platform 用 "AutoCAD*" 兼容 Mechanical/Electrical 等变体；SeriesMin/Max 覆盖 2025–2027。
    /// </summary>
    private static string PackageContentsXml => $$"""
<?xml version="1.0" encoding="utf-8"?>
<ApplicationPackage SchemaVersion="1.0"
    AppVersion="{{BridgeVersion}}" Name="CAD-MCP" Description="AutoCAD via MCP"
    ProductCode="{C436E145-D603-48FB-AC59-E1CE7CD8FA83}" AppNameSpace="urn:autodesk:Autodesk.AutoCAD.ApplicationModules.AddIn">
  <CompanyDetails Name="CAD-MCP Project" Email="woody0123@126.com"/>
  <Components Description="AutoCAD 2025/2026">
    <RuntimeRequirements OS="Win64" Platform="AutoCAD*" SeriesMin="R25.0" SeriesMax="R27.0"/>
    <ComponentEntry AppName="CadMcpAcad25" ModuleName="./Contents/acad25.dll" AppType="NET" LoadOnCommandInvocation="True" LoadOnAutoCADStartup="True" LoadOnRequest="True"/>
  </Components>
</ApplicationPackage>
""";

    /// <summary>入口：server 启动首行调用（同步——本地复制 <100ms，启动期单线程窗口零并发问题）</summary>
    public static BootstrapResult EnsureBridgeInstalled()
    {
        // ① 定位源 bundle（server.exe 同目录 bundle/ 子目录——发布包结构）
        var serverDir = AppContext.BaseDirectory;
        var sourceDir = Path.Combine(serverDir, "bundle");
        if (!Directory.Exists(sourceDir))
        {
            LastResult = new BootstrapResult("Skip", null, null, null, null);
            return LastResult;
        }

        var sourceVersion = BridgeVersion;   // 代码常量（不读磁盘，防 DLP 密文）

        // ② 读目标版本
        var targetPc = Path.Combine(TargetDir, "PackageContents.xml");
        string? targetVersion = File.Exists(targetPc) ? ReadAppVersion(targetPc) : null;

        // ③ 判定
        var needInstall = targetVersion is null;
        var needUpgrade = targetVersion is not null && targetVersion != sourceVersion;

        if (!needInstall && !needUpgrade)
        {
            LastResult = new BootstrapResult("Skip", sourceVersion, targetVersion, null, null);
            return LastResult;
        }

        var action = needInstall ? "Installed" : "Upgraded";
        try
        {
            Directory.CreateDirectory(TargetDir);
            CopyDirectory(sourceDir, TargetDir, overwrite: true);
            WritePackageContents(TargetDir);   // 关键：覆盖掉可能被 DLP 加密的 XML，保证 AutoCAD 能解析
            LastResult = new BootstrapResult(action, sourceVersion, targetVersion, null, null);
            return LastResult;
        }
        catch (Exception ex)
        {
            // ④ 降级 B
            var guide = "①关闭 AutoCAD 后重启本连接器（自动重试安装）；②或手动复制 bundle 目录到 %APPDATA%\\Autodesk\\ApplicationPlugins\\ 后重启 AutoCAD";
            LastResult = new BootstrapResult("Degraded", sourceVersion, targetVersion, ex.Message, guide);
            return LastResult;
        }
    }

    /// <summary>
    /// 用代码内置模板重写两处 PackageContents.xml。
    /// 目的：源文件可能已被企业加密软件改成密文，复制出去 AutoCAD 解析不了（静默不加载）；
    /// 这里不信任磁盘内容，直接用干净文本覆盖，保证目标端一定是合法 UTF-8（无 BOM）XML。
    /// </summary>
    private static void WritePackageContents(string targetDir)
    {
        var utf8 = new System.Text.UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        var xml = PackageContentsXml;
        File.WriteAllText(Path.Combine(targetDir, "PackageContents.xml"), xml, utf8);
        var contents = Path.Combine(targetDir, "Contents");
        if (Directory.Exists(contents))
            File.WriteAllText(Path.Combine(contents, "PackageContents.xml"), xml, utf8);
    }

    private static string? ReadAppVersion(string pcPath)
    {
        try
        {
            if (!File.Exists(pcPath)) return null;
            var doc = XDocument.Load(pcPath);
            return doc.Root?.Attribute("AppVersion")?.Value;
        }
        catch { return null; }
    }

    private static void CopyDirectory(string src, string dst, bool overwrite)
    {
        Directory.CreateDirectory(dst);
        foreach (var file in Directory.GetFiles(src))
            File.Copy(file, Path.Combine(dst, Path.GetFileName(file)), overwrite);
        foreach (var dir in Directory.GetDirectories(src))
            CopyDirectory(dir, Path.Combine(dst, Path.GetFileName(dir)), overwrite);
    }
}
