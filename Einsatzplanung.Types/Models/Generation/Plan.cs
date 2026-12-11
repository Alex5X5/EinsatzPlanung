namespace Einsatzplanung.Types.Models.Generation;

using System;
using System.Collections.Generic;

public sealed class Plan {

	public Dictionary<Group, Dictionary<DateTime, Assignment>> Assignments = [];

	public Dictionary<Group, Dictionary<DateTime, DayKind[]>> DayKinds = [];

	public Dictionary<Group, string> AgeGroupNames = [];

	public List<(string color, string name)> LegendItems = [];
}
