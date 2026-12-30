using System.Collections.Generic;
using System.Linq;

namespace GoToWindow.Plugins.ExpandBrowsersTabs.Explorer
{
	public class ExplorerFolder
	{
		public string Name { get; }

		/// <summary>
		/// Null for special folders, e.g. Home
		/// </summary>
		public string Path { get; }

		public ExplorerFolder(string name, string path)
		{
			Name = name;
			Path = path;
		}
	}

	public static class ExplorerTabPaths
	{
		/// <summary>
		/// Explorer does not tell which folder belongs to which tab. Folders are in the order in which the tabs were opened,
		/// so once tabs were moved, only the ones that have a unique name can be identified.
		/// </summary>
		/// <returns>The path of each tab, or null when it is unknown</returns>
		public static string[] Match(IList<string> tabNames, IList<ExplorerFolder> folders)
		{
			if (tabNames.SequenceEqual(folders.Select(folder => folder.Name)))
				return folders.Select(folder => folder.Path).ToArray();

			return tabNames
				.Select(name =>
				{
					var matches = folders.Where(folder => folder.Name == name).ToArray();
					return matches.Length == 1 ? matches[0].Path : null;
				})
				.ToArray();
		}
	}
}
