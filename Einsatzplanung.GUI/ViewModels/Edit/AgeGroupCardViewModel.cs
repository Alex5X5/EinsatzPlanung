namespace Einsatzplanung.GUI.ViewModels.Edit;

using System;
using System.Linq;
using System.Collections.Generic;
using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Einsatzplanung.Types.Models.Configuration;

public partial class AgeGroupCardViewModel : CardViewModel {

	public ObservableCollection<GroupCardViewModel> Cards { get; }

	public AgeGroupConfig Config { init; get; }

	public IRelayCommand<object> RedirectCommand { set; get; }

	private List<TopicConfig> topicConfigs;
	private List<TeacherConfig> teacherConfigs;

	[ObservableProperty]
	private bool isActive = false;

	public AgeGroupCardViewModel(
		AgeGroupConfig ageGroup,
		IRelayCommand<object> redirectCommand,
		IRelayCommand<object> removeCommand,
		List<TopicConfig> topicConfigs,
		List<TeacherConfig> teacherConfigs,
		int index) : base(removeCommand, ageGroup.Name, index) {
		Config = ageGroup;
		RedirectCommand = redirectCommand;
		this.topicConfigs = topicConfigs;
		this.teacherConfigs = teacherConfigs;
		int i = 0;
		var models = ageGroup.Groups.Select(x => new GroupCardViewModel(
			x,
			RemoveGroupCommand,
			topicConfigs,
			teacherConfigs,
			i++));
		Cards = new(models);
	}

	[RelayCommand]
	private void AddGroup() {
		var teacher = teacherConfigs.FirstOrDefault(TeacherConfig.Default);
		var group = new GroupConfig() {
			Id = Guid.NewGuid(),
			Name = "",
			Blocks = [],
			SchoolWeeks = [],
			Teacher = teacher,
		};
		Cards.Add(new GroupCardViewModel(group, RemoveGroupCommand, topicConfigs, teacherConfigs, Cards.Count));
	}

	[RelayCommand]
	private void RemoveGroup(object group) {
		if (group is GroupCardViewModel model)
			Cards.Remove(model);
	}
}