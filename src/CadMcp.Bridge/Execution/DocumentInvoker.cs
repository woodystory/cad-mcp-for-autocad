namespace CadMcp.Bridge.Execution;

/// <summary>SDP §4.4-D / 薄桥⑮ — ReaderWriterLockSlim 文档锁 + 锁内复验</summary>
public sealed class DocumentInvoker
{
    public void Initialize() { /* M1.5 填充——文档锁对象（当前空实现） */ }
    public T Invoke<T>(Func<T> action) => throw new NotImplementedException("M1.5 — SDP §7.1.3⑮");
}

