namespace CadMcp.Bridge.Execution;

/// <summary>SDP §4.4-D / 薄桥⑮ — ReaderWriterLockSlim 文档锁 + 锁内复验</summary>
public sealed class DocumentInvoker
{
    public void Initialize() { /* M1.5 填充——文档锁对象（当前空实现） */ }
    public T Invoke<T>(Func<T> action) => throw new NotImplementedException("M1.5 — SDP §7.1.3⑮");
}

/// <summary>SDP §4.4-D / 薄桥⑭ — Idle 队列（三态 CAS：未启动可取消/已启动/完成）</summary>
public sealed class MainThreadExecutor
{
    public void Initialize() { /* M1.5 填充——Idle 队列挂接（当前空实现供 M1.3 序断言） */ }
    public void Enqueue(Action work) => throw new NotImplementedException("M1.5 — SDP §7.1.3⑭");
}
