using Microsoft.Win32;

// 本 server 仅面向 Windows（AutoCAD 平台限定）——注册表 API 的平台告警在此文件内抑制，
// 调用方 Program.cs 已有 try/catch 兜底（非 Windows 环境只会记录 Failed，不影响 stdio 主流程）。
#pragma warning disable CA1416

namespace CadMcp.Server.Bootstrap;

/// <summary>
/// M5-#21b — AutoCAD 安全加载信任路径自动配置。
///
/// 背景（2026-11-25 VM 实测发现）：AutoCAD 2025 出厂 <c>SECURELOAD=1</c>，未签名 DLL 若不在受信任位置，
/// autoload 阶段会被<b>静默拒绝</b>——bundle 目录与 PackageContents.xml 都正常、注册表也登记了，
/// 但桥的 Initialize 一行都不会执行（无命名管道、无 discovery 文件、health 恒 TARGET_NOT_FOUND）。
/// 开发机因 SECURELOAD=0 从未暴露，干净环境必现。
///
/// 处置：把 <c>%APPDATA%\Autodesk\ApplicationPlugins</c> 追加进各 profile 的 <c>TRUSTEDPATHS</c>（按文件夹信任，
/// 后续 dll 更新不受影响，优于单文件"始终加载"）。仅写 HKCU，无需管理员权限，不覆盖既有值，只追加。
///
/// 约束：AutoCAD 运行时会把内存中的系统变量在退出时回写注册表，覆盖我们的写入——
/// 因此 acad.exe 在跑时一律 Deferred，由下次 server 启动（用户关掉 CAD 后重连）补齐。
/// </summary>
public static class BridgeTrust
{
    public static TrustResult? LastResult { get; private set; }

    public sealed record TrustResult(string Action, string Detail)
    {
        public bool IsOk => Action is "Trusted" or "AlreadyTrusted" or "SecureLoadOff";

        public string Summary => Action switch
        {
            "Trusted" => "已将 ApplicationPlugins 加入 AutoCAD 受信任位置（重启 AutoCAD 生效）",
            "AlreadyTrusted" => "AutoCAD 受信任位置已包含 ApplicationPlugins",
            "SecureLoadOff" => "SECURELOAD=0（安全加载已关闭），未签名 DLL 不会被拦，无需写信任路径",
            "Deferred" => "AutoCAD 正在运行，已跳过受信任位置写入（CAD 退出会回写注册表覆盖）。请关闭 AutoCAD 后重新触发连接器，即自动补齐；或手动：选项→文件→受信任的位置→添加 " + TrustTargetDir,
            "NoProfile" => "未找到 AutoCAD 用户配置（HKCU\\Software\\Autodesk\\AutoCAD\\R*）。请手动添加受信任位置：" + TrustTargetDir,
            "Failed" => "写入受信任位置失败：" + Detail,
            _ => Detail,
        };
    }

    /// <summary>需要被信任的目录（bundle 的父目录）</summary>
    public static string TrustTargetDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "Autodesk", "ApplicationPlugins");

    /// <summary>入口：server 启动时调用（紧随 BridgeBootstrap 之后——先装文件，再解决信任）</summary>
    public static TrustResult EnsureTrusted()
    {
        if (IsAcadRunning())
        {
            LastResult = new TrustResult("Deferred", "acad.exe running");
            return LastResult;
        }

        var target = TrustTargetDir;
        var added = 0;
        var already = 0;
        var secureOff = 0;
        var errors = new List<string>();
        var profileSeen = 0;

        try
        {
            using var acad = Registry.CurrentUser.OpenSubKey(@"Software\Autodesk\AutoCAD", writable: false);
            if (acad is null)
            {
                LastResult = new TrustResult("NoProfile", "HKCU\\Software\\Autodesk\\AutoCAD 不存在");
                return LastResult;
            }

            foreach (var verName in acad.GetSubKeyNames().Where(n => n.StartsWith("R", StringComparison.OrdinalIgnoreCase)))
            {
                using var ver = acad.OpenSubKey(verName);
                if (ver is null) continue;

                foreach (var prodName in ver.GetSubKeyNames().Where(n => n.StartsWith("ACAD-", StringComparison.OrdinalIgnoreCase)))
                {
                    using var prod = ver.OpenSubKey(prodName);
                    using var profiles = prod?.OpenSubKey("Profiles");
                    if (profiles is null) continue;

                    foreach (var profName in profiles.GetSubKeyNames())
                    {
                        using var prof = profiles.OpenSubKey(profName);
                        using var vars = prof?.OpenSubKey("Variables", writable: true);
                        if (vars is null) continue;
                        profileSeen++;

                        // SECURELOAD 明确为 0 → 该 profile 无需信任路径
                        if (vars.GetValue("SECURELOAD") is string sl && sl.Trim() == "0")
                        {
                            secureOff++;
                            continue;
                        }

                        var current = vars.GetValue("TRUSTEDPATHS") as string ?? "";
                        if (ContainsPath(current, target))
                        {
                            already++;
                            continue;
                        }

                        var next = string.IsNullOrWhiteSpace(current)
                            ? target
                            : current.TrimEnd(';', ' ') + ";" + target;
                        try
                        {
                            vars.SetValue("TRUSTEDPATHS", next, RegistryValueKind.String);
                            added++;
                        }
                        catch (Exception ex)
                        {
                            errors.Add($"{verName}/{profName}: {ex.Message}");
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            LastResult = new TrustResult("Failed", ex.Message);
            return LastResult;
        }

        LastResult = (added, already, secureOff, errors.Count, profileSeen) switch
        {
            (0, 0, 0, 0, 0) => new TrustResult("NoProfile", "未找到 R*/ACAD-*/Profiles/*/Variables"),
            (> 0, _, _, _, _) => new TrustResult("Trusted", $"写入 {added} 处 profile"),
            (0, > 0, _, _, _) => new TrustResult("AlreadyTrusted", $"{already} 处已包含"),
            (0, 0, > 0, _, _) => new TrustResult("SecureLoadOff", $"{secureOff} 处 SECURELOAD=0"),
            _ => new TrustResult("Failed", string.Join(" | ", errors.Take(3))),
        };
        return LastResult;
    }

    private static bool IsAcadRunning()
    {
        try { return System.Diagnostics.Process.GetProcessesByName("acad").Length > 0; }
        catch { return false; }
    }

    /// <summary>TRUSTEDPATHS 是分号分隔列表；比较忽略大小写与尾部反斜杠</summary>
    private static bool ContainsPath(string csv, string path)
    {
        if (string.IsNullOrWhiteSpace(csv)) return false;
        var norm = path.TrimEnd('\\');
        foreach (var p in csv.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            if (string.Equals(p.Trim().TrimEnd('\\'), norm, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
