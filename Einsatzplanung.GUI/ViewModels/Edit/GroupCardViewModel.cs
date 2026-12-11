namespace Einsatzplanung.GUI.ViewModels.Edit;

using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzplanung.Types.Models.Configuration;

public partial class GroupCardViewModel : CardViewModel {

	private List<TopicConfig> topicConfigs;
	private List<TeacherConfig> teacherConfigs;

	[ObservableProperty]
	private string teacherAbbreviation = "";

	[ObservableProperty]
	private string schoolWeeks = "";
	
	public ObservableCollection<string> Abbreviations { get; }

	public ObservableCollection<BlockCardViewModel> Topics { get; }
	
	public GroupConfig Config { set; get; }

	public GroupCardViewModel(
		GroupConfig group,
		IRelayCommand<object> removeCommand,
		List<TopicConfig> topicConfigs,
		List<TeacherConfig> teacherConfigs,
		int index) : base(removeCommand, group.Name, index) {
		Config = group;
		this.topicConfigs = topicConfigs;
		this.teacherConfigs = teacherConfigs;
		TeacherAbbreviation = Config.Teacher.Abbreviation;
		SchoolWeeks = string.Join(", ", Config.SchoolWeeks);
		Abbreviations = new(teacherConfigs.Select(x => x.Abbreviation));

		int i = 0;
		var models = group.Blocks.Select(x => new BlockCardViewModel(
			x,
			RemoveTopicCommand,
			topicConfigs,
			teacherConfigs,
			i++));
		Topics = new(models);
	}

	[RelayCommand]
	private void AddTopic() {
		var topic = topicConfigs.FirstOrDefault(TopicConfig.Default);
		var block = new BlockConfig() {
			Id = Guid.NewGuid(),
			Count = 1,
			Topic = topic
		};
		Topics.Add(new BlockCardViewModel(
			block,
			RemoveTopicCommand,
			topicConfigs,
			teacherConfigs,
			Topics.Count));
	}

	[RelayCommand]
	private void RemoveTopic(object topic) {
		if (topic is BlockCardViewModel topicToRemove)
			Topics.Remove(topicToRemove);
	}
}