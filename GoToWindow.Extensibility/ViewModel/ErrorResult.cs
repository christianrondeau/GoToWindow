using System;
using System.Windows.Controls;
using System.Windows.Media.Imaging;

namespace GoToWindow.Extensibility.ViewModel
{
	public class ErrorResult : SearchResultBase, IBasicSearchResult
	{
		private readonly Exception _exc;

		public ErrorResult(string message, Exception exc, Func<UserControl> viewCtor)
			: base(viewCtor)
		{
			Title = message;
			_exc = exc;
		}

		public void Select()
		{
		}

		public bool IsShown(string searchQuery)
		{
			return true;
		}

		public BitmapFrame Icon => null;

		public string Title { get; }

		public string ProcessName => "error";

		public string Error => _exc.Message;
	}
}