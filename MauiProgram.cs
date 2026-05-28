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
			.UseMauiMaps()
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
		builder.Services.AddTransient<KarteViewModel>();
		builder.Services.AddTransient<Karte>();
		builder.Services.AddSingleton<AppShellViewModel>();

		// Supabase settings from environment variables (or set them in platform-specific code)
		var supabaseUrl = Environment.GetEnvironmentVariable("SUPABASE_URL");
		var supabaseKey = Environment.GetEnvironmentVariable("SUPABASE_KEY");

		if (!string.IsNullOrEmpty(supabaseUrl) && !string.IsNullOrEmpty(supabaseKey))
		{
			var supaSettings = new Services.Supabase.SupabaseSettings { Url = supabaseUrl, ApiKey = supabaseKey };
			var supaClient = new Services.Supabase.SupabaseClient(supaSettings.Url, supaSettings.ApiKey);
			builder.Services.AddSingleton(supaSettings);
			builder.Services.AddSingleton(supaClient);

			// Auth service
			builder.Services.AddSingleton<Services.Supabase.SupabaseAuthService>();

			// Register repositories for common types
			builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.TaskItem>(supaClient, "tasks"));
			builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.EventItem>(supaClient, "events"));
			builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.ChatMessage>(supaClient, "chat_messages"));
			builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.FileResource>(supaClient, "files"));
		}

#if DEBUG
		builder.Logging.AddDebug();
#endif

		return builder.Build();
	}
}
