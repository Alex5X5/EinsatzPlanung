namespace Einsatzplanung.GUI;

using System;

using Microsoft.Extensions.DependencyInjection;

using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

using Einsatzplanung.Excel.Services;
using Einsatzplanung.Excel.Interfaces;

using Einsatzplanung.Generation.Interfaces;
using Einsatzplanung.Generation.Services;

using Einsatzplanung.GUI.Views;
using Einsatzplanung.GUI.ViewModels;
using Einsatzplanung.GUI.Interfaces;
using Einsatzplanung.GUI.Services;

using Einsatzplanung.GUI.ViewModels.Edit;
using Einsatzplanung.GUI.Services;
using Einsatzplanung.GUI.Interfaces;

using Einsatzplanung.Input.Interfaces;
using Einsatzplanung.Input.Services;
using Einsatzplanung.Input.Services.Configuration;

using Einsatzplanung.Types.Models;
using Einsatzplanung.Types.Models.Configuration;

using Einsatzplanung.Util.Services;
using Einsatzplanung.Util.Interfaces;
using Avalonia.Styling;

public partial class App : Application {

	public static new App Current => (Application.Current as App)!;

    public IServiceProvider Services { private set; get; }

	public override void Initialize() {
		this.AttachDeveloperTools();
		AvaloniaXamlLoader.Load(this);
	}

	public override void OnFrameworkInitializationCompleted() {
		IServiceCollection serviceCollection = new ServiceCollection();
		AddAppServices(serviceCollection);
		Services = serviceCollection.BuildServiceProvider();


		PathService.ExtractFiles("Einsatzplanung");

		var settings = Services.GetRequiredService<ISettingsService>();
		settings.ThemeChanged += ApplyTheme;
		settings.LoadSettings();

		if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop) {
			desktop.MainWindow = new MainWindow() {
				DataContext = Services.GetRequiredService<MainViewModel>(),
				Title = "Einsatz Planung",
			};
		} else if (ApplicationLifetime is ISingleViewApplicationLifetime singleViewPlatform) {
			singleViewPlatform.MainView = new MainView() {
				DataContext = Services.GetRequiredService<MainViewModel>()
			};
		}


		base.OnFrameworkInitializationCompleted();
	}

	public static void AddAppServices(IServiceCollection collection) {
		// Transient services are created each time they are requested.
		// Singleton services are created once and then reused.
		// Request services by calling App.Current.Services.GetService<AServiceType>()
		// or just as an argument in a custructor

		collection.AddSingleton<ILastSelectionService, LastSelectionService>();
		collection.AddSingleton<ISettingsService, SettingsService>();

		collection.AddSingleton<GeneralConfigService>();

		collection.AddTransient<IExcelImportService, ExcelImportService>();
		collection.AddTransient<IExcelExportService, ExcelExportService>();


		collection.AddSingleton<IConfigService<TopicConfig>, TopicConfigService>();
		collection.AddTransient<IEntityService<Topic>, TopicService>();
		collection.AddTransient<IEntityService<Topic, TopicConfig>, TopicService>();
		collection.AddTransient<IConfigExportService<TopicConfig>, TopicExportService>();

		collection.AddSingleton<IConfigService<TeacherConfig>, TeacherConfigService>();
		collection.AddSingleton<TeacherService>();
		collection.AddSingleton<IEntityService<Teacher>>(sp => sp.GetRequiredService<TeacherService>());
		collection.AddSingleton<IEntityService<Teacher, TeacherConfig>>(sp => sp.GetRequiredService<TeacherService>());
		collection.AddTransient<IConfigExportService<TeacherConfig>, TeacherExportService>();

		collection.AddSingleton<IConfigService<HolidayConfig>, HolidayConfigService>();
		collection.AddTransient<HolidayService>();
		collection.AddTransient<IEntityService<Holiday>>(sp => sp.GetRequiredService<HolidayService>());
		collection.AddTransient<IEntityService<Holiday, HolidayConfig>>(sp => sp.GetRequiredService<HolidayService>());
		collection.AddTransient<IConfigExportService<HolidayConfig>, HolidayExportService>();

		collection.AddSingleton<IConfigService<AgeGroupConfig>, AgeGroupConfigService>();
		collection.AddTransient<AgeGroupService>();
		collection.AddTransient<IEntityService<AgeGroup>>(sp => sp.GetRequiredService<AgeGroupService>());
		collection.AddTransient<IEntityService<AgeGroup, AgeGroupConfig>>(sp => sp.GetRequiredService<AgeGroupService>());
		collection.AddTransient<IConfigExportService<AgeGroupConfig>, GroupExportService>();

		//collection.AddSingleton<IConfigService<GroupConfig>, GroupConfigService>();

		collection.AddTransient<IEntityService<Group>, GroupService>();

		collection.AddTransient<IGeneratorService, GeneratorService>();
		collection.AddTransient<SolverGeneratorService>();
		collection.AddTransient<IPlanExportService, PlanExportService>();
		
		collection.AddSingleton<IPopupService, PopupService>();

		collection.AddSingleton<TopicViewModel>();
		collection.AddSingleton<HolidayViewModel>();
		collection.AddSingleton<AgeGroupPageViewModel>();
		collection.AddSingleton<TeacherPageViewModel>();

		collection.AddTransient<ImportCardViewModel>();

		collection.AddSingleton<MainViewModel>();
		collection.AddTransient<ImportViewModel>();
		collection.AddSingleton<EditViewModel>();
		collection.AddTransient<SaveViewModel>();
		collection.AddTransient<SettingsViewModel>();
	}


	public static T GetRequiredService<T>() where T : notnull =>
		Current.Services.GetRequiredService<T>();

	public static T? GetService<T>() =>
		Current.Services.GetService<T>();

	private void ApplyTheme(string theme) {
		Dispatcher.Invoke(() => {
			if (theme.Equals("dark", StringComparison.OrdinalIgnoreCase)) {
				RequestedThemeVariant = ThemeVariant.Dark;
			} else if (theme.Equals("light", StringComparison.OrdinalIgnoreCase)) {
				RequestedThemeVariant = ThemeVariant.Light;
			} else {
				throw new InvalidOperationException($"{theme} is not a valid theme.");
			}
		});
	}
}