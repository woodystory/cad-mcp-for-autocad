using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;

namespace CadMcp.Bridge.Execution;

/// <summary>SDP §7.1.6 壳③ — 真事务工厂（M1.7-D3）：AutoCAD TransactionManager → ICadTransaction</summary>
public sealed class AcadTransactionFactory : ICadTransactionFactory
{
    /// <summary>文档锁对象（M1.7 实测补——Idle 上下文写操作必须 LockDocument，否则 eLockViolation）</summary>
    private Autodesk.AutoCAD.ApplicationServices.DocumentLock? _docLock;

    public ICadTransaction Begin()
    {
        CadMcp.Bridge.Transport.LoopLog.Write("事务 Begin: 取文档");
        var doc = Application.DocumentManager.MdiActiveDocument
                  ?? throw new InvalidOperationException("无活动文档");
        CadMcp.Bridge.Transport.LoopLog.Write("事务 Begin: LockDocument");
        _docLock = doc.LockDocument();              // ⑮ LockDocument——写资格（SDP ⑮ 设计落地）
        CadMcp.Bridge.Transport.LoopLog.Write("事务 Begin: StartTransaction");
        var tr = doc.Database.TransactionManager.StartTransaction();
        return new AcadTransaction(tr, _docLock, doc);
    }
}

/// <summary>AutoCAD Transaction 的 ICadTransaction 适配（Run 传真 Transaction 给 CadOp）</summary>
public sealed class AcadTransaction : ICadTransaction
{
    private readonly Autodesk.AutoCAD.DatabaseServices.Transaction _tr;
    private readonly Autodesk.AutoCAD.ApplicationServices.DocumentLock? _docLock;
    private readonly Autodesk.AutoCAD.ApplicationServices.Document _doc;
    public AcadTransaction(Autodesk.AutoCAD.DatabaseServices.Transaction tr, Autodesk.AutoCAD.ApplicationServices.DocumentLock? docLock = null, Autodesk.AutoCAD.ApplicationServices.Document? doc = null)
    {
        _tr = tr;
        _docLock = docLock;
        _doc = doc!;
    }

    public T Run<T>(Func<T> work) => work();      // work 闭包内直接用 Application.DocumentManager...（事务已 Start）

    public void Commit()
    {
        CadMcp.Bridge.Transport.LoopLog.Write("事务 Commit 调用");
        _tr.Commit();
        CadMcp.Bridge.Transport.LoopLog.Write("事务 Commit 完成");
        _doc.Editor.Command("_.UNDO", "_END");      // 与 MARK 配对——本事务内操作=独立 UNDO 组
    }
    public void Rollback() => _tr.Abort();         // UNDO 零痕迹 = Abort
    public void Dispose()
    {
        _tr.Dispose();
        _docLock?.Dispose();                       // 释放文档锁
    }
}
