namespace AllesApp.Views;

public partial class Profil : ContentPage
{
    private bool _suppressNavigationGuard;
    private bool _navigationSubscribed;
    private string? _pendingNavigationTarget;

	public Profil(ViewModels.ProfilViewModel viewModel)
	{
		InitializeComponent();
		BindingContext = viewModel;
	}

    protected override bool OnBackButtonPressed()
    {
        _pendingNavigationTarget = null;
        _ = ConfirmLeaveAsync(true);
        return true;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_navigationSubscribed && Shell.Current != null)
        {
            Shell.Current.Navigating += OnShellNavigating;
            _navigationSubscribed = true;
        }

        if (BindingContext is ViewModels.ProfilViewModel viewModel)
        {
            _ = viewModel.InitializeAsync();
        }
    }

    protected override void OnDisappearing()
    {
        if (_navigationSubscribed && Shell.Current != null)
        {
            Shell.Current.Navigating -= OnShellNavigating;
            _navigationSubscribed = false;
        }

        base.OnDisappearing();
    }

    private void OnShellNavigating(object? sender, ShellNavigatingEventArgs e)
    {
        if (_suppressNavigationGuard)
        {
            return;
        }

        if (BindingContext is not ViewModels.ProfilViewModel viewModel || !viewModel.IsOwnProfile || !viewModel.HasUnsavedChanges)
        {
            return;
        }

        _pendingNavigationTarget = e.Target?.Location?.OriginalString;
        e.Cancel();
        _ = ConfirmLeaveAsync(false);
    }

    private async Task ConfirmLeaveAsync(bool popNavigation)
    {
        if (BindingContext is not ViewModels.ProfilViewModel viewModel || !viewModel.IsOwnProfile || !viewModel.HasUnsavedChanges)
        {
            await ContinueNavigationAsync(popNavigation);
            return;
        }

        var choice = await DisplayAlert("Änderungen speichern?", "Du hast ungespeicherte Änderungen. Möchtest du sie vor dem Verlassen speichern?", "Speichern", "Verwerfen");
        if (choice)
        {
            var saved = await viewModel.SaveAsync();
            if (!saved)
            {
                return;
            }
        }

        await ContinueNavigationAsync(popNavigation);
    }

    private async Task ContinueNavigationAsync(bool popNavigation)
    {
        _suppressNavigationGuard = true;

        try
        {
            if (popNavigation || string.IsNullOrWhiteSpace(_pendingNavigationTarget) || Shell.Current == null)
            {
                if (Shell.Current?.Navigation != null)
                {
                    await Shell.Current.Navigation.PopAsync();
                }
            }
            else
            {
                await Shell.Current.GoToAsync(_pendingNavigationTarget, animate: false);
            }
        }
        finally
        {
            _pendingNavigationTarget = null;
            _suppressNavigationGuard = false;
        }
    }
}
