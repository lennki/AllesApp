namespace AllesApp;

public partial class AppShell : Shell
{
	private readonly ViewModels.AppShellViewModel _viewModel;

	public AppShell(ViewModels.AppShellViewModel viewModel)
	{
		_viewModel = viewModel;
		InitializeComponent();
		BindingContext = _viewModel;
	}

	// Parameterless constructor used when DI container isn't available at construction time.
	public AppShell()
	{
		InitializeComponent();

		try
		{
			// Register routes used by Shell navigation
			Routing.RegisterRoute("Einstellungen", typeof(Views.Einstellungen));
			Routing.RegisterRoute("Kalender", typeof(Views.Kalender));
			Routing.RegisterRoute("Karte", typeof(Views.Karte));
			Routing.RegisterRoute("Chat", typeof(Views.Chat));
			Routing.RegisterRoute("AIChat", typeof(Views.AIChat));
			Routing.RegisterRoute("ToDoListe", typeof(Views.ToDoListe));
			Routing.RegisterRoute("Profil", typeof(Views.Profil));
			Routing.RegisterRoute("Login", typeof(Views.Login));

			var vm = Application.Current?.Handler?.MauiContext?.Services?.GetService(typeof(ViewModels.AppShellViewModel)) as ViewModels.AppShellViewModel;
			if (vm != null)
			{
				BindingContext = vm;
			}
			else
			{
				BindingContext = new ViewModels.AppShellViewModel();
			}
		}
		catch
		{
			BindingContext = new ViewModels.AppShellViewModel();
		}
	}
}
