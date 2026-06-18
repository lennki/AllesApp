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

<<<<<<< HEAD
        // MainPageViewModel für MVVM-Button registrieren
        builder.Services.AddTransient<AllesApp.ViewModels.MainPageViewModel>();

        // Register ProfilViewModel so DI can inject SupabaseUserProfileService when available
        builder.Services.AddTransient<AllesApp.ViewModels.ProfilViewModel>(sp =>
        {
            var svc = sp.GetService<Services.Supabase.SupabaseUserProfileService>();
            var auth = sp.GetService<Services.Supabase.SupabaseAuthService>();
            return new AllesApp.ViewModels.ProfilViewModel(svc, auth);
        });

        // Supabase settings from environment variables (or set them in platform-specific code)
        var supabaseUrl = Environment.GetEnvironmentVariable("SUPABASE_URL");
		var supabaseKey = Environment.GetEnvironmentVariable("SUPABASE_KEY");
=======
        // CalendarService: optional das Supabase-Repository injizieren (wenn konfiguriert)
        builder.Services.AddSingleton(sp => new AllesApp.Services.Calendar.CalendarService(
            sp.GetService<Services.Supabase.SupabaseRepository<AllesApp.Models.EventItem>>()
        ));

        builder.Services.AddTransient<AllesApp.ViewModels.KalenderViewModel>();
        builder.Services.AddTransient<AllesApp.Views.Kalender>();
>>>>>>> origin/main

        // Register ProfilViewModel so DI can inject SupabaseUserProfileService when available
        builder.Services.AddTransient<AllesApp.ViewModels.ProfilViewModel>(sp =>
        {
            var svc = sp.GetService<Services.Supabase.SupabaseUserProfileService>();
            var auth = sp.GetService<Services.Supabase.SupabaseAuthService>();
            return new AllesApp.ViewModels.ProfilViewModel(svc, auth);
        });

        // Supabase settings from environment variables (or set them in platform-specific code)
        var supabaseUrl = Environment.GetEnvironmentVariable("SUPABASE_URL");
        var supabaseKey = Environment.GetEnvironmentVariable("SUPABASE_KEY");

<<<<<<< HEAD
            // Register repositories for common types
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.TaskItem>(supaClient, "todos"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.EventItem>(supaClient, "events"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.ChatMessage>(supaClient, "chat_messages"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.FileResource>(supaClient, "files"));

            // TaskList-Repository: auf deine Tabelle "todo_lists" zeigen
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.TaskList>(supaClient, "todo_lists"));

            // ToDoListe ViewModel (uses Task repository, list repository and auth)
            builder.Services.AddTransient<AllesApp.ViewModels.ToDoListeViewModel>(sp =>
            {
                var repo = sp.GetService<Services.Supabase.SupabaseRepository<AllesApp.Models.TaskItem>>();
                var listRepo = sp.GetService<Services.Supabase.SupabaseRepository<AllesApp.Models.TaskList>>();
                var auth = sp.GetService<Services.Supabase.SupabaseAuthService>();
                return new AllesApp.ViewModels.ToDoListeViewModel(repo, listRepo, auth);
            });
=======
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
            // Wichtig: Tabelle heißt jetzt `calendar_events`
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.EventItem>(supaClient, "calendar_events"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.ChatMessage>(supaClient, "chat_messages"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.FileResource>(supaClient, "files"));

            // User profile service (user_profiles uses user_id as primary key)
            builder.Services.AddSingleton<Services.Supabase.SupabaseUserProfileService>(sp => new Services.Supabase.SupabaseUserProfileService(supaClient));
>>>>>>> origin/main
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