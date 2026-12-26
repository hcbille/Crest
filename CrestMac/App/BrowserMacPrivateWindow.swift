import SwiftUI

/// One Private Browsing window's own ephemeral session, page pool, chrome, and
/// close gate. Each open Private window owns a separate private workspace and
/// profile so cookies, logins, and website storage stay isolated per window.
@MainActor
final class BrowserMacPrivateWindow {
    // MARK: - Variables

    let id: UUID
    let number: Int
    let browser: BrowserStore
    let pages: BrowserPagePool
    let chrome: BrowserChromeState
    let transientBrowsing: BrowserTransientBrowsingCoordinator
    let spaceSettingsPresentation: BrowserSpaceSettingsPresentationState
    let closeGate: BrowserWindowCloseGate

    var title: String {
        number == 1
            ? String(localized: "Private Browsing")
            : String(localized: "Private Browsing \(number)")
    }

    var workspaceID: UUID {
        browser.family.workspaceID
    }

    var profileIDs: [UUID] {
        browser.spaceModels.map(\.profileID)
    }

    // MARK: - Initializers

    init(
        number: Int,
        core: CrestCore,
        spaceAccess: BrowserSpaceAccessController,
        permissionCenter: BrowserSitePermissionCenter,
        passkeyAccess: BrowserPasskeyAccessController
    ) {
        self.number = number
        let browser = BrowserStore.privateBrowsing(core: core)
        browser.attachSpaceAccess(spaceAccess)
        let transientBrowsing = BrowserTransientBrowsingCoordinator()
        let pages = BrowserPagePool(
            browser: browser,
            workspaceKind: .private,
            permissionCenter: permissionCenter,
            passkeyAccess: passkeyAccess,
            openModifiedLink: { url, spaceID, selecting in
                browser.openModifiedLink(url, in: spaceID, selecting: selecting)
            },
            transientBrowsing: transientBrowsing,
            splitLinkHost: browser.splitLinkHost,
            linkDestinationHost: BrowserLinkDestinationHost(browser: browser, spaceAccess: spaceAccess)
        )
        browser.tabCopying = pages
        self.id = pages.windowID
        self.browser = browser
        self.pages = pages
        self.chrome = BrowserChromeState()
        self.transientBrowsing = transientBrowsing
        self.spaceSettingsPresentation = BrowserSpaceSettingsPresentationState()
        self.closeGate = BrowserWindowCloseGate(core: core) { [windowID = browser.windowID] in
            PrepareToCloseWindows(requestID: UUID(), windowIDs: [windowID])
        }
    }

    // MARK: - Actions - Lifecycle

    func closeSession() {
        pages.closePrivateBrowsingSession(
            browser.spaceModels.map(BrowserSpaceRuntimeAssignment.init(space:)))
        chrome.dismissCommandPalette()
        transientBrowsing.dismissPeek()
        browser.family.close()
    }
}
