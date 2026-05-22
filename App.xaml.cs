using Microsoft.Extensions.DependencyInjection;
using System;
using System.IO;
using System.Threading.Tasks;

namespace AllesApp;

public partial class App : Application
{
	public App()
	{
		InitializeComponent();

		// Global handlers to log unexpected exceptions and avoid immediate debugger breaks
		AppDomain.CurrentDomain.UnhandledException += (s, e) =>
		{
			try
			{
				var ex = e.ExceptionObject as Exception ?? new Exception("Unhandled exception (non-Exception object)");
				LogException(ex, "AppDomain.CurrentDomain.UnhandledException");
			}
			catch { }
		};

		TaskScheduler.UnobservedTaskException += (s, e) =>
		{
			try
			{
				LogException(e.Exception, "TaskScheduler.UnobservedTaskException");
			}
			catch { }
			e.SetObserved();
		};
	}

	protected override Window CreateWindow(IActivationState? activationState)
	{
		return new Window(new AppShell());
	}

	// Simple file logger for unexpected exceptions. Keep lightweight to avoid cascading failures.
	public static void LogException(Exception ex, string source)
	{
		try
		{
			var dir = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
			var path = Path.Combine(dir, "AllesApp_errors.log");
			File.AppendAllText(path, $"{DateTime.Now:O} [{source}] {ex}\n\n");
		}
		catch { }
	}
}