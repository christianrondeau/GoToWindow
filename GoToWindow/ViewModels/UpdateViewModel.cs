using GoToWindow.Updates;
using System;

namespace GoToWindow.ViewModels
{
	public class UpdateViewModel : NotifyPropertyChangedViewModelBase
	{
		private UpdateStatus _updateStatus;
		public UpdateStatus UpdateStatus
		{
			get => _updateStatus;
			set
			{
				_updateStatus = value;
				OnPropertyChanged("UpdateStatus");
			}
		}
	
		private bool _enabled;
		public bool Enabled
		{
			get => _enabled;
			set
			{
				_enabled = value;
				OnPropertyChanged("Enabled");
			}
		}

		private int _progress;
		public int Progress
		{
			get => _progress;
			set
			{
				_progress = value;
				OnPropertyChanged("Progress");
			}
		}

		public UpdateViewModel()
		{
			Enabled = false;
		}

		public void Update()
		{
			AppUpdater.Instance.Update(UpdateCallback, UpdateErrorCallback);
		}

		private void UpdateCallback(UpdateStatus updateStatus, int progress)
		{
			UpdateStatus = updateStatus;
			Progress = progress;
		}

		private void UpdateErrorCallback(Exception exc)
		{
			UpdateStatus = UpdateStatus.Error;
			Enabled = true;
		}
	}
}
