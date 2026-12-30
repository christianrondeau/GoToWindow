namespace GoToWindow.Extensibility.ViewModel
{
	/// <summary>
	/// Can be implemented by search results to show the best matches first. Other search results stay where they are in the list.
	/// </summary>
	public interface IRankedSearchResult : ISearchResult
	{
		/// <remarks>
		/// Only called when the search result is shown. The order of the list is kept for the same rank.
		/// </remarks>
		/// <returns>The higher the better, see <see cref="SearchHelper.GetRank"/></returns>
		int GetRank(string searchQuery);
	}
}
