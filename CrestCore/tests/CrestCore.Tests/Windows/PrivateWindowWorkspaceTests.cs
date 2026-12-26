using CrestCore.Application;
using CrestCore.Contracts;

using Xunit;

namespace CrestCore.Tests;

public sealed class PrivateWindowWorkspaceTests {
    [Fact]
    public void WindowsPrivateWorkspacesAreIsolatedAndRetryRefusedErasureOnClose() {
        using var app = new CrestApp(new AppConfiguration(null, DevicePlatform.Windows));
        var binding = new RecordingEngine();
        var engine = app.RegisterEngine(new EngineRegistration(EngineKind.Chromium, EngineCapability.Required, IsDefault: true), binding.Run);

        var firstFrame = Guid.NewGuid();
        var first = Assert.Single(app.Send(new OpenPrivateWindowWorkspace(firstFrame, Number: 1)).OfType<WorkspaceOpened>());
        var firstSpace = Assert.Single(first.Session.Spaces);
        Assert.Equal("Private", firstSpace.Settings.Name);
        app.Send(new OpenWindow(firstFrame, first.WorkspaceId, Saved: false, null, null, [], RestoresTabs: true));
        Assert.Empty(app.Query(new CatchUp()).Changes.OfType<WorkspaceOpened>());
        Assert.Equal(first, Assert.Single(app.Query(new CatchUp(first.WorkspaceId)).Changes.OfType<WorkspaceOpened>()));
        var quick = Guid.NewGuid();
        app.Send(new OpenQuickWindowPage(quick, first.WorkspaceId, firstSpace.Id, firstFrame));
        app.Report(engine, new PageCreated(quick));
        Assert.Equal(first.WorkspaceId, Assert.Single(app.Send(new OpenPrivateWindowWorkspace(firstFrame, Number: 1))
            .OfType<WorkspaceOpened>()).WorkspaceId);

        // Opening a second private frame creates an independent workspace
        // with its own profile and leaves the first private frame open.
        var secondFrame = Guid.NewGuid();
        var secondChanges = app.Send(new OpenPrivateWindowWorkspace(secondFrame, Number: 2));
        var second = Assert.Single(secondChanges.OfType<WorkspaceOpened>());
        app.Send(new OpenWindow(secondFrame, second.WorkspaceId, Saved: false, null, null, [], RestoresTabs: true));
        var secondSpace = Assert.Single(second.Session.Spaces);
        Assert.Equal("Private 2", secondSpace.Settings.Name);

        // Adding a Space in either open private window keeps names distinct
        // across every open private window.
        var extraInFirst = Guid.NewGuid();
        app.Send(new CreateSpace(first.WorkspaceId, firstFrame, extraInFirst));
        Assert.Equal("Private 3", app.Workspace(first.WorkspaceId).Current.Space(extraInFirst)!.Settings.Name);
        var untouched = app.Workspace(first.WorkspaceId).Current.Spaces[1].ProfileId;
        var extraInSecond = Guid.NewGuid();
        app.Send(new CreateSpace(second.WorkspaceId, secondFrame, extraInSecond));
        Assert.Equal("Private 4", app.Workspace(second.WorkspaceId).Current.Space(extraInSecond)!.Settings.Name);
        Assert.NotEqual(first.WorkspaceId, second.WorkspaceId);
        Assert.NotEqual(firstSpace.ProfileId, secondSpace.ProfileId);
        Assert.NotNull(app.Device.Attached(first.WorkspaceId));
        Assert.True(app.Device.PublishedWindows.ContainsKey(firstFrame));
        Assert.Empty(binding.Commands.OfType<EraseProfileData>());

        // Closing the first private frame closes only its pages, window, and
        // workspace, and erases only its profiles. A refused erasure stays
        // pending for the next private window operation.
        var closeChanges = app.Send(new ClosePrivateWindowWorkspace(firstFrame));
        Assert.Contains(new PageRemoved(quick), closeChanges);
        Assert.Contains(new ClosePage(quick, KeepsState: false), binding.Commands);
        Assert.Contains(new WindowClosed(firstFrame), closeChanges);
        Assert.False(app.Device.PublishedWindows.ContainsKey(firstFrame));
        Assert.Contains(new WorkspaceClosed(first.WorkspaceId), closeChanges);
        Assert.Empty(app.Query(new CatchUp(first.WorkspaceId)).Changes.OfType<WorkspaceOpened>());
        Assert.NotNull(app.Device.Attached(second.WorkspaceId));
        Assert.True(app.Device.PublishedWindows.ContainsKey(secondFrame));
        var erasures = binding.Commands.OfType<EraseProfileData>().ToArray();
        Assert.Equal(2, erasures.Length);
        foreach (var erase in erasures) {
            Assert.True(erase.Ephemeral);
            Assert.NotEqual(secondSpace.ProfileId, erase.ProfileId);
            app.Report(engine, new DataErased(erase.ErasureId, Erased: erase.ProfileId == untouched));
        }

        // A delayed close from the first frame retries its refused erasure
        // without affecting the second private frame.
        app.Send(new ClosePrivateWindowWorkspace(firstFrame));
        var retry = Assert.Single(binding.Commands.OfType<EraseProfileData>().Skip(erasures.Length));
        Assert.Equal(firstSpace.ProfileId, retry.ProfileId);
        app.Report(engine, new DataErased(retry.ErasureId, Erased: true));
        Assert.NotNull(app.Device.Attached(second.WorkspaceId));
        Assert.Contains(new WorkspaceClosed(second.WorkspaceId), app.Send(new ClosePrivateWindowWorkspace(secondFrame)));
    }

    [Fact]
    public void MobilePrivateWorkspacesKeepUnnumberedPrivateName() {
        using var app = new CrestApp(new AppConfiguration(null, DevicePlatform.Mobile));
        var first = Assert.Single(app.Send(new OpenWorkspace(WorkspaceKind.Private, Seed: null)).OfType<WorkspaceOpened>());
        var second = Assert.Single(app.Send(new OpenWorkspace(WorkspaceKind.Private, Seed: null)).OfType<WorkspaceOpened>());
        Assert.Equal("Private", Assert.Single(first.Session.Spaces).Settings.Name);
        Assert.Equal("Private", Assert.Single(second.Session.Spaces).Settings.Name);
    }
}
