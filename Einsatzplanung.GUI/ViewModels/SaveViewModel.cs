namespace Einsatzplanung.GUI.ViewModels;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzplanung.Types.Models;
using Einsatzplanung.Types.Models.Generation;
using Einsatzplanung.GUI.Services;
using Einsatzplanung.GUI.Interfaces;
using Einsatzplanung.Util.Services;
using Einsatzplanung.Input.Interfaces;
using Einsatzplanung.Excel.Interfaces;
using Einsatzplanung.Generation.Services;

public partial class SaveViewModel : ViewModelBase {

	private readonly IPopupService popupService;
	private readonly GeneralConfigService configService;

	public ObservableCollection<ClassSelectionItem> ClassesNamesForSave { get; } = new();

	[ObservableProperty]
	private string selectedFolderPath = PathService.DOWNLOADS_DIRECTORY;

	public SaveViewModel(IPopupService popupService, GeneralConfigService configService) {
		this.popupService = popupService;
		this.configService = configService;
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
		var generator = App.GetRequiredService<SolverGeneratorService>();
		var export = App.GetRequiredService<IPlanExportService>();
		var config = new GeneratorConfig() {
			GroupsToExport = ClassesNamesForSave.Select(card => new KeyValuePair<Guid, bool>(card.Config.Id, card.IsSelected)).ToDictionary()
		};
		try {
			var watch = Stopwatch.StartNew();
			var plan = await generator.GeneratePlanAsync(config);
			await export.ExportPlanAsync(GetFileName(), plan);
			_ = popupService.NotifyAsync("Export Erfolgreich", "Einsatzplan erfolgreich exportiert");
			watch.Stop();
			Console.WriteLine($"Generating took {watch.ElapsedMilliseconds} ms");
		} catch(Exception e) {
			_ = popupService.WarnAsync("Fehler", e.Message);
		}
	}

	private string GetFileName() {
		int year = configService.YearStartDate.Year;
		return Path.Join(SelectedFolderPath, $"Einsatzplan_{year}_{year+1}.xlsx");
	}
}