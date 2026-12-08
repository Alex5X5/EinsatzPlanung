using Einsatzplanung.GUI.Interfaces;

namespace Einsatzplanung.GUI.ViewModels;

using Avalonia.Media;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzplanung.Excel.Interfaces;

using Einsatzplanung.Generation.Interfaces;
using Einsatzplanung.Generation.Services;

using Einsatzplanung.GUI.Services;
using Einsatzplanung.GUI.Interfaces;

using Einsatzplanung.Input.Interfaces;

using Einsatzplanung.Types.Models;
using Einsatzplanung.Types.Models.Generation;

using Einsatzplanung.Util.Services;

using Microsoft.Extensions.DependencyInjection;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

public partial class SaveViewModel : ViewModelBase {

	public System.Collections.ObjectModel.ObservableCollection<ClassSelectionItem> ClassesNamesForSave { get; } = new();

	[ObservableProperty]
	private string selectedFolderPath = PathService.DOWNLOADS_DIRECTORY;

	[ObservableProperty]
	private string errorString = "";

	private static readonly Color OkColor = Color.FromArgb(255, 76, 175, 80);	
	private static readonly Color ErrorColor = Color.FromArgb(255, 244, 67, 54);

	[ObservableProperty]
	private Brush messageColor = new SolidColorBrush(OkColor);

	public SaveViewModel() {
	}

	protected override async Task OnLoadAsync(CancellationToken token) {
		var groupService = App.GetRequiredService<IEntityService<Group>>();
		var groups = await groupService.GetEntitiesAsync();
		var items = await Task.Run(
			() => {
				return groups
					.Select(
						x =>
							new ClassSelectionItem {
								Name = x.Name,
								IsSelected = true,
								Config = x
							})
					.ToList();
			});

		ClassesNamesForSave.Clear();
		foreach (var item in items) {
			ClassesNamesForSave.Add(item);
		}
	}


	[RelayCommand]
	private async Task SavePath() {
		string? path = await FilePickerService.PickFolder("Ordner auswählen");
		if(!string.IsNullOrEmpty(path))
			SelectedFolderPath = path;
	}

	[RelayCommand]
	private async Task Export() {
		ErrorString = ""; //Resetting Error Message when trying to export again
		IPopupService popupService = App.GetRequiredService<IPopupService>();
		var generator = App.GetRequiredService<SolverGeneratorService>();
		var export = App.GetRequiredService<IPlanExportService>();
		var config = new GeneratorConfig() {
			GroupsToExport = ClassesNamesForSave.Select(card => new KeyValuePair<Guid, bool>(card.Config.Id, card.IsSelected)).ToDictionary()
		};
		try {
			MessageColor = new SolidColorBrush(OkColor);
			var watch = Stopwatch.StartNew();
			var plan = await generator.GeneratePlanAsync(config);
			await Task.Run(
				() => {
					export.ExportPlan(GetFileName(), plan);
				});
			_ = popupService.NotifyAsync("Export Erfolgreich", "Einsatzplan erfolgreich exportiert");
			watch.Stop();
			Console.WriteLine($"Generating took {watch.ElapsedMilliseconds} ms");
		} catch(Exception e) {
			ErrorString = e.Message;
			_ = popupService.WarnAsync("Fehler", e.Message);
		}
	}

	private string GetFileName() {
		int year = App.Current.Services.GetRequiredService<GeneralConfigService>().YearStartDate.Year;
		return Path.Join(SelectedFolderPath, $"Einsatzplan_{year}_{year+1}.xlsx");
	}
}