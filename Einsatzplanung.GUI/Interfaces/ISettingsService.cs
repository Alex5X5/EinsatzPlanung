namespace Einsatzplanung.GUI.Interfaces;

public interface ISettingsService {

	public bool IsBrightMode { get; set; }

	public bool IsLeveltopicsEnabled { get; set; }
	public bool isGroupTopicsEnabled { get; set; }

	public void SaveSettings();
	public void LoadSettings();
}
