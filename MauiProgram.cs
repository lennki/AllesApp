using Microsoft.Extensions.Logging;
using System.IO;
using System.Text.Json;
using AllesApp.Services;
using AllesApp.Services.ChatEncryption;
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

        builder.Services.AddSingleton<SupabaseFriendRequestService>();
        builder.Services.AddSingleton<SupabaseFriendService>();
        builder.Services.AddSingleton<SupabaseAuthService>();
        builder.Services.AddSingleton(new ChatEncryptionSettings());
        builder.Services.AddSingleton<IChatKeyService>(sp => new ChatKeyService(
            sp.GetRequiredService<ChatEncryptionSettings>(),
            sp.GetService<SupabaseAuthService>()));
        builder.Services.AddSingleton<IChatEncryptionService>(sp => new ChatEncryptionService(
            sp.GetRequiredService<IChatKeyService>()));
        builder.Services.AddSingleton<IChatKeyBootstrapper>(sp => new ChatKeyBootstrapper(
            sp.GetRequiredService<SupabaseAuthService>(),
            sp.GetRequiredService<SupabaseUserProfileService>(),
            sp.GetRequiredService<IChatKeyService>()));
        builder.Services.AddSingleton<ILoginService, LoginService>();

        // AI services (Google Gemini scaffold)
        // Read API key and model from configuration (appsettings.json or environment)
        var geminiModel = _localGeminiModel ?? Environment.GetEnvironmentVariable("GOOGLE_GEMINI_MODEL") ?? "gemini-2.5-flash";
        var geminiKey = _localGeminiKey ?? Environment.GetEnvironmentVariable("GOOGLE_API_KEY");
        var geminiSettings = new Services.AI.GoogleGeminiSettings
        {
            ApiKey = geminiKey,
            Model = geminiModel
        };
        builder.Services.AddSingleton(geminiSettings);

        // Ensure HttpClient is available and register GoogleGeminiService as the IAIService implementation
        builder.Services.AddSingleton<System.Net.Http.HttpClient>();
        builder.Services.AddSingleton<Services.AI.IAIService>(sp =>
            new Services.AI.GoogleGeminiService(
                sp.GetRequiredService<System.Net.Http.HttpClient>(),
                geminiSettings));

        // Tool runner for structured tool-calls from AI
        builder.Services.AddSingleton<Services.Tools.IToolRunner, Services.Tools.ToolRunner>();
        builder.Services.AddSingleton<Services.Tools.IToolHandler, Services.Tools.CalendarTools>();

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
            var chatKeys = sp.GetService<IChatKeyService>();

            return new ProfilViewModel(
                profilService,
                authService,
                friendRequestService,
                friendService,
                chatKeys);
        });

        // MainPageViewModel für MVVM-Button registrieren
        builder.Services.AddTransient<AllesApp.ViewModels.MainPageViewModel>(sp =>
        {
            var calendarService = sp.GetRequiredService<AllesApp.Services.Calendar.CalendarService>();
            var toDoService = sp.GetRequiredService<AllesApp.Services.ToDo.ToDoService>();
            var chatService = sp.GetRequiredService<AllesApp.Services.Chat.ChatService>();
            var authService = sp.GetRequiredService<AllesApp.Services.Supabase.SupabaseAuthService>();
            return new AllesApp.ViewModels.MainPageViewModel(calendarService, toDoService, chatService, authService);
        });

        // Kalender / CalendarService + ViewModel/View registrieren
        builder.Services.AddSingleton<AllesApp.Services.Calendar.CalendarService>(sp =>
        {
            var repository = sp.GetRequiredService<Services.Supabase.SupabaseRepository<AllesApp.Models.EventItem>>();
            return new AllesApp.Services.Calendar.CalendarService(repository);
        });
        builder.Services.AddSingleton<AllesApp.Services.ToDo.ToDoService>();
        builder.Services.AddTransient<AllesApp.ViewModels.KalenderViewModel>();
        builder.Services.AddTransient<AllesApp.Views.Kalender>();

        builder.Services.AddTransient<AllesApp.ViewModels.ChatViewModel>(sp =>
        {
            var svc = sp.GetRequiredService<AllesApp.Services.Chat.ChatService>();
            var auth = sp.GetRequiredService<Services.Supabase.SupabaseAuthService>();
            var friends = sp.GetRequiredService<Services.Supabase.SupabaseFriendService>();
            var keyService = sp.GetRequiredService<IChatKeyService>();
            return new AllesApp.ViewModels.ChatViewModel(svc, auth, friends, keyService);
        });
        builder.Services.AddTransient<AllesApp.ViewModels.AIChatViewModel>(); 
        builder.Services.AddTransient<AllesApp.Views.Chat>();

        var supabaseUrl = Environment.GetEnvironmentVariable("SUPABASE_URL");
        var supabaseKey = Environment.GetEnvironmentVariable("SUPABASE_KEY");

        if (!string.IsNullOrEmpty(supabaseUrl) && !string.IsNullOrEmpty(supabaseKey))
        {
            var supaSettings = new Services.Supabase.SupabaseSettings { Url = supabaseUrl, ApiKey = supabaseKey };
            var supaClient = new Services.Supabase.SupabaseClient(supaSettings.Url, supaSettings.ApiKey);

            builder.Services.AddSingleton(supaSettings);
            builder.Services.AddSingleton(supaClient);
            builder.Services.AddSingleton<Services.Supabase.SupabaseAuthService>();

            // Register repositories for common types
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.TaskItem>(supaClient, "todos"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.EventItem>(supaClient, "calendar_events"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.ChatMessage>(supaClient, "chat_messages"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.FileResource>(supaClient, "files"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.TaskList>(supaClient, "todo_lists"));

            // User profile service (user_profiles uses user_id as primary key)
            builder.Services.AddSingleton<Services.Supabase.SupabaseUserProfileService>(sp => new Services.Supabase.SupabaseUserProfileService(supaClient));

            builder.Services.AddSingleton<AllesApp.Services.Chat.ChatService>(sp =>
            {
                var repo =
                    sp.GetRequiredService<
                        Services.Supabase.SupabaseRepository<AllesApp.Models.ChatMessage>>();
                var encryption =
                    sp.GetRequiredService<IChatEncryptionService>();
                var profile =
                    sp.GetRequiredService<SupabaseUserProfileService>();
                return new AllesApp.Services.Chat.ChatService(
                    repo,
                    encryption,
                    profile
                );
            });
            // ToDoListe ViewModel (uses Task repository, list repository and auth)
            builder.Services.AddTransient<AllesApp.Views.ToDoListe>();
            builder.Services.AddTransient<AllesApp.ViewModels.ToDoListeViewModel>(sp =>
            {
                var repo = sp.GetService<Services.Supabase.SupabaseRepository<AllesApp.Models.TaskItem>>();
                var listRepo = sp.GetService<Services.Supabase.SupabaseRepository<AllesApp.Models.TaskList>>();
                var auth = sp.GetService<Services.Supabase.SupabaseAuthService>();
                var toDoService = sp.GetService<AllesApp.Services.ToDo.ToDoService>();

                if (repo != null && listRepo != null && auth != null && toDoService != null)
                    return new AllesApp.ViewModels.ToDoListeViewModel(repo, listRepo, auth, toDoService);

                // Fallback: parameterloser Konstruktor liefert leere/no-op VM
                return new AllesApp.ViewModels.ToDoListeViewModel();
            });
        }

#if DEBUG
        builder.Logging.AddDebug();
#endif

        var app = builder.Build();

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
                    try
                    {
                        auth.InitializeAsync().GetAwaiter().GetResult();
                        log?.LogInformation("Supabase auth initialized from secure storage.");
                    }
                    catch (Exception ex)
                    {
                        log?.LogWarning(ex, "Failed to initialize Supabase auth.");
                    }
                }
            }
        }
        catch { }

        return app;
    }
}