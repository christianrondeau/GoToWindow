using System;
using System.ComponentModel;
using System.Windows.Controls;

namespace GoToWindow.Extensibility.ViewModel
{
	/// <remarks>
	/// Without <see cref="INotifyPropertyChanged"/>, WPF bindings keep every result, and the window showing it, in memory forever.
	/// </remarks>
	public abstract class SearchResultBase : INotifyPropertyChanged
	{
		public event PropertyChangedEventHandler PropertyChanged;

		private readonly Func<UserControl> _viewCtor;
		private UserControl _view;

		public UserControl View => _view ?? (_view = _viewCtor());

		protected SearchResultBase(Func<UserControl> viewCtor)
		{
			_viewCtor = viewCtor;
		}

		protected void OnPropertyChanged(string name)
		{
			PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
		}

		protected static bool IsShown(string searchQuery, params string[] fields)
		{
			return SearchHelper.IsShown(searchQuery, fields);
		}
	}
}
