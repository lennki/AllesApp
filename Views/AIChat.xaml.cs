namespace AllesApp.Views;

public partial class AIChat : ContentPage
{
	public AIChat()
	{
		InitializeComponent();

		// Try to resolve ViewModel from MAUI DI container; fall back to parameterless ctor for design-time
		var services = Application.Current?.Handler?.MauiContext?.Services;
		var vm = services?.GetService(typeof(ViewModels.AIChatViewModel)) as ViewModels.AIChatViewModel ?? new ViewModels.AIChatViewModel();
		BindingContext = vm;

		// scroll to newest message when added
		vm.Messages.CollectionChanged += (s, e) =>
		{
			if (e.Action == System.Collections.Specialized.NotifyCollectionChangedAction.Add && vm.Messages.Count > 0)
			{
				var last = vm.Messages[vm.Messages.Count - 1];
				try
				{
					MessagesList.ScrollTo(last, position: ScrollToPosition.End);
				}
				catch { }
			}
		};
	}

	private bool _suppressTextChanged;

	private void MessageEntry_TextChanged(object sender, TextChangedEventArgs e)
	{
		if (_suppressTextChanged) return;

		// If the user pressed Enter, the Editor will contain a trailing newline. Send the message.
		var newText = e.NewTextValue ?? string.Empty;
		if (newText.EndsWith("\n") || newText.EndsWith("\r\n"))
		{
			var trimmed = newText.TrimEnd('\r', '\n');

			if (BindingContext is ViewModels.AIChatViewModel vm)
			{
				vm.MessageText = trimmed;
				if (vm.SendCommand?.CanExecute(null) ?? false)
				{
					_suppressTextChanged = true;
					// clear editor text immediately to avoid showing newline
					MessageEntry.Text = string.Empty;
					vm.SendCommand.Execute(null);
					_suppressTextChanged = false;
				}
			}
		}
	}
}
