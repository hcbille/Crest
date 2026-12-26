using CrestCore.Application;

namespace CrestCore.Contracts;

/// Opens or resumes the workspace of a native private frame. When `Number` is
/// supplied by the shell, the core uses that window number so the frame title
/// and its first Space stay in sync.
public sealed record OpenPrivateWindowWorkspace(Guid WindowId, int? Number = null) : TurnIntent {
    #region Actions - Routing

    internal override void Run(CoreTurn turn) => turn.App.OpenPrivateWindowWorkspace(WindowId, Number, turn);

    #endregion
}
