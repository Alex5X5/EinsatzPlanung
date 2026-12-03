namespace Einsatzplanung.GUI.ViewModels;

using CommunityToolkit.Mvvm.ComponentModel;

using System;

public partial class SettingsViewModel : ViewModelBase {
	[ObservableProperty]
	private bool toggleButton = true;
}
