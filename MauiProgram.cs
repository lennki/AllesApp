using Microsoft.Extensions.Logging;
using AllesApp.Services;
using AllesApp.ViewModels;
using AllesApp.Views;

namespace AllesApp;

public static class MauiProgram
{
	public static MauiApp CreateMauiApp()
	{
		var builder = MauiApp.CreateBuilder();
		builder
			.UseMauiApp<App>()
			.ConfigureFonts(fonts =>
			{
				fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
				fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
			});

		// Dienste registrieren
		builder.Services.AddSingleton<ILoginService, LoginService>();

		// Views und ViewModels registrieren
		builder.Services.AddTransient<LoginViewModel>();
		builder.Services.AddTransient<Login>();
		builder.Services.AddSingleton<AppShellViewModel>();

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
