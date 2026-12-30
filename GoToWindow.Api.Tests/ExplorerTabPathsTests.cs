using GoToWindow.Plugins.ExpandBrowsersTabs.Explorer;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace GoToWindow.Api.Tests
{
	[TestClass]
	public class ExplorerTabPathsTests
	{
		private static readonly ExplorerFolder[] Folders =
		{
			new ExplorerFolder("src", @"C:\alpha\src"),
			new ExplorerFolder("Home", null),
			new ExplorerFolder("src", @"C:\beta\src"),
			new ExplorerFolder("gamma", @"C:\gamma")
		};

		[TestMethod]
		public void Match_SameOrder_AllPathsAreKnown()
		{
			CollectionAssert.AreEqual(
				new[] { @"C:\alpha\src", null, @"C:\beta\src", @"C:\gamma" },
				ExplorerTabPaths.Match(new[] { "src", "Home", "src", "gamma" }, Folders));
		}

		[TestMethod]
		public void Match_TabsWereMoved_OnlyUniqueNamesAreKnown()
		{
			CollectionAssert.AreEqual(
				new[] { @"C:\gamma", null, null, null },
				ExplorerTabPaths.Match(new[] { "gamma", "src", "Home", "src" }, Folders));
		}

		[TestMethod]
		public void Match_NoFolders_NothingIsKnown()
		{
			CollectionAssert.AreEqual(new string[] { null }, ExplorerTabPaths.Match(new[] { "src" }, new ExplorerFolder[0]));
		}
	}
}
