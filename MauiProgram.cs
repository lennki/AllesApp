using Microsoft.Extensions.Logging;
using AllesApp.Services;
using AllesApp.ViewModels;
using AllesApp.Views;
using AllesApp.Services.Supabase;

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
		builder.Services.AddSingleton<SupabaseUserProfileService>();
		builder.Services.AddSingleton<SupabaseFriendRequestService>();
		builder.Services.AddSingleton<SupabaseFriendService>();
		builder.Services.AddSingleton<SupabaseAuthService>();

        // Views und ViewModels registrieren
        builder.Services.AddTransient<LoginViewModel>();
		builder.Services.AddTransient<Login>();
		builder.Services.AddTransient<KarteViewModel>();
		builder.Services.AddTransient<Karte>();
		builder.Services.AddSingleton<AppShellViewModel>();
		builder.Services.AddTransient<Profil>();
		builder.Services.AddTransient<ProfilViewModel>();

        // Register ProfilViewModel so DI can inject SupabaseUserProfileService when available
  //      builder.Services.AddTransient<ProfilViewModel>(sp =>
		//{
		//	var profilService = sp.GetRequiredService<SupabaseUserProfileService>();
		//	var authService = sp.GetRequiredService<SupabaseAuthService>();
		//	var friendRequestService = sp.GetRequiredService<SupabaseFriendRequestService>();
		//	var friendService = sp.GetRequiredService<SupabaseFriendService>();
		//	return new ProfilViewModel(profilService, authService, friendRequestService, friendService);
  //      });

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

			// User profile service (user_profiles uses user_id as primary key)
			builder.Services.AddSingleton<Services.Supabase.SupabaseUserProfileService>(sp => new Services.Supabase.SupabaseUserProfileService(supaClient));
		}

#if DEBUG
		builder.Logging.AddDebug();
#endif

		var app = builder.Build();

		// Log Supabase configuration and initialize auth tokens if available
		try
		{
			var logger = app.Services.GetService(typeof(Microsoft.Extensions.Logging.ILoggerFactory)) as Microsoft.Extensions.Logging.ILoggerFactory;
			var log = logger?.CreateLogger("MauiProgram");
			var supaSettings = app.Services.GetService(typeof(Services.Supabase.SupabaseSettings)) as Services.Supabase.SupabaseSettings;
			if (supaSettings == null)
			{
				log?.LogInformation("Supabase not configured (SUPABASE_URL / SUPABASE_KEY missing).");
			}
			else
			{
				log?.LogInformation($"Supabase configured: {supaSettings.Url}");
				var auth = app.Services.GetService(typeof(Services.Supabase.SupabaseAuthService)) as Services.Supabase.SupabaseAuthService;
				if (auth != null)
				{
					// restore stored token if any
					try { auth.InitializeAsync().GetAwaiter().GetResult(); log?.LogInformation("Supabase auth initialized from secure storage."); }
					catch (Exception ex) { log?.LogWarning(ex, "Failed to initialize Supabase auth."); }
				}
			}
		}
		catch { }

		return app;
	}
}
