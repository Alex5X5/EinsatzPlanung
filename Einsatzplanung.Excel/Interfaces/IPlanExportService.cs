namespace Einsatzplanung.Excel.Interfaces;

using Einsatzplanung.Types.Models;
using Einsatzplanung.Types.Models.Generation;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

public interface IPlanExportService {
	
	Task ExportPlanAsync(string filePath, Plan plan);

	void ExportWeeklyPlan(string filePath, Dictionary<(string Group, DateTime WeekStart), Assignment> weeklyAssignments);
}
