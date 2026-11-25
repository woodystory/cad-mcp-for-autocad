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

        var sourceVersion = ReadAppVersion(Path.Combine(sourceDir, "PackageContents.xml"));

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
