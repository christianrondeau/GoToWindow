namespace GoToWindow.Extensibility
{
	/// <summary>
	/// Can be implemented by plugins that need time to get ready, so that opening the list stays fast
	/// </summary>
	public interface IPreloadedPlugin : IGoToWindowPlugin
	{
		/// <summary>
		/// Called when the application starts, unless the plugin is disabled. Must not block.
		/// </summary>
		void Preload();
	}
}
