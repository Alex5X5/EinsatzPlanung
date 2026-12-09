namespace Einsatzplanung.GUI.Services;

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

using Einsatzplanung.GUI.Interfaces;
using Einsatzplanung.Util.Services;

public class SettingsService : ISettingsService {

	private const string SETTINGS_FILE_NAME = "settings.yaml";

	private const string LIGHT_MODE_KEY = "LightMode";
	private const string LEVEL_TOPICS_VIEW_KEY = "LevelTopics";
	private const string GROUP_TOPICS_VIEW_KEY = "GroupTopics";

	public event Action<string>? ThemeChanged;
	private string theme = "light";
	public string Theme {
		get => theme;
		set {
			string val = value.ToLower();
			if (val == theme)
				return;
			theme = val;
			ThemeChanged?.Invoke(theme);
		}
	}


	public bool IsBrightMode { get; set; } = false;

	public bool IsLeveltopicsEnabled { get; set; } = true;
	public bool isGroupTopicsEnabled { get; set; } = false;

	public void LoadSettings() {
		var settings = LoadFromFile();
		IsBrightMode = TryGetBoolSetting(settings, LIGHT_MODE_KEY, out var lightModeValue) ? lightModeValue : false;
		IsLeveltopicsEnabled = TryGetBoolSetting(settings, LEVEL_TOPICS_VIEW_KEY, out var levelTopicsValue) ? levelTopicsValue : true;
		isGroupTopicsEnabled = TryGetBoolSetting(settings, GROUP_TOPICS_VIEW_KEY, out var groupTopicsValue) ? groupTopicsValue : false;
	}

	public void SaveSettings() {
		var settings = new Dictionary<string, string> {
			{ LIGHT_MODE_KEY, IsBrightMode.ToString() },
			{ LEVEL_TOPICS_VIEW_KEY, IsLeveltopicsEnabled.ToString() },
			{ GROUP_TOPICS_VIEW_KEY, isGroupTopicsEnabled.ToString() }
		};
		SaveToFile(settings);
	}

	private static Dictionary<string, string> LoadFromFile() {
		var path = PathService.FilesPath(SETTINGS_FILE_NAME);
		if (!File.Exists(path))
			return [];
		var lines = File.ReadLines(path);
		return lines.Select(line => {
			var parts = line.Split(':');
			return new KeyValuePair<string, string>(parts[0].Trim(), parts[1].Trim());
		}).ToDictionary();
	}

	private static bool TryGetBoolSetting(Dictionary<string, string> settings, string key, out bool value) {
		if (!settings.TryGetValue(key, out var settingValue)) {
			value = false;
			return false;
		}
		if (!bool.TryParse(settingValue, out value)) {
			return true;
		}
		value = false;
		return false;
	}

	public void SaveToFile(Dictionary<string, string> settings) {
		var lines = settings.Select(pair => $"{pair.Key}: {pair.Value}");
		string text = string.Join(Environment.NewLine, lines);
		var path = PathService.FilesPath(SETTINGS_FILE_NAME);
		File.WriteAllLines(path, lines);
	}
}
