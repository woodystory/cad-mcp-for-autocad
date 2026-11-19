using Autodesk.AutoCAD.ApplicationServices;
using Autodesk.AutoCAD.DatabaseServices;

namespace CadMcp.Bridge.Execution;

/// <summary>SDP §7.1.6 壳③ — 真事务工厂（M1.7-D3）：AutoCAD TransactionManager → ICadTransaction</summary>
public sealed class AcadTransactionFactory : ICadTransactionFactory
{
    public ICadTransaction Begin()
    {
        var db = Application.DocumentManager.MdiActiveDocument.Database;
        var tr = db.TransactionManager.StartTransaction();
        return new AcadTransaction(tr);
    }
}

/// <summary>AutoCAD Transaction 的 ICadTransaction 适配（Run 传真 Transaction 给 CadOp）</summary>
public sealed class AcadTransaction : ICadTransaction
{
    private readonly Autodesk.AutoCAD.DatabaseServices.Transaction _tr;
    public AcadTransaction(Autodesk.AutoCAD.DatabaseServices.Transaction tr) => _tr = tr;

    public T Run<T>(Func<T> work) => work();      // work 闭包内直接用 Application.DocumentManager...（事务已 Start）

    public void Commit() => _tr.Commit();
    public void Rollback() => _tr.Abort();         // UNDO 零痕迹 = Abort
    public void Dispose() => _tr.Dispose();
}
