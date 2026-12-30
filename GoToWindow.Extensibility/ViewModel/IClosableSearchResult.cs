namespace GoToWindow.Extensibility.ViewModel
{
	/// <summary>
	/// Can be implemented by search results that can be closed from the list
	/// </summary>
	public interface IClosableSearchResult : ISearchResult
	{
		/// <remarks>
		/// Not called from the UI thread
		/// </remarks>
		/// <returns>True once closed, to remove the search result from the list. False if it is still opened, e.g. to ask for a confirmation.</returns>
		bool Close();
	}
}
