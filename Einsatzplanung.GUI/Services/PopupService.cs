namespace Einsatzplanung.GUI.Services;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Threading;

using Einsatzplanung.GUI.Interfaces;
using Einsatzplanung.GUI.ViewModels.PopUp;
using Einsatzplanung.GUI.Views.PopUp;
using Einsatzplanung.GUI.Windows.PopUp;

using System;
using System.Threading.Tasks;

public class PopupService : IPopupService {

	public PopupService() {
	}

	private static Window GetOwner() {
		Window? owner = (Application.Current?.ApplicationLifetime
			as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
		return owner ?? throw new NullReferenceException(); // could be better
	}

	private static NotifyPopupView CreateNotifyPopup(string title, string message, bool isError = false) {
		var vm = new NotifyPopupViewModel(title, message, isError);
		var window = new NotifyPopupView(vm);
		return window;
	}

	private static ConfirmPopupView CreateConfirmPopup(string title, string message) {
		var vm = new ConfirmPopupViewModel(title, message);
		var window = new ConfirmPopupView(vm);
		vm.CloseRequested += result => window.Close(result);
		return window;
	}

	public async Task<bool> ConfirmAsync(string title, string message) {
		return await Dispatcher.UIThread.InvokeAsync(async () => {
			Window owner = GetOwner();
			var window = CreateConfirmPopup(title, message);
			return await window.ShowDialog<bool>(owner);
		});
	}

	public async Task NotifyAsync(string title, string message) {
		await Dispatcher.UIThread.InvokeAsync(async () => {
			Window owner = GetOwner();
			var window = CreateNotifyPopup(title, message);
			await window.ShowDialog(owner);
		});
	}

	public async Task WarnAsync(string title, string message = "Ein fehler ist aufgetreten!") {
		await Dispatcher.UIThread.InvokeAsync(async () => {
			Window owner = GetOwner();
			var window = CreateNotifyPopup(title, message, true);
			await window.ShowDialog(owner);
		});
	}
}