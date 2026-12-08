namespace Einsatzplanung.GUI.ViewModels.PopUp;

using CommunityToolkit.Mvvm.ComponentModel;

public partial class NotifyPopupViewModel : ViewModelBase {

	[ObservableProperty]
	private string header;
	[ObservableProperty]
	public string message;
	[ObservableProperty]
	public bool isError;
	
	public NotifyPopupViewModel(string header, string message, bool isError = false) {
		Header = header;
		Message = message;
		IsError = isError;
	}
}
