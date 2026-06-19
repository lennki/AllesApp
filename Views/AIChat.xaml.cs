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
}
