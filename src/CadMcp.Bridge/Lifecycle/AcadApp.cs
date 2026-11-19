namespace CadMcp.Bridge.Lifecycle;

/// <summary>SDP §4.4-A / 薄桥①㉓-㉕ — 六步启动序 + Terminate 逆序清理 + 异常路径自愈</summary>
public sealed class AcadApp
{
    /// <summary>薄桥① 六步启动（读配置→Idle 挂接→文档锁→命令表→Transport Start→发现发布）</summary>
    public void Initialize() => throw new NotImplementedException("M1.3 — SDP §7.1.3①");

    /// <summary>薄桥㉓ Terminate：停收单→Dispose 管道（不 join）→删自属发现文件（pid+token 双比对）</summary>
    public void Terminate() => throw new NotImplementedException("M1.6 — SDP §7.1.3㉓㉔");

    /// <summary>薄桥㉕ 异常路径自愈（孤儿清理——server 侧配合）</summary>
    public void HealAfterCrash() => throw new NotImplementedException("M1.6 — SDP §7.1.3㉕");
}
