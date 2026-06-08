namespace AllesApp.Views;

public partial class Profil : ContentPage
{
	public Profil()
	{
		InitializeComponent();
		// try resolve with DI to provide services
		var svc = IPlatformApplication.Current?.Services.GetService<AllesApp.Services.Supabase.SupabaseUserProfileService>();
		var auth = IPlatformApplication.Current?.Services.GetService<AllesApp.Services.Supabase.SupabaseAuthService>();

		if (svc != null && auth != null)
		{
			BindingContext = new ViewModels.ProfilViewModel(svc, auth);
		}
		else if (svc != null)
		{
			BindingContext = new ViewModels.ProfilViewModel(svc);
		}
		else
		{
			BindingContext = new ViewModels.ProfilViewModel();
		}
	}

	public Profil(ViewModels.ProfilViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}
}
