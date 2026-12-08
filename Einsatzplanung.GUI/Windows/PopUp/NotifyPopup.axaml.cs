using Avalonia.Data;

namespace Einsatzplanung.GUI.Windows.PopUp;

using Avalonia.Controls;

using CommunityToolkit.Mvvm.Input;

using Einsatzplanung.GUI.CodeGenerators.Attributes;
using Einsatzplanung.GUI.ViewModels.PopUp;

public partial class NotifyPopupView : Window {

	[BasicStyledProperty]
	private IRelayCommand closeWindowCommand;
	
	public NotifyPopupView(NotifyPopupViewModel model) {
		DataContext = model;
		InitializeComponent();
		CloseWindowCommand = new RelayCommand(Close);
	}
}