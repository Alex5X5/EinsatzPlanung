namespace Einsatzplanung.GUI.ViewModels.Edit;

using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzplanung.GUI.Interfaces;
using Einsatzplanung.Types.Models.Configuration;

public partial class BlockCardViewModel : CardViewModel, IRemovableCardViewModel {

	private List<TopicConfig> topicConfigs;
	private string currentTopicName;

	[ObservableProperty]
	private bool hasDate;

	[ObservableProperty]
	private bool hasFixedTeacher;

	[ObservableProperty]
	private string fixedTeacherAbbreviation = "";

	[ObservableProperty]
	private string count = "1";

	[ObservableProperty]
	private string dateText = "";

	public ObservableCollection<string> TopicNames { get; private set; } = [];

	public ObservableCollection<string> TeacherAbbreviations { get; private set; } = [];
	
	public BlockConfig Config { get; private set; }

	public BlockCardViewModel(
		BlockConfig block,
		IRelayCommand<object> removeCommand,
		List<TopicConfig> topicConfigs,
		List<TeacherConfig> teacherConfigs,
		int index) : base(removeCommand, block.Topic.Name, index) {
		this.topicConfigs = topicConfigs;
		currentTopicName = block.Topic.Name;

		Config = block;
		Count = Config.Count.ToString();
		HasDate = Config.Topic.HasDate;
		HasFixedTeacher = Config.Topic.HasFixedTeacher;
		FixedTeacherAbbreviation = Config.FixedTeacher?.Abbreviation ?? "";
		foreach (var topic in topicConfigs)
			TopicNames.Add(topic.Name);
		foreach (var teacher in teacherConfigs)
			TeacherAbbreviations.Add(teacher.Abbreviation);
		if (HasDate) {
			var fromString = block.From.HasValue ? block.From.Value!.ToString("dd.MM.yyyy") : "";
			var toString = block.To.HasValue ? block.To.Value!.ToString("dd.MM.yyyy") : "";
			DateText = $"{fromString} - {toString}";
		} else {
			DateText = "";
		}

		PropertyChanged += (_, args) => {
			if (args.PropertyName == nameof(Header)) {
				if (Header != currentTopicName) {
					currentTopicName = Header;
					FixedTeacherAbbreviation = "";
				}
				UpdateTopicSettings();
			}
		};

		UpdateTopicSettings();
	}

	private void UpdateTopicSettings() {
		var topic = topicConfigs.FirstOrDefault(x => x.Name == Header);
		HasDate = topic?.HasDate ?? false;
		HasFixedTeacher = topic?.HasFixedTeacher ?? false;
	}
}