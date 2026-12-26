using CrestCore.Application;
using CrestCore.Domain;

namespace CrestCore.Contracts;

/// Adds a Space after the others, with a profile of its own and one Start
/// Page tab. The core names it and gives it its symbol, accent and look; a
/// private workspace's Space never offers to save passwords. The window that
/// asked shows it, when that window is open over the workspace.
public sealed record CreateSpace(Guid WorkspaceId, Guid WindowId, Guid SpaceId) : SessionIntent(WorkspaceId) {
    #region Variables

    /// Space names already used in other open private workspaces on this device.
    internal IReadOnlySet<string>? UsedPrivateNames { get; init; }

    #endregion

    #region Actions - Routing

    internal override void Commit(CrestApp app, ChangeFeed changes) {
        var workspace = app.Device.Workspace(WorkspaceId);
        var intent = workspace.Kind.IsPrivate && app.Device.Platform != DevicePlatform.Mobile
            ? this with { UsedPrivateNames = app.Device.PrivateSpaceNames() }
            : this;
        workspace.Handle(intent, app.Clock.Now, app.Ids, app.Pages);
    }

    #endregion

    #region Actions - Session

    internal override SessionEdit? Edit(NativeSessionAuthority workspace, SessionTurn turn) {
        workspace.RequireOwnedSpaces();
        if (turn.Basis.Space(SpaceId) is not null) throw new Rejected(new SpaceAlreadyExists(SpaceId));
        if (turn.Basis.Spaces.Count >= SessionState.MaximumSpaces) throw new Rejected(new SpaceLimitReached(SessionState.MaximumSpaces));
        var template = SpaceTemplate.For(workspace.Kind.IsPrivate);
        var space = template.Make(SpaceId, turn.Ids.Next(), turn.Ids.Next,
            template.NextNumber(turn.Basis.Spaces, UsedPrivateNames), turn.Now);
        // A new Space is the one its window shows next, on its only tab.
        var followUp = new WindowFollowUp(workspace.IssuingWindow(WindowId)).ShowSpace(space.Id).ShowTab(space.Id, space.Tabs[0].Id);
        return new(turn.Basis with { Spaces = [.. turn.Basis.Spaces, space] }, SyncStaging.Creation, followUp);
    }

    #endregion
}
