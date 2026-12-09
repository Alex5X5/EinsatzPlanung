using CommunityToolkit.Mvvm.Input;

using DocumentFormat.OpenXml.Math;

using Einsatzplanung.Util.Interfaces;

using System;

namespace Einsatzplanung.GUI.ViewModels;

using Microsoft.Extensions.DependencyInjection;
using CommunityToolkit.Mvvm.ComponentModel;

using Einsatzplanung.GUI;

public partial class MainViewModel : ViewModelBase {

	[ObservableProperty]
	private ViewModelBase currentPage;

	private ViewModelBase? previousPage;

	// Check if the current page is the import/edit/save page
	public bool IsImportPageActive => CurrentPage is ImportViewModel;
	public bool IsEditPageActive => CurrentPage is EditViewModel;
	public bool IsSavePageActive => CurrentPage is SaveViewModel;
	public bool IsSettingsPageActive => CurrentPage is SettingsViewModel;

	// Check again when the current page changes
	partial void OnCurrentPageChanged(ViewModelBase value) {
		OnPropertyChanged(nameof(IsImportPageActive));
		OnPropertyChanged(nameof(IsEditPageActive));
		OnPropertyChanged(nameof(IsSavePageActive));
		OnPropertyChanged(nameof(IsSettingsPageActive));
	}

	public void ChangePage<T>() where T : ViewModelBase {
		previousPage = null;
		CurrentPage = App.Current.Services.GetRequiredService<T>();
	}

	public MainViewModel() : base() {
		CurrentPage = App.Current.Services.GetRequiredService<ImportViewModel>();
	}
	
	[RelayCommand]
	private void OnNavBarClick(Type type) {
		if (CurrentPage.GetType() == type)
			return;
		previousPage = CurrentPage;
		switch (type.Name) {
			case nameof(ImportViewModel):
				CurrentPage = App.GetRequiredService<ImportViewModel>();
				break;
			case nameof(EditViewModel):
				CurrentPage = App.GetRequiredService<EditViewModel>();
				break;
			case nameof(SaveViewModel):
				CurrentPage = App.GetRequiredService<SaveViewModel>();
				break;
			case nameof(SettingsViewModel):
				CurrentPage = App.GetRequiredService<SettingsViewModel>();
				break;
			default:
				throw new InvalidOperationException($"Can not navigate to {type.Name}");
		}
	}

	[RelayCommand]
	private void OpenSettings() {
		if (IsSettingsPageActive)
			return;

		previousPage = CurrentPage;
		CurrentPage = App.Current.Services.GetRequiredService<SettingsViewModel>();
	}

	[RelayCommand]
	public void GoBack() {
		CurrentPage = previousPage ?? App.Current.Services.GetRequiredService<ImportViewModel>();
		previousPage = null;
	}
        
}