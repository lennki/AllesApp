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

        builder.Services.AddSingleton<ILoginService, LoginService>();

        builder.Services.AddTransient<LoginViewModel>();
        builder.Services.AddTransient<Login>();
        builder.Services.AddTransient<KarteViewModel>();
        builder.Services.AddTransient<Karte>();
        builder.Services.AddSingleton<AppShellViewModel>();

        builder.Services.AddSingleton(sp => new AllesApp.Services.Calendar.CalendarService(
            sp.GetService<Services.Supabase.SupabaseRepository<AllesApp.Models.EventItem>>()
        ));

        builder.Services.AddTransient<AllesApp.ViewModels.KalenderViewModel>();
        builder.Services.AddTransient<AllesApp.Views.Kalender>();

        builder.Services.AddSingleton(sp => new AllesApp.Services.Chat.ChatService(
            sp.GetService<Services.Supabase.SupabaseRepository<AllesApp.Models.ChatMessage>>()
        ));
        builder.Services.AddSingleton<Services.Supabase.SupabaseFriendService>();
        builder.Services.AddSingleton<Services.Supabase.SupabaseRealtimeChatService>();

        builder.Services.AddTransient<AllesApp.ViewModels.ChatViewModel>(sp =>
        {
            var svc = sp.GetRequiredService<AllesApp.Services.Chat.ChatService>();
            var auth = sp.GetService<Services.Supabase.SupabaseAuthService>();
            var friends = sp.GetService<Services.Supabase.SupabaseFriendService>();
            var realtime = sp.GetService<Services.Supabase.SupabaseRealtimeChatService>();
            return new AllesApp.ViewModels.ChatViewModel(svc, auth, friends, realtime);
        });
        builder.Services.AddTransient<AllesApp.Views.Chat>();

        builder.Services.AddTransient<AllesApp.ViewModels.ProfilViewModel>(sp =>
        {
            var svc = sp.GetService<Services.Supabase.SupabaseUserProfileService>();
            var auth = sp.GetService<Services.Supabase.SupabaseAuthService>();
            return new AllesApp.ViewModels.ProfilViewModel(svc, auth);
        });

        var supabaseUrl = Environment.GetEnvironmentVariable("SUPABASE_URL");
        var supabaseKey = Environment.GetEnvironmentVariable("SUPABASE_KEY");

        if (!string.IsNullOrEmpty(supabaseUrl) && !string.IsNullOrEmpty(supabaseKey))
        {
            var supaSettings = new Services.Supabase.SupabaseSettings { Url = supabaseUrl, ApiKey = supabaseKey };
            var supaClient = new Services.Supabase.SupabaseClient(supaSettings.Url, supaSettings.ApiKey);

            builder.Services.AddSingleton(supaSettings);
            builder.Services.AddSingleton(supaClient);

            builder.Services.AddSingleton<global::Supabase.Client>(sp =>
            {
                var settings = sp.GetRequiredService<Services.Supabase.SupabaseSettings>();

                // Supabase Optionen konfigurieren (z.B. AutoRefreshToken etc.)
                var options = new global::Supabase.SupabaseOptions
                {
                    AutoRefreshToken = true,
                    AutoConnectRealtime = true // Wichtig für Realtime!
                };

                return new global::Supabase.Client(settings.Url, settings.ApiKey, options);
            });
            builder.Services.AddSingleton<Services.Supabase.SupabaseAuthService>();

            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.TaskItem>(supaClient, "tasks"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.EventItem>(supaClient, "calendar_events"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.ChatMessage>(supaClient, "chat_messages"));
            builder.Services.AddSingleton(sp => new Services.Supabase.SupabaseRepository<AllesApp.Models.FileResource>(supaClient, "files"));

            builder.Services.AddSingleton<Services.Supabase.SupabaseUserProfileService>(sp => new Services.Supabase.SupabaseUserProfileService(supaClient));
            builder.Services.AddSingleton<Services.Supabase.SupabaseRealtimeChatService>();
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