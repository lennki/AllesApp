using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System.Diagnostics;

namespace AllesApp.Helpers
{
    public static class PageDebugHelper
    {
        const string LogFileName = "todo_debug.log";

        public static async Task LogExceptionAsync(Page page, string context, Exception ex)
        {
            try
            {
                Debug.WriteLine($"[PageDebug] {context} - Exception: {ex}");

                var pageInfo = page?.GetType().FullName ?? "<null page>";
                var bcInfo = page?.BindingContext?.GetType().FullName ?? "<null BindingContext>";
                var entry = $"{DateTime.UtcNow:o} | {context}\nPage: {pageInfo}\nBindingContext: {bcInfo}\nException: {ex}\n\n";

                var path = Path.Combine(FileSystem.AppDataDirectory, LogFileName);
                File.AppendAllText(path, entry);

#if DEBUG
                try
                {
                    if (Application.Current?.MainPage != null)
                        await Application.Current.MainPage.DisplayAlert("Fehler - ToDoPage", $"{ex.GetType().Name}: {ex.Message}", "OK");
                }
                catch { }
#endif
            }
            catch (Exception logEx)
            {
                Debug.WriteLine($"[PageDebug] Failed to log exception: {logEx}");
            }
        }
    }
}