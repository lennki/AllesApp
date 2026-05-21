using System.Windows.Input;
using Microsoft.Maui.Controls;

namespace AllesApp.ViewModels
{
    public class AppShellViewModel
    {
        public ICommand NavigateCommand { get; }

        public AppShellViewModel()
        {
            NavigateCommand = new Command<string>(async (route) =>
            {
                if (string.IsNullOrWhiteSpace(route))
                    return;

                try
                {
                    // Use absolute routing so Shell can resolve properly
                    var absolute = route.StartsWith("/") ? route : $"/{route}";
                    await Shell.Current.GoToAsync(absolute, animate: true);
                }
                catch (Exception)
                {
                    // swallow navigation errors for now to avoid unhandled exceptions in debug
                }
            });
        }
    }
}
