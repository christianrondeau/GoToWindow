# GoToWindow - Plugins

GoToWindow is extensible. Even the core functionality is a plug-in, that can be replaced if you wish. You can also write your own!

## Creating your own plugin

**Warning! This is an alpha, and the plug-in signature is subject to change.**

### GitHub Project Naming

Plugins for GoToWindow, when open sourced on GitHub, should be named `GoToWindow-Plugin-YourPlugin`. This will make it easier to discover plug-ins for other people. Also, let us know!

If you think your extension should be part of GoToWindow's core, or if you need additional control on how things are displayed or handled from within your plug-ins, please create an issue.

### Writing your first plugin

Create a `net11.0-windows` class library, with `<UseWPF>true</UseWPF>`. Plug-ins built for the .NET Framework (GoToWindow 0.7.4 and lower) must be rebuilt. We suggest the convention `GoToWindow.Plugins.YourPlugin` for the project name, to clearly see the difference between plug-ins and dependencies.

Next, reference the `System.ComponentModel.Composition` NuGet package ([MEF](https://learn.microsoft.com/dotnet/framework/mef/)) and `GoToWindow.Extensibility` (from GoToWindow's install directory).

Implement `IGoToWindowPlugin`, and add an `Export` attribute to your class so GoToWindow can discover it. Here is an example class:

    [Export(GoToWindowConstants.PluginContractName, typeof(IGoToWindowPlugin))]
    public class MyPlugin : IGoToWindowPlugin
    {
		public string Id { get { return "MyAmazingPlugin"; } }

        public string Name { get { return "My Amazing Plugin"; } }

        public GoToWindowPluginSequence Sequence
        {
            get { return GoToWindowPluginSequence.AfterCore; }
        }

        public void BuildList(List<IGoToWindowSearchResult> list)
        {
            list.Add(new MySearchResult());
        }
    }

Note the `IGoToWindowSearchResult`. You must implement your own to define what user control to show, how to filter it and what to do when it is selected. Here is an example implementation:

    public class MySearchResult : IGoToWindowSearchResult
    {
        public UserControl View { get; set; }

        public MySearchResult()
        {
            View = new MyWpfUserControl();
        }

        public void Select()
        {
            // Do something!
        }

        public bool IsShown(string searchQuery)
        {
            return true; // Filter based on properties, or custom conditions
        }
    }

Finally, place the compiled plugin dll file into the `GoToWindow\Plugins` directory, and restart GoToWindow.

### Extending the Existing List

Since you have access to the previous plugins list in BuildList, you can modify it and replace entries by your own. You'll need to find entries that implement `IWindowSearchResult`, which provide everything you need to interact with the window.

### Reusing the existing views

If you want to add new entries, but still use GoToWindow's existing display, you can extend the basic search results. Note that to use the `BasicListEntry` view, your search result must implement `IBasicSearchResult`.

If your search result does not extend `SearchResultBase`, it must implement `INotifyPropertyChanged`, even if its properties never change. Otherwise WPF keeps it in memory, along with the window, every time the list is opened.


    public class CustomSearchResult : SearchResultBase, IBasicSearchResult, ISearchResult
    {
        private readonly IBasicSearchResult _item;

        public BitmapFrame Icon
        {
            get { return null; }
        }

        public string Title
        {
            get { return "My own entry!"; }
        }

        public string Process
        {
            get { return "Hello World"; }
        }

        public ChromeTabSearchResult()
            : base(() => new BasicListEntry())
        {
        }

        public void Select()
        {
            // Do Something
        }

        public bool IsShown(string searchQuery)
        {
            return IsShown(searchQuery, Process, Title);
        }
    }

### Ordering entries

Implement `IRankedSearchResult` to show the best matches first, usually with `SearchHelper.GetRank(searchQuery, Process, Title)`. Entries that do not implement it stay where they are in the list.

### Loading in advance

`BuildList` is called every time the list is opened, so it must be fast. If your plugin needs time to get ready, implement `IPreloadedPlugin`: `Preload` is called when GoToWindow starts, and should do its work in the background.

### Closing entries

Implement `IClosableSearchResult` to let users close your entries with `Ctrl` + `W`. Return `true` from `Close` once closed, to remove the entry from the list.

### Dark mode

The existing views follow the Windows light or dark mode. In your own views, use the same colors with `DynamicResource`, e.g. `Foreground="{DynamicResource GoToWindow.SecondaryTextBrush}"`. They are all listed in `GoToWindow/Themes/Light.xaml`.

### Debugging

If you have trouble debugging, you can use the `GoToWindow.log` files, which should be generated next to `GoToWindow.exe`. If you wish to do so, you can also reference `log4net.dll` in your project, and generate your own logs as needed.

Happy programming!