namespace Einsatzplanung.GUI.ViewModels;

using System.Threading;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzplanung.GUI.Interfaces;

public partial class SettingsViewModel : ViewModelBase {
	private readonly MainViewModel mainViewModel;
	private readonly ISettingsService settingsService;

	[ObservableProperty]
	[NotifyPropertyChangedFor(nameof(BrightnessToggleText))]
	private bool brightnessToggle = true;
	
	[ObservableProperty]
	private bool levelSelected = false;

	[ObservableProperty]
	private bool groupSelected = false;

	private string BrightnessToggleText => BrightnessToggle ? "Heller Modus aktiv" : "Dunkler Modus aktiv";

	public SettingsViewModel(MainViewModel mainViewModel, ISettingsService settingsService) {
		this.mainViewModel = mainViewModel;
		this.settingsService = settingsService;
	}

	protected override async Task OnLoadAsync(CancellationToken token) {
		await Task.Run(
			()	=> {
				BrightnessToggle = settingsService.IsBrightMode;
				LevelSelected = settingsService.IsLeveltopicsEnabled;
				GroupSelected = settingsService.isGroupTopicsEnabled;
			}
		);
	}

	protected override async Task OnUnloadAsync(CancellationToken token) {
		await Task.Run(
			() => {
				settingsService.IsBrightMode = BrightnessToggle;
				settingsService.SaveSettings();
			}
		);
	}

	partial void OnBrightnessToggleChanged(bool value) {
		//isLightModeSelected = value;
		//isDarkModeEnabled = !value;
	}

	[RelayCommand]
	private void GoBack() {
		mainViewModel.GoBack();
	}

	[RelayCommand]
	private void OnSelectLevel() {
		LevelSelected = true;
		GroupSelected = false;
		settingsService.IsLeveltopicsEnabled = true;
		settingsService.isGroupTopicsEnabled = false;
	}

	[RelayCommand]
	private void OnSelectGroup() {
		LevelSelected = false;
		GroupSelected = true;
		settingsService.IsLeveltopicsEnabled = false;
		settingsService.isGroupTopicsEnabled = true;
	}
}