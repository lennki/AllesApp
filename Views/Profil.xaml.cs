namespace AllesApp.Views;

public partial class Profil : ContentPage
{
	public Profil()
	{
		InitializeComponent();
		// try resolve with DI to provide services
		var mauiContextServices = this.Handler?.MauiContext?.Services as System.IServiceProvider;
		if (mauiContextServices?.GetService(typeof(AllesApp.Services.Supabase.SupabaseUserProfileService)) is AllesApp.Services.Supabase.SupabaseUserProfileService svc)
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
