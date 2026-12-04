namespace Einsatzplanung.GUI.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;

using System;

public partial class SettingsViewModel : ViewModelBase {
	private readonly MainViewModel mainViewModel;

	public SettingsViewModel(MainViewModel mainViewModel) {
		this.mainViewModel = mainViewModel;
	}

	[ObservableProperty]
	private bool toggleButton = true;

	[CommunityToolkit.Mvvm.Input.RelayCommand]
	private void GoBack() {
		mainViewModel.GoBack();
	}
}
