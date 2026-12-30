namespace GoToWindow.Extensibility.ViewModel
{
	/// <summary>
	/// Can be implemented by search results that replace a window by several entries, to find the previous window when the list is opened
	/// </summary>
	public interface ITabSearchResult : ISearchResult
	{
		IWindowSearchResult Window { get; }
	}
}
