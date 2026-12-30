# GoToWindow

> No more need for alt-tabbing through dozens of windows, or looking for your windows in the task bar. Simply press `Win` + `Tab` + `Tab`, type a few characters from the window title or process name you want to switch to and press enter. 

> For the keyboard maniacs.

**Warning! This is an alpha, and is stil being continuously improved.** Contributions are welcome!

[Official website](http://christianrondeau.github.io/GoToWindow/)

[Download latest release](https://github.com/christianrondeau/GoToWindow/releases)

![GoToWindow screenshot](http://christianrondeau.github.io/GoToWindow/images/GoToWindow_Screenshot_1.png)

## Requirements

64-bit Windows 10 or 11. Version 0.7.4 is the last one to support 32-bit and older versions of Windows.

## Usage

Launch `GoToWindow.exe`. You can also place it in in the Windows Startup menu to launch it automatically with Windows.

* Press `Win` + `Tab` + `Tab` to open the windows list. All windows are shown, with the most recently accessed first.

* Press the `Up` and `Down` arrows to navigate in the list, and press `Enter` to switch to the application.

* Start typing keywords to filter the list. Note that only windows that contain all words in either the window title _or_ the process name will be shown.

* The best matches are shown first: words starting with what you typed, then initials (e.g. `vsc` finds Visual Studio Code), then anything else containing it. Equal matches stay in the order of the last used windows.

* Installed applications are listed after the opened windows once you start typing. Select one to launch it.

* If nothing else is found for your query, press `Enter` to search directly in the Windows Search charm.

* Press `Ctrl` or `Alt` + `Number (1 - 9)` to directly open the application at the selected index from the list. You can choose to always show the numbers in the Settings.

* Press `Page Up` and `Page Down` to move by a whole page.

* Press `Ctrl` + `W` to close the selected window or tab. The list stays open.

* Press `Escape` to close the window.

## Tips and gotchas

* GoToWindow follows the light or dark mode chosen in the Windows settings (Personalization, Colors, app mode).

* To use GoToWindow within an application that runs with elevated privileges (Run as Administrator), GoToWindow must also run with elevated privileges, otherwise the native `Alt` + `Tab` will show up.

* By default, GoToWindow expands the tabs of web browsers, Windows Terminal and Windows Explorer. This slows down display a little bit. You can disable it in the Settings, under the Plugins tab.

* Windows 10 and 11 are supported, but there's a few glitches (icons and process name not showing up, some closed apps still showing up...)

## Bugs

If for some reason GoToWindow crashes, create an [issue](https://github.com/christianrondeau/GoToWindow/issues) (check if one already exists before).

Please include:

* Log (`GoToWindow.log` in the installation directory).<br />_Only include the last ~50 lines._
* Version of Windows
* Version of GoToWindow

## Plugins

GoToWindow is extensible. Even the core functionality is a plug-in, that can be replaced if you wish. You can also write your own!

### Built-in Plugins

* `GoToWindow.Plugins.Core`: Loads the core windows list, as shown by the native `Alt` + `Tab` screen. Also allows launching the Windows Search if no window fit.
* `GoToWindow.Plugins.ExpandBrowsersTabs`: Shows all tabs as separate windows. Includes Chrome, Edge, Firefox, Windows Terminal, Windows Explorer and Notepad++
* `GoToWindow.Plugins.ExplorerExtensions`: Show the full path of explorer windows instead of just the folder name. If a valid path is written, you can also open Windows Explorer with it.
* `GoToWindow.Plugins.InstalledApps`: Lists the applications of the Start menu after the opened windows, to launch them. You can disable it in the Settings, under the Plugins tab.

### Installing Additional Plug-ins

Simply drop the plug-in files under `GoToWindow\Plugins` directory, and restart GoToWindow.

### Writing your own Plug-ins

See the [Plugins](PLUGINS.md) document for more information on extending GoToWindow.

## Building

You need the [.NET 11 SDK](https://dotnet.microsoft.com/download) and PowerShell 7.

    dotnet build GoToWindow.slnx
    dotnet test GoToWindow.slnx

The tests open windows and send keys, so they need an unlocked desktop session.

### Releasing

GoToWindow is packaged and updated using [Velopack](https://velopack.io).

1. Run `.\ChangeVersion.ps1 -Version x.y.z`, commit and push to `master`.
2. Run the [Release workflow](https://github.com/christianrondeau/GoToWindow/actions/workflows/release.yml) on `master`. It builds the installer, portable zip and update packages, attests that they were built from this repository, and creates a draft release.
3. Review the draft and publish it. Installed versions will find it there, unless it is marked as a pre-release.
4. Update the version and the download links in `index.html` on the `gh-pages` branch.

To create the packages locally, run `.\Build.ps1`. They are created in `artifacts\releases`.

To verify that a downloaded file was built by the workflow: `gh attestation verify GoToWindow-win-Setup.exe --repo christianrondeau/GoToWindow`

**Do not add new versions to `Releases/RELEASES` on the `gh-pages` branch.** Only version 0.7.4 and lower read it, and 0.7.4 was shipped with a `SharpCompress.dll` that does not match its updater: installing any update fails, and GoToWindow does not start anymore. Its users must download and run the new `Setup.exe`, which replaces 0.7.4 and also repairs a failed update.

## Contributors

  * [Christian Rondeau](https://github.com/christianrondeau) - Main Developer
  * [David Cote](https://github.com/cotedav) - User Interface Design
  * [Other contributors](https://github.com/christianrondeau/GoToWindow/graphs/contributors)

## Thanks

<a href="https://www.jetbrains.com/buy/opensource/"><img src="http://resources.jetbrains.com/storage/products/resharper/img/meta/resharper_logo_300x300.png" width="150" height="150" alt="JetBrains Resharper" /></a>

Thanks JetBrains for providing a ReSharper license! This makes my life much easier (and I don't remember how to code without it)

## License

Copyright (c) 2015 Christian Rondeau. Licensed under the [MIT license](LICENSE.md).
