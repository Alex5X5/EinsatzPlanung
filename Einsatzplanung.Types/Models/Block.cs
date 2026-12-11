namespace Einsatzplanung.Types.Models;

using System;

public class Block : Entity {
	
	public int Count { get; init; }
	public required Topic Topic { get; init; }
	public Teacher? FixedTeacher { get; set; }

	public DateTime? From { set; get; } = null;
	public DateTime? To { set; get; } = null;

	public override string ToString() {
		return $"BlockConfig[Name={Topic.Name}, Count={Convert.ToString(Count)}, Color={Topic.Color}]";
	}
}