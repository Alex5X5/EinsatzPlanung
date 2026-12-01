namespace Einsatzplanung.GUI.ViewModels.Edit;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Linq;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzplanung.GUI.Interfaces;
using Einsatzplanung.Input.Interfaces;
using Einsatzplanung.Types.Models.Configuration;

public partial class BlockCardViewModel : CardViewModel, IRemovableCardViewModel {

	private IConfigService<TopicConfig> topicService;

	public bool HasDate { get; private set; }

	[ObservableProperty]
	private string count = "1";

	[ObservableProperty]
	private string dateText = "";

	public ObservableCollection<string> TopicNames { get; private set; }
	
	public BlockConfig Config { get; private set; }

	public BlockCardViewModel(BlockConfig block, IRelayCommand<object> removeCommand, int index) : base(removeCommand, block.Topic.Name, index) {
		topicService = App.GetRequiredService<IConfigService<TopicConfig>>();

		Config = block;
		Count = Config.Count.ToString();
		HasDate = Config.Topic.HasDate;
		if (HasDate) {
			var fromString = block.From.HasValue ? block.From.Value!.ToString("dd.MM.yyyy") : "";
			var toString = block.From.HasValue ? block.From.Value!.ToString("dd.MM.yyyy") : "";
			DateText = $"{fromString} - {toString}";
		} else {
			DateText = "";
		}

		Task.Run(async ()=>{
			var topics = await topicService.GetDataAsync();
			TopicNames = new(topics.Select(x => x.Name));
		});

	}
}