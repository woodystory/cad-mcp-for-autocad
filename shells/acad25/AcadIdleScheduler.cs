using Autodesk.AutoCAD.ApplicationServices;

using CadMcp.Bridge.Transport;

namespace CadMcp.Bridge.Execution;

/// <summary>SDP §7.1.6 壳② — 真 Idle 挂接（M1.7-D2）：AutoCAD Application.Idle → Drain</summary>
public sealed class AcadIdleScheduler : IIdleScheduler
{
    private Action? _drain;

    public void OnIdle(Action work)
    {
        LoopLog.Write("AcadIdleScheduler: Idle 挂接完成");
        _drain = work;
        Application.Idle += OnCadIdle;      // CAD 空闲事件（主线程触发）
    }

    private void OnCadIdle(object? sender, EventArgs e)
    {
        LoopLog.Write("Idle 事件触发——消费队列");
        _drain?.Invoke();                    // CAD 空闲时消费队列（主线程）
    }

    /// <summary>卸载时解除挂接（防泄漏）</summary>
    public void Detach() => Application.Idle -= OnCadIdle;

    /// <summary>M3.2 自查③（#16 修复路径 C）：事务边界后重挂——幂等（先 Detach 再挂）</summary>
    public void Reattach()
    {
        Application.Idle -= OnCadIdle;
        Application.Idle += OnCadIdle;
        LoopLog.Write("AcadIdleScheduler: Reattach 重挂完成");
    }
}
