using System.Windows;
using GoToWindow.Themes;

namespace GoToWindow.Windows
{
	public partial class UpdateWindow
	{
		public UpdateWindow()
		{
			Theme.Apply();
			InitializeComponent();
		}

		private void Button_Click(object sender, RoutedEventArgs e)
		{
			Close();
		}
	}
}
