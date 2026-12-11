namespace Einsatzplanung.GUI.ViewModels.Edit;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzplanung.Excel.Interfaces;
using Einsatzplanung.GUI.Interfaces;
using Einsatzplanung.GUI.Services;
using Einsatzplanung.Input.Interfaces;
using Einsatzplanung.Types.Models.Configuration;

public partial class AgeGroupPageViewModel : ViewModelBase, IEditViewChild {

	private IConfigExportService<AgeGroupConfig> exportService;
	private IConfigService<AgeGroupConfig> configService;
	private IConfigService<TopicConfig> topicService;
	private IConfigService<TeacherConfig> teacherService;
	private readonly IPopupService popupService;
	private List<TopicConfig> topicConfigs = [];
	private List<TeacherConfig> teacherConfigs = [];

	public ObservableCollection<AgeGroupCardViewModel> Cards { set; get; }

	[ObservableProperty]
	private int activeAgeGroupCardIndex = -1;

	[ObservableProperty]
	private int activeGroupCardIndex = -1;

	[ObservableProperty]
	private AgeGroupCardViewModel? activeCard = null;

	public AgeGroupPageViewModel(IConfigService<AgeGroupConfig> configService, 
		IConfigExportService<AgeGroupConfig> exportService, 
		IConfigService<TopicConfig> topicService, 
		IConfigService<TeacherConfig> teacherService,
		IPopupService popupService) 
	{
		this.exportService = exportService;
		this.configService = configService;
		this.topicService = topicService;
		this.teacherService = teacherService;
		this.popupService = popupService;
		Cards = [];
	}

	[RelayCommand]
	public void AddCard() {
		ActiveCard?.AddGroupCommand?.Execute(null);
	}

	[RelayCommand]
	public void AddAgeGroup() {
		var group = new AgeGroupConfig() {
			Id = Guid.NewGuid(),
			Name = "",
			Groups = []
		};

		Cards.Add(new AgeGroupCardViewModel(
			group,
			RedirectToCardCommand,
			RemoveCardCommand,
			topicConfigs,
			teacherConfigs,
			Cards.Count));
	}

	[RelayCommand]
	private async Task RemoveCard(object card) {
		if (card is not AgeGroupCardViewModel ageCard) {
			return;
		}
		
		if (Cards.Count <= 1)
			return;
		
		if (!await popupService.ConfirmAsync("Löschen", "Wirklich löschen?")) return;

		Cards.Remove(ageCard);
		if(card == ActiveCard)
			if (Cards.Count > 0)
				ActiveCard = Cards[0];
	}

	[RelayCommand]
	private void RedirectToCard(object card) {
		if (card is AgeGroupCardViewModel ageCard) {
			ActiveCard?.IsActive = false;
			ActiveCard = ageCard;
			ActiveCard.IsActive = true;
		}
	}

	public async Task ExportCardsAsync(string path, CancellationToken? token = null) {
		await SetEntitiesFromStateAsync(token);
		await exportService.ExportAsync(path, await configService.GetDataAsync());
	}

	protected override async Task OnLoadAsync(CancellationToken token) {
		await configService.UpdateReferencesAsync(token);
		topicConfigs = await topicService.GetDataAsync(token);
		teacherConfigs = await teacherService.GetDataAsync(token);
		var ageGroups = await configService.GetDataAsync(token);
		List<AgeGroupCardViewModel> cards = [];
		for (int i = 0; i < ageGroups.Count; i++)
			cards.Add(new AgeGroupCardViewModel(
				ageGroups[i],
				RedirectToCardCommand,
				RemoveCardCommand,
				topicConfigs,
				teacherConfigs,
				i));

		Cards.Clear();
		foreach (var card in cards)
			Cards.Add(card);

		if (Cards.Count > 0)
			RedirectToCard(Cards[0]);
	}

	protected override async Task OnUnloadAsync(CancellationToken token) {
		await SetEntitiesFromStateAsync(token);
	}

	public async Task SetEntitiesFromStateAsync(CancellationToken? token = null) {
		await Task.Run(
			async () => {
				List<AgeGroupConfig> ageGroups = [];
				foreach (var ageGroupCard in Cards) {

					List<GroupConfig> groups = [];
					foreach (var groupCard in ageGroupCard.Cards) {

						List<BlockConfig> blocks = [];
						foreach (var blockCard in groupCard.Topics) {

							var topicOption = await topicService.TryGetByNameAsync(blockCard.Header);
							if (topicOption.Success) {
								var block = new BlockConfig() {
									Id = blockCard.Config.Id,
									Count = int.TryParse(blockCard.Count, out var count) ? count : blockCard.Config.Count,
									Topic = topicOption.Value!,
									FixedTeacher = topicOption.Value!.HasFixedTeacher &&
										!string.IsNullOrWhiteSpace(blockCard.FixedTeacherAbbreviation)
										? await teacherService.GetByAbbreviationAsync(blockCard.FixedTeacherAbbreviation)
										: null,
									From = null,
									To = null
								};

								if (topicOption.Value!.HasDate) {
									var parts = blockCard.DateText.Split(" - ") ?? [];
									if (parts.Length >= 1)
										if (DateTime.TryParseExact(parts[0], "dd.MM.yyyy", null, DateTimeStyles.None, out DateTime date))
											block.From = date;
									if (parts.Length >= 2)
										if (DateTime.TryParseExact(parts[1], "dd.MM.yyyy", null, DateTimeStyles.None, out DateTime date))
											block.To = date;
								}

								blocks.Add(block);
							}

							if (token?.IsCancellationRequested ?? false)
								break;
						}

						var teacherOption = await teacherService.TryGetByIdAsync(groupCard.Config.Teacher.Id, token);
						if (teacherOption.Success) {
							List<int> schoolWeeks = [];
							List<(string week, string group)> invalidWeeks = [];

							var entries = groupCard.SchoolWeeks
								.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

							foreach (var entry in entries) {
								if (int.TryParse(entry, out var week))
									schoolWeeks.Add(week);
								else
									invalidWeeks.Add((entry, groupCard.Header));
							}

							bool schoolWeeksValid = invalidWeeks.Count == 0;
							if (!schoolWeeksValid) {
								var messages = invalidWeeks.Select(error => $"Fehler bei Klasse {error.group} bei Woche \"{error.week}\"");
								var message = string.Join(Environment.NewLine, messages);
								_ = App.GetRequiredService<IPopupService>().WarnAsync("Fehlerhafte Eingabe", message);
							}
								
							var group = new GroupConfig() {
								Id = groupCard.Config.Id,
								Name = groupCard.Header,
								Teacher = teacherOption.Value!,
								SchoolWeeks = schoolWeeks,
								Blocks = blocks,
							};

							groups.Add(group);
						}


						if (token?.IsCancellationRequested ?? false)
							break;
					}

					var ageGroup = new AgeGroupConfig() {
						Id = ageGroupCard.Config.Id,
						Name = ageGroupCard.Header,
						Groups = groups
					};

					ageGroups.Add(ageGroup);

					if (token?.IsCancellationRequested ?? false)
						break;
				}

				await configService.SetDataAsync(ageGroups);
			});
	}
}