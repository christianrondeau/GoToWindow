using System.Collections.Generic;
using System.Linq;
using GoToWindow.Extensibility;
using GoToWindow.Extensibility.ViewModel;

namespace GoToWindow.ViewModels
{
	public static class SearchResultsOrder
	{
		/// <summary>
		/// Keeps the matching results, with the best ones first. Results without a rank stay at the same place.
		/// </summary>
		public static List<ISearchResult> Apply(IEnumerable<ISearchResult> results, string searchQuery)
		{
			var shown = results.Where(result => result.IsShown(searchQuery)).ToList();

			var ranked = new Queue<ISearchResult>(shown
				.OfType<IRankedSearchResult>()
				.OrderByDescending(result => result.GetRank(searchQuery)));

			for (var i = 0; i < shown.Count; i++)
			{
				if (shown[i] is IRankedSearchResult)
					shown[i] = ranked.Dequeue();
			}

			return shown;
		}

		/// <summary>
		/// When the list is opened, the previous window is selected. The current one can have several entries, one for each tab.
		/// </summary>
		public static int GetPreviousWindowIndex(IReadOnlyList<ISearchResult> shown)
		{
			if (shown.Count < 2)
				return shown.Count - 1;

			var currentWindow = (shown[0] as ITabSearchResult)?.Window;

			if (currentWindow == null)
				return 1;

			for (var i = 1; i < shown.Count; i++)
			{
				if ((shown[i] as ITabSearchResult)?.Window.HWnd != currentWindow.HWnd)
					return i;
			}

			return 1;
		}

		/// <summary>
		/// Keeps the selected result, unless there is now a better one
		/// </summary>
		public static ISearchResult Select(IReadOnlyList<ISearchResult> shown, ISearchResult selected, string searchQuery)
		{
			if (shown.Count == 0)
				return null;

			var isAsGood = selected is IRankedSearchResult rankedSelection
				&& shown[0] is IRankedSearchResult best
				&& shown.Contains(selected)
				&& rankedSelection.GetRank(searchQuery) == best.GetRank(searchQuery);

			return isAsGood ? selected : shown[0];
		}
	}
}
