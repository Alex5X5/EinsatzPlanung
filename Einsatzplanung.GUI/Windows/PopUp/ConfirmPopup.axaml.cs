namespace Einsatzplanung.GUI.Views.PopUp;

using Avalonia.Controls;

using Einsatzplanung.GUI.ViewModels.PopUp;

public partial class ConfirmPopupView : Window {
	public ConfirmPopupView(ConfirmPopupViewModel model) {
		DataContext = model;
		InitializeComponent();
	}
}