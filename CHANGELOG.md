# Changelog

All notable changes to PinList are listed here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses [semantic versioning](https://semver.org/).

## [2.14.0] - 2027-01-01

The privacy policy says more about your data, and the website asks nobody else for anything.

### Added
- **Settings → Help** has **Privacy policy**, which opens the policy in your browser, and **Licenses**, which shows the licenses of the software and the font inside PinList. On the desktop and on the phone
- The [privacy policy](https://filipraic.github.io/pin-list/privacy) now says who is responsible for your data and how to reach them, why and how long feedback is kept and what your rights are. It also describes the local backup copies, and what stays in Google Drive after you sign out, turn off sync for a list or delete your cloud data

### Changed
- **Feedback:** the [feedback page](https://filipraic.github.io/pin-list/feedback) only opens a GitHub issue for now. Sending by email didn't work anymore, because the service that delivered it is gone
- **Send feedback** passes your PinList version, system and phone model to the feedback page in a part of the address that the browser keeps to itself. Before, the website's host (GitHub) got them too when the page opened
- The website has its own copies of its fonts, so your browser doesn't contact Google Fonts anymore. The pages look the same

## [2.13.1] - 2026-12-25

PinList for Windows has an installer, needs no .NET anymore and updates itself.

### Added
- **Windows:** an installer, `PinList-Setup.exe`. You choose the folder, and it needs no administrator. PinList is then in the Start menu and in Windows' list of installed apps, where you can uninstall it. If PinList is running, the installer closes it first
- **Windows:** **Get it** now updates PinList: it downloads the new version, checks that it's the released file, installs it over the old one and starts PinList again. Before, it only downloaded a file in your browser

### Fixed
- **Windows:** starting a new version while the old one was still running did nothing and gave no message, so the old version stayed. The installer closes the old version first, and a second PinList no longer crashes when it hands over to the running one

### Changed
- **Windows:** everything PinList needs is in the installer, so you don't install the .NET Desktop Runtime anymore
- **Windows:** the single `PinList.exe` is no longer offered. To move to the installer, download `PinList-Setup.exe` from the [website](https://filipraic.github.io/pin-list/#download) and run it. **Get it** in version 2.12.1 and older opens that page. Your lists and settings stay. You can delete the old `PinList.exe` afterwards
- PinList is built with the .NET SDK 11.0.101

## [2.12.1] - 2026-12-24

Home screen widgets get their list's color, and keep up with it, on Android 17 and Xiaomi phones with HyperOS 4.

### Fixed
- **Android:** on Android 17 (also HyperOS 4 on Xiaomi phones), a home screen widget kept its old color, transparency and title when you changed them, until you removed the widget and added it again. Android sent the old look once more right after the new one. PinList now sends the new look last
- **Android:** on Xiaomi phones with HyperOS 4, the home screen widget could have the wrong color: a pink list was dark gray, with dark text that was hard to read. Dark mode wasn't the reason, so the fixes in 2.11.0 and 2.12.0 couldn't help. The new HyperOS home screen can share one color between all widgets that use the same image. Each list color now has its own image, and the icons and circles are sent in their final color

## [2.12.0] - 2026-12-05

Menus stay open while you pick a list's look, Xiaomi phones keep the widget's colors, and PinList runs on .NET 11.

### Fixed
- **Android:** on Xiaomi phones (HyperOS and MIUI) in dark mode, the home screen widget still lost its list's color and its text had the wrong contrast. HyperOS recolors apps in dark mode with its own method, which skipped the earlier fix. PinList now tells it to use Android's own rules, which leave the widget alone, and the widget is drawn with PinList's own theme instead of Android's default light one
- **Windows and macOS:** in a row of colors in a menu, moving with the arrow keys and then picking a color could leave a ring on every color you passed. Only the chosen color has a ring now

### Changed
- **Menus stay open** after you pick a color or flip a switch (**Transparent**, **Sync this list**), on the desktop and on the phone, so you see the change and can try another color right away. The ring moves to the new color. The other menu entries still close the menu, and turning on sync while signed out still closes it for the Google sign-in. A category's color in its right-click menu on the desktop works the same way
- **Windows:** PinList now needs the [.NET 11 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/11.0) instead of the .NET 10 one. If it's missing, Windows offers a download link the first time you start PinList. The Mac app and the Android app bring everything they need, as before
- PinList is built with .NET 11 (Android 17, API level 37). The exact .NET SDK for every build is pinned in `global.json`, so local builds, the CI and the releases always use the same one

## [2.11.0] - 2026-12-03

PinList stays out of the taskbar and the Dock, phone widgets keep their list's color, and feedback can carry screenshots.

### Added
- **Android:** a **Transparent widgets** switch in a list's menu. It's the same setting as **Transparent** on a desktop widget and syncs with it, but on the phone it only changes the home screen widgets. The list screen in the app stays solid
- **Feedback:** the [feedback page](https://filipraic.github.io/pin-list/feedback) takes up to 3 attachments (screenshots, photos, PDFs and .txt, .csv or .log files, 8 MB in total) when sending by email. Photos are made smaller and their location data is removed before sending

### Fixed
- **Windows:** the widgets showed up in the taskbar again after Show desktop or after bringing them to the front. They stay out of it now
- **Android:** on some phones (HyperOS on a Xiaomi, in dark mode) the system recolored the home screen widget, so a pink list turned gray with changed text colors. The widget now keeps its list's own colors

### Changed
- **Windows and macOS:** nothing of PinList is in the taskbar or the Dock anymore, also not while the PinList window is open. Open it from the tray or menu bar icon. The PinList window has no minimize button, and on macOS there's no PinList menu at the top of the screen

## [2.10.1] - 2026-11-24

The new version window no longer stays on top of every other window.

### Fixed
- **Windows and macOS:** the window that says a new version is out (and the question at first start whether PinList may check for updates) stayed on top of every other app until you closed it. It still opens in front so you see it, but other windows can now go over it like over any other window

## [2.10.0] - 2026-11-22

Release notes in Settings, a tray menu you can see again, and a website that search engines understand better.

### Added
- **Release notes** in **Settings** (under *Help*) show what's new. While a newer version is out, you see its notes with **Get it** and **Later**, like when PinList first found it. Otherwise you see the notes of the version you have. Those come with the app, so they show offline and PinList doesn't ask GitHub for them

### Fixed
- **Windows:** right-clicking PinList's icon among the taskbar's hidden icons (the **^** popup) opened its menu behind that popup, out of reach. The menu now opens in front of it

### Changed
- The website tells search engines more: a sitemap, the address of each page, a clearer title for the home page and a description of PinList as a free app. Links to the website shared in chats and social media show its preview picture on every page, not only on the home page

## [2.9.1] - 2026-11-17

Fixes from a pass over the whole code: safer loading, steadier sync, and Android keeps your lists out of the phone's backup.

### Fixed
- **Your lists are safe when another program holds the data file at start.** A backup or antivirus program that had `data.json` open while PinList started made PinList treat the file as damaged: it loaded the last backup and later saved that over your current lists. PinList now tries again for two seconds. If the file still can't be opened, it says so and saves nothing in that run, so the file stays as it is
- **Android: PinList's data is no longer part of Android's backup to Google or of the copy to a new phone.** The copy carried the phone's sync identity along, so the old and the new phone could overwrite each other's synced changes. It also means lists really are saved only on the phone unless sync is on, as the privacy policy says. Move lists to a new phone with sync or with **Export** and **Import**
- **Sync keeps trying behind a Wi-Fi login page.** A hotel or airport network that answers every request with its own page stopped sync without any sign. It now counts as no connection: the sync icon shows it and PinList tries again
- **Sign out and delete cloud data** could leave a list's file in Google Drive when a sync started at the same moment. The sync now waits and uploads nothing
- The delete question for a list says *1 category and 1 item* (was *1 categories and 1 items*), on the phone *with 1 item*
- Setting a reminder to the time it already has no longer adds a step to **Undo**
- **Settings** said that **Sign out and delete cloud data** signs you out *on this device*. It signs out every device, and now says so

### Changed
- **Android:** an item with a reminder shows a small bell on the home screen widget, next to its due date
- The sync button's tooltip says *Syncing*, like Settings and the Android widget (was *Syncing…*)
- The privacy policy says that the Android app's data stays out of Android's backup, and has a new section about the website itself: it is hosted by GitHub Pages and loads its fonts from Google Fonts (effective 16 November 2026)
- For developers: the release workflow can only read the repository except in the job that creates the release, and its one third-party action is used at an exact commit. Dependabot also watches the packages of `PinList.Core.Tests`. `package-mac.sh` removes its build folder when it's done

## [2.9.0] - 2026-11-11

Lists on the Android home screen, shorter texts in the app, and tidier docs.

### Added
- **Android: home screen widgets.** Put a list on the home screen, one widget per list, as many as you like. The widget has the list's own color. It comes in two sizes, 3 × 3 cells and a narrow 2 × 3, and both can be resized after placing
- On the widget, tap a circle to complete an item (**Undo** shows for a few seconds), tap a category to collapse or expand it, and tap **+** to add items in a small box that stays open for the next one. Tapping an item's text opens it in PinList, and the arrow opens the list
- A widget shows what you change on the phone right away. Changes from other devices arrive like on the phone itself: within about 20 seconds while PinList is open, about every 15 minutes while it's closed. On a synced list the widget has a sync button for right now, and changing something on the widget syncs too
- The sync button says what happens in a short message over the home screen: *Syncing*, then *Synced*, or that you're offline or what went wrong. The button is faded while the sync runs
- The box that adds items and the screen that asks for the list look like the app's own menus: its colors, in the theme chosen in Settings, with the categories as a row of chips
- If a widget's list is deleted, the widget says so and offers **Choose a list**
- **Android:** a tap on a widget's item opens PinList on that item and highlights it for a moment. PinList waits for its screen before it shows the list, so no rows come up without their text

### Changed
- **⋯ → Remove from desktop** is now **Hide widget**, and the **On desktop** switch in All lists is now **Widget**. The delete question offers **Hide widget instead**
- Shorter texts across the app: the update question, the import question (**Add to my lists**, **Replace everything**), the sync messages, the sign-in window, the archive and a few screen reader announcements. They say the same in fewer words
- A new version is announced as *PinList x.y.z is out* everywhere (the popup said *is available*)
- The README and the website were tightened: shorter sentences, less repetition, and the home screen widget is described. The install headings in the README lost their dash, and the website's *Install steps* links follow

## [2.8.1] - 2026-11-09

The feedback form shows your system correctly.

### Fixed
- **Send feedback** filled in Windows 11 as *Microsoft Windows 10.0*, because Windows 11 still reports version 10.0. It now says *Windows 11* (or *Windows 10*) with the release and build, like *Windows 11 26H2 (build 26300.9711)*. A Mac shows *macOS 15.1*

### Changed
- **Android:** the feedback form also gets the Android version and the phone's model, like *Android 15 (Xiaomi 23078PND5G)* (was only *Android*), which helps with problems that only some phones have. You can still change or clear it before sending. The privacy policy says so

## [2.8.0] - 2026-11-09

Send feedback from the app, a light mode for the website, and no more *00:00* for new reminders.

### Added
- **Send feedback** in **Settings** (under *Help*) opens the new [feedback page](https://filipraic.github.io/pin-list/feedback) on the website. Report a bug, suggest an idea or ask a question by email (no account needed, your email only if you want a reply) or as a GitHub issue. The PinList version and your system are filled in, and you can change or clear them before sending. PinList itself sends nothing
- The website has a **Feedback** link at the top of every page
- The website has a light / dark switch at the top right of every page. It starts dark and remembers your choice in the browser

### Changed
- A new reminder starts with an empty time box (before, an item with a due date had *00:00* in it). Changing a reminder still shows its time
- The privacy policy has a section about feedback: what is sent, by whom (FormSubmit relays the emails) and what it's used for (effective 9 November 2026)

## [2.7.1] - 2026-11-08

Small fixes for screen readers, and more tests.

### Fixed
- Screen readers no longer read a stray character in items with Windows line breaks (for example text pasted from another app). It happened in the item's spoken name, in the archive and in the *Undone: ...* announcement
- **macOS:** the README explains the Keychain password prompt after an update. It is your Google sign-in, and **Always Allow** stops it until the next update

### Changed
- About 50 new tests, for the phone screens, the widgets, Settings, sync and the update check. CI now fails below 90 % of branches covered (was 92 %), so a small change doesn't fail the build by chance

## [2.7.0] - 2026-11-08

A new version is easier to notice, and you see what's new in it.

### Changed
- When PinList finds a new version, it shows a window with what's new in it (the release notes), with **Get it** and **Later**. On the phone it's a sheet from the bottom instead of a bar that went away after a few seconds, on Windows and macOS it's a dialog instead of a notification. It shows once for each version
- **Get it** downloads the new version for your device right away: **PinList.exe** on Windows, **PinList.zip** on a Mac, **PinList.apk** on Android. Before, the desktop opened the GitHub release page. If a release doesn't have that file, it opens the Download section of the website
- While a new version is out, **Settings** has a dot (in the bottom bar on the phone, in the sidebar of the PinList window on the desktop), and on the desktop the **Check for updates** row has a **Get it** button
- **Android:** the first start question about updates has a short title (*Check for updates?*) with the explanation under it, instead of a long title that was cut off, and two clear buttons: **Don't check**, and **Check for updates** below it
- The privacy policy says that the update check also reads the release notes of the latest version, and that the switch is in **Settings** (effective 8 November 2026)
- The downloads have shorter names: **PinList.apk** (was *PinList-android.apk*) and **PinList.zip** (was *PinList-mac-arm64.zip*, still for Macs with Apple Silicon). The Mac app comes zipped because it's a folder. Links to the old names don't work for new versions. PinList 2.6.0 and older on Android open the release page instead of downloading the APK directly

### Fixed
- A look for a new version that couldn't reach GitHub (no internet yet when PinList starts with the computer, or GitHub down) is tried again when the network comes back (desktop) or when you open PinList again (phone), instead of a day later. An error answer from GitHub no longer counts as *no new version*

## [2.6.0] - 2026-11-07

Drag lists into order on the desktop too, and the order syncs. Reminders stay until you've seen them.

### Added
- **All lists** on Windows and macOS: drag a card to put the lists in another order, and drag items and categories in an open list, like on the phone. With a mouse the drag starts as soon as you move, right click still opens the menu. Ctrl+Z undoes a move
- The order of the lists syncs: move a list on one device and your other devices show it in the same place. Each list keeps its own place, so moving one list on the PC and another on the phone both stay

### Changed
- An overdue due date says how long it's overdue (*1 day overdue*, *3 days overdue*) instead of the date, on the widgets and on the phone. The tooltip and screen readers still say the date (*was due Wed 4 Nov*)
- The cards in All lists (desktop) and Lists (phone) start their preview with the items that have a due date, the one due first at the top, each with its due date on the right (red when overdue)
- **Windows:** a reminder is a Windows notification that stays on the screen until you dismiss it, with **Show** and **Dismiss** buttons. Before, it went away after a few seconds. Clicking it shows the item
- **macOS:** a reminder is a macOS notification in the alert style that stays until you close it (**Persistent**, called **Alerts** before macOS 15) (PinList asks for permission once). Clicking it shows the item. If notifications are off for PinList, it uses its own small window as before, which now also stays until you close it. When notifications are off, the alert style isn't Persistent / Alerts, or Show in Notification Center is off, **Settings** shows a *Reminders* row that says so, with a button to PinList's page in System Settings (macOS doesn't let apps change these)

### Fixed
- **macOS:** the widgets showed on top of apps in full screen (the green button). A widget now stays on the desktop (Space) where you put it instead of showing on every Space, so it never covers a full screen app. To have a widget on another desktop, move it there with Mission Control
- **macOS:** the preselected button of a dialog (e.g. **Check for updates** on first start) looked square. The keyboard focus ring was cut off at the button's edges. It now goes around the button's rounded corners with a small gap, on Windows too

## [2.5.1] - 2026-11-04

### Fixed
- **macOS:** PinList 2.5.0 quit right after starting ("PinList quit unexpectedly"). Its menu bar menu was replaced in a way the macOS menu code rejects. The menu now stays the same and only its entries change, and a menu that can't be updated no longer stops PinList

## [2.5.0] - 2026-11-04

A clean start for new users, and PinList is easier to find on a Mac.

### Added
- **macOS:** a Dock icon, a Cmd+Tab entry and the PinList app menu (**Settings** ⌘,, **All lists**, **Archive**) while the PinList window is open. With the window closed, PinList lives only in the menu bar as before

### Changed
- New installs start with no lists. All lists (desktop) and Lists (phone) say *No lists yet, create one to get started*, with **New list** ready to press. The desktop opens the PinList window on first start
- A new device that signs in to sync no longer gets an extra empty list next to the synced ones

### Fixed
- **macOS:** opening PinList again from Finder, Launchpad or Spotlight while it runs now shows its widgets, or the PinList window when no list is a widget. Before, nothing happened
- **macOS:** the menu bar icon is a template image, so macOS colors it for light and dark menu bars
- PinList starts even when the system can't create its tray / menu bar icon (it notes this in the log)
- **macOS:** the menu bar icon now shows. It was never handed to the system, so it didn't appear and wasn't listed in System Settings → Menu Bar
- **Sign out** signs out only this device. Before, it removed PinList's access at Google, which signed out every device. **Sign out and delete cloud data** still signs out everywhere
- **Android:** signing in works again after PinList's access was removed on another device. Before, Google Play services kept handing out the old token and every sign-in failed with "Google userinfo answered HTTP 401"

## [2.4.0] - 2026-11-03

One look on Windows, macOS and Android: the Inter font, the same colors and icons, menus without submenus, one PinList window on the desktop and a bottom bar on the phone.

### Added
- **Settings** page with Appearance (System, Light or Dark), Google Drive sync, start at login, check for updates, export, import and the data folder. On the desktop it is a section of the PinList window (**⋯ → Settings** or the tray / menu bar menu), on the phone the **Settings** tab. Each group is a box of rows: the Google account with a sync status dot, and buttons on the right of each row on the desktop or rows you tap on the phone
- One **PinList window** on Windows and macOS with a sidebar: **All lists**, **Archive** and **Settings**. It replaces the separate All lists and Archive windows
- An **Undo** pill at the bottom of a widget for a few seconds after completing an item (Ctrl+Z still works)
- A **bottom bar** on the phone with **Lists**, **Archive** and **Settings**, and a labeled **New list** button. Lists, menus and screens slide and fade in

### Changed
- The **Inter** font is bundled and used on all three platforms
- A new look for widgets and lists: a header with a line under it, each category with a dot, its name and an item count in its own color, a guide line down the items, outlined check circles and pill-shaped due date and reminder chips. Category colors get a readable shade on every list color (the colors in `data.json` don't change)
- A new complete animation: the circle fills and pops, the tick draws itself, the text is crossed out, then the row slides away and the rows below glide up
- Collapsing or expanding a category opens and closes its items smoothly, and the arrow turns
- **+ Add item** on the phone has a plus under the check circles, like on the desktop. The archive search on the phone has a magnifier and rounder corners
- Switches and accent buttons use the PinList accent color instead of the system color, and the reminder bell icon is cleaner
- Menus have no submenus. **⋯** has a row of list colors, **Transparent** and **Sync this list** switches, and every entry has an icon. The category menu has a row of colors too. The tray / menu bar menu is shorter: **All lists**, **New list**, **Archive**, **Show all widgets**, **Settings** and exit
- "Window" is now "list" everywhere you see it (**New list**, **Delete list**, **Sync this list**). **Show all windows** is **Show all widgets**
- The **Widget** switch on cards is now **On desktop**, and All lists has a **+ New list** card
- The archive is grouped by day, shows the list and the added date under each item, and has restore and delete buttons on the row under the mouse (desktop) or in a sheet (phone). On the desktop there are also **Restore** and **Delete** buttons under the list for the selected items, showing their shortcuts (Enter and Del). The shortcuts work wherever the keyboard is in the archive, except in the search box
- On a Mac, shortcuts are shown with the Mac keys (⌘Z, ⌘C, ↩, ⌫, ⌥↑) in menus, the archive and messages. ⌘ works where Windows uses Ctrl (undo, search, moving and resizing a widget), and the delete key deletes a selected item, category or archived item
- On the phone, the list menu has a row of colors and a **Sync this list** switch, and sheets have a grab handle, icons and close when swiped down. The ⋮ menu of the first screen is gone, its entries are in **Settings**

### Fixed
- The font on Android looked wrong because no font was set

## [2.3.0] - 2026-11-02

Choose which lists are widgets on each computer, copy items as text, and fixes for shutting down Windows and for the Mac app.

### Added
- **All lists** on Windows and macOS: every list as a card, like on the phone, in one window (tray / menu bar menu or **⋯ → All lists**). Click a card to open and edit the list, right-click it for its menu
- A **Widget** switch on every card in **All lists**. A list can be a widget on one computer and not on another, and lists still sync either way. The choice stays on each computer (`widget` in `data.json`, see the [data format](https://filipraic.github.io/pin-list/data-format))
- **⋯ → Remove from desktop** hides a widget without deleting the list (Ctrl+Z brings it back). When the last widget goes, **All lists** opens. Deleting a synced list also offers **Remove from desktop instead**
- **Copy items** as text, one item per line: **Copy** in an item's menu, **Copy items** in a category's menu and **Copy all items** in a list's menu, on the desktop and the phone. On the desktop also **Ctrl+C** (the selected item or category) and **Ctrl+Shift+C** (the selected item's category), **Cmd+C** on a Mac
- Every widget's **⋯** menu has a **PinList** submenu with the app settings: Google sync, start at login, check for updates, the data folder and exit
- On Android, notifications show the PinList check mark in the status bar and the app icon in the notification

### Changed
- A reminder is removed once it rang, on every device, also when the device that rang it syncs with one still on 2.2.0. Due dates stay, so overdue items still turn red
- On Android, list names, category names and items start with a capital letter (the keyboard can still switch to lowercase)
- On a Mac the exit entry is called **Quit PinList**
- A release now waits for the Build of its commit and publishes nothing if it failed (tests, coverage and all three apps). The release no longer runs the tests a second time
- Build runs skip commits that only change the website, Markdown files or the license, the Windows build no longer installs the Android tools, and Dependabot puts all GitHub Actions updates in one pull request

### Fixed
- Windows no longer says that PinList is preventing shutdown or restart. PinList saves and closes right away
- On a Mac, **Cmd+Q** and Quit in the Dock quit PinList (before, only deleting every window let it quit)
- On a Mac, PinList no longer shows in the Dock and Cmd+Tab, and the menu bar shows **PinList** instead of "Avalonia Application"
- After a reminder rang, the item's menu no longer offers **Remove reminder** for a reminder that isn't shown anywhere
- The Build of 2.2.0 failed on test coverage, which the release didn't check. Coverage is back above the limit

## [2.2.0] - 2026-11-02

PinList can now tell you when a new version is out, and dragging on Android is smooth.

### Added
- **Update check**, on Windows, macOS and Android. On first start PinList asks whether it may look for new versions. If you say yes, it asks GitHub about once a day for the number of the latest release. Nothing about you or your lists is sent ([privacy policy](https://filipraic.github.io/pin-list/privacy)). PinList never installs anything by itself
- When a new version is out, the desktop shows a notification once and the tray / menu bar menu starts with **Get PinList x.y.z**, which opens the release page. On Android a bar with **Get it** appears once and the ⋮ menu gets **Get PinList x.y.z**, which downloads the new APK in the browser
- **Check for updates** in the tray / menu bar menu and **⋮ → Updates** on Android change the answer at any time
- `data.json` gets two optional settings for this, `checkForUpdates` and `updateAnnounced`. The data format stays at version 1 ([data format](https://filipraic.github.io/pin-list/data-format))

### Changed
- The privacy policy has a new section about the update check (effective 2 November 2026)

### Fixed
- Smoother drag and drop on Android. The card, item or category you drag now stays under your finger instead of jumping from slot to slot, and slides into its place when you let go
- On Android, dragging a card or category over a taller one no longer makes the two swap back and forth. They swap once your finger is past the middle of the other one
- On Android, a dragged item is drawn above the rows below it instead of sliding under them, and the round check button no longer jumps ahead of its row while rows slide
- On Android, scrolling while you hold a dragged row near the top or bottom edge runs at an even speed, and the row stays under your finger while the list scrolls

## [2.1.0] - 2026-11-01

Optional sync through your own Google Drive, on Windows, macOS and Android. Off until you sign in and turn it on for a list.

### Added
- **Google Drive sync** between any mix of Windows PCs, Macs and Android phones, per list: sign in from the tray / menu bar menu (*Google sync*) or the phone's ⋮ menu, then choose **Sync this window** / **Sync this list**. Changes are merged item by item – also after days offline on several devices – so no edit is lost and nothing you deleted comes back; an edit made after a delete on another device wins over the delete. Data goes only to a hidden app folder in your own Google Drive, never to a PinList server ([privacy policy](https://filipraic.github.io/pin-list/privacy))
- A sync icon in each list's header (and on the phone's cards) while signed in: synced, syncing, waiting while offline, or a problem with a click / tap to fix it
- On Android, sync also runs in the background about every 15 minutes, so a reminder set on the PC rings on the phone even when PinList is closed
- **Delete confirmations on the desktop**: deleting an item, a category or archived items asks first (Ctrl+Z still undoes), and so does emptying an item's text. Deleting a synced list says that it's deleted on your other devices too
- The Windows and Mac release builds include PinList's Google sign-in client, written from the repository secrets at release time (never stored in git). A build without it works as before, with sync unavailable
- A website on GitHub Pages ([filipraic.github.io/pin-list](https://filipraic.github.io/pin-list/)) with a short introduction, direct download buttons for Windows, macOS and Android, the [privacy policy](https://filipraic.github.io/pin-list/privacy) and the [data format](https://filipraic.github.io/pin-list/data-format). The last two were Markdown files before

### Changed
- *Replace everything* on import leaves synced lists alone, and exports never turn sync on for anyone who imports them
- Completed items keep their id in the archive, and every list, category and item gets a small change record in `data.json` (needed for merging). The data format stays at version 1, and 2.0.0 keeps the new fields ([data format](https://filipraic.github.io/pin-list/data-format))
- Releases need the `GOOGLE_CLIENT_ID` and `GOOGLE_CLIENT_SECRET` repository secrets and stop with an error if they're missing
- GitHub release notes are now the version's section of this changelog (the release stops if it's missing)
- Every build and release job, and every test step, has a time limit, so a hanging job fails within minutes
- A new app icon on every platform (Windows, macOS, Android, the tray and the menu bar): the PinList logo from the website, a blue outlined check on a dark tile. The Mac app icon is now sharp on Retina screens too
- Menu items and buttons no longer end with "…" (e.g. *Export*, *Color*, *Add reminder*)

### Fixed
- Starting PinList while it's already running now always brings the widgets to the front (the signal to the running app could get lost)
- On Android, opening PinList again after leaving it with Back now shows the lists reliably (the closing screen could still hold them)
- On Android phones set to US English (or another language that writes the month first), opening the archive could crash the app or change when an item was completed. It happened for items completed on a day from the 1st to the 12th of a month

## [2.0.0] - 2026-10-31

PinList now runs on Windows, macOS and Android, from one codebase.

### Added
- **macOS app** (Apple Silicon): the same desktop widgets, on every Space and out of the Dock and Cmd+Tab, with a menu bar icon instead of the tray icon, starting at login, reminders and the same archive, export and import. Not notarized – see the README for opening it the first time
- **Android app**: a card for every list on the first screen (color, item count, overdue items and a short preview); tap to open a list full screen. Press and hold for menus (due date, reminder, move to another list, color, rename, delete), press and drag to reorder cards, items and categories (the other rows slide out of the way), an *Undo* bar after changes, the archive, app theme, export and import. Reminders are notifications that arrive also when the app is closed
- Lists can be moved between devices with export and import; the data file is the same everywhere ([data format](https://filipraic.github.io/pin-list/data-format))
- Releases include `PinList-mac-arm64.zip` and `PinList-android.apk` (signed), each with a SHA-256 checksum
- Items, categories and lists slide to their new place when they're reordered

### Changed
- The Windows app is rebuilt on Avalonia (instead of WPF), shared with macOS and Android. It looks and works as before, keeps your data and settings, and still needs the .NET 10 Desktop Runtime
- The data format starts over at version 1: times are saved without a time zone offset (a reminder at 9:00 stays at 9:00 on every device), and fields from newer versions are kept when an older version saves. Files from 1.x are no longer read
- One version number for every app, in `Version.props`
- The UI tests run headless (no hidden desktop needed), and the data logic is also tested on macOS and Linux

## [1.1.1] - 2026-10-31

### Fixed
- Widgets no longer move when a monitor goes to sleep, wakes up or another device is plugged into it. Only moves and resizes made by you are saved (mouse, Ctrl+Arrows and Win+Arrows), and widgets go back to their place once the monitors settle (also after waking the PC from sleep)

## [1.1.0] - 2026-10-21

### Added
- Due dates and reminders: right-click an item → *Add due date* / *Add reminder*. Reminders appear as Windows notifications; ones missed while PinList was closed are shown on start
- App theme for menus, dialogs and the archive: follows the Windows light/dark setting by default, or choose *Light* / *Dark* (⋯ menu or tray menu)
- Export and import of all widgets and the archive (add next to your lists, or replace everything with a safety copy)
- Starting PinList while it's already running brings its widgets to the front
- Undo for restoring from the archive, editing, renaming, recoloring, moving and adding items and categories
- The archive tells you when a restored item went to another category because its own was deleted
- Tests for the whole app (about 280), including UI tests that run the real app on a hidden Windows desktop; 100 % of lines covered, and CI fails if coverage drops below 99 % (lines) / 92 % (branches)
- Release checks that the tag matches the csproj version, and publishes a SHA-256 checksum next to the exe
- Dependabot updates for GitHub Actions and test packages
- Accessibility:
  - Full keyboard support in widgets: focusable items and categories, Space completes, Enter/F2 edits, Delete deletes, Alt+Up/Down moves, context menu key opens the menu, Ctrl+Arrows move and Ctrl+Shift+Arrows resize the widget; focus stays in place after deleting, completing and editing
  - Screen reader support: names for every button and field, items read with due date and reminder, categories with item count and collapsed state, expand/collapse pattern, dialog titles, and announcements for completing, deleting, moving, undoing and restoring
  - Windows contrast themes are used everywhere when turned on
  - The Windows text size setting is applied to all windows
  - Visible keyboard focus outline everywhere, including calendar days and archive rows
  - Bringing widgets to the front (tray icon, second start) puts keyboard focus in them

### Changed
- Daily backups are also made while PinList keeps running, not only when it starts
- `log.txt` is rotated to `log.old.txt` after 1 MB
- Errors on background threads are logged too
- Widgets are checked against each monitor separately, so a widget can't get stuck in a spot no monitor shows; new windows open on the monitor of the widget (or of the mouse, from the tray)
- The data file has a format version with upgrade steps; a copy is kept before upgrading
- Log messages are all in English
- Fixed: a new category's name box now starts with "New category" selected and focused (before, it could start empty and unfocused)
- Fixed: clicking a widget's header no longer brings back the highlight of the last clicked item
- The list area of a widget is no longer an invisible Tab stop
- Small grey text and the overdue color in widgets have at least 4.5:1 contrast on every widget color (checked by a test); the complete circle and collapse button have 24 × 24 px click targets
- README: correct branch name (`master`) and clone URL

## [1.0.0] – 2026-10-18

First public release.

### Features
- Desktop widgets that stay visible on Win+D, hidden from the taskbar and Alt+Tab
- Multiple widgets with saved position and size, optional position lock
- Colored, collapsible categories
- Add, edit, complete and delete items; multi-line items with Shift+Enter
- Drag-and-drop reordering of items and categories, also between widgets, with auto-scroll at the edges
- Delete key for the highlighted item or category, Ctrl+Z undo
- Archive of completed items with completion date and time, search, restore and permanent delete
- Dark, light and pastel widget colors with optional transparency
- Dark, rounded menus, tooltips and dialogs
- Tray icon with quick actions and *Start with Windows*
- Local JSON storage with atomic writes and 7 daily backups
