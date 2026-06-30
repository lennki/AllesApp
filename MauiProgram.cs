using Microsoft.Extensions.Logging;
using System.IO;
using System.Text.Json;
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
        // Try loading optional local configuration from appsettings.json (not committed)
        // Note: AddJsonFile extension may not be available on all platforms; read manually instead.
        string _localGeminiKey = null;
        string _localGeminiModel = null;
        try
        {
            if (File.Exists("appsettings.json"))
            {
                var json = File.ReadAllText("appsettings.json");
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("GoogleGemini", out var g))
                {
                    if (g.TryGetProperty("ApiKey", out var k)) _localGeminiKey = k.GetString();
                    if (g.TryGetProperty("Model", out var m)) _localGeminiModel = m.GetString();
                }
            }
        }
        catch { }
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

        // AI services (Google Gemini scaffold)
        // Read API key and model from configuration (appsettings.json or environment)
        var geminiModel = _localGeminiModel ?? Environment.GetEnvironmentVariable("GOOGLE_GEMINI_MODEL") ?? "gemini-lite";
        var geminiKey = _localGeminiKey ?? Environment.GetEnvironmentVariable("GOOGLE_API_KEY");
        var geminiSettings = new Services.AI.GoogleGeminiSettings
        {
            ApiKey = geminiKey,
            Model = geminiModel
        };
        builder.Services.AddSingleton(geminiSettings);
        // Ensure HttpClient is available and register GoogleGeminiService as the IAIService implementation
        builder.Services.AddSingleton<System.Net.Http.HttpClient>();
        builder.Services.AddSingleton<Services.AI.IAIService>(sp => new Services.AI.GoogleGeminiService(sp.GetRequiredService<System.Net.Http.HttpClient>(), geminiSettings));

        // Tool runner for structured tool-calls from AI
        builder.Services.AddSingleton<Services.Tools.IToolRunner, Services.Tools.CalenderTools>();
        // Also register the concrete CalenderTools so ctor DI resolves ILogger and CalendarService
        builder.Services.AddSingleton<Services.Tools.CalenderTools>();

        // Views und ViewModels registrieren
        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<Login>();
        builder.Services.AddTransient<KarteViewModel>();
        builder.Services.AddTransient<Karte>();
        builder.Services.AddSingleton<AppShellViewModel>();
        builder.Services.AddTransient<Profil>();
        builder.Services.AddTransient<ProfilViewModel>(sp =>
        {
            var profilService = sp.GetRequiredService<SupabaseUserProfileService>();
            var authService = sp.GetRequiredService<SupabaseAuthService>();
            var friendRequestService = sp.GetRequiredService<SupabaseFriendRequestService>();
            var friendService = sp.GetRequiredService<SupabaseFriendService>();
            return new ProfilViewModel(profilService, authService, friendRequestService, friendService);
        });

        // CalendarService: optional das Supabase-Repository injizieren (wenn konfiguriert)
        builder.Services.AddSingleton(sp => new AllesApp.Services.Calendar.CalendarService(
            sp.GetService<Services.Supabase.SupabaseRepository<AllesApp.Models.EventItem>>()
        ));

        builder.Services.AddTransient<AllesApp.ViewModels.KalenderViewModel>();
        builder.Services.AddTransient<AllesApp.Views.Kalender>();

        // Chat service and viewmodel (from remote)
        builder.Services.AddSingleton(sp => new AllesApp.Services.Chat.ChatService(
            sp.GetService<Services.Supabase.SupabaseRepository<AllesApp.Models.ChatMessage>>()
        ));
        builder.Services.AddTransient<AllesApp.ViewModels.ChatViewModel>(sp =>
        {
            var svc = sp.GetService<AllesApp.Services.Chat.ChatService>();
            var auth = sp.GetService<Services.Supabase.SupabaseAuthService>();
            return new AllesApp.ViewModels.ChatViewModel(svc, auth);
        });
        builder.Services.AddTransient<AllesApp.Views.Chat>();

        // AI Chat ViewModel (from stashed changes)
        builder.Services.AddTransient<AllesApp.ViewModels.AIChatViewModel>();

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
            // Wichtig: Tabelle heißt jetzt `calendar_events`
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.EventItem>(supaClient, "calendar_events"));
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