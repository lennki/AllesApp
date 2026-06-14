using AllesApp.Models;
using AllesApp.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Maui.Controls;
using System;
using System.Diagnostics;

namespace AllesApp.Views
{
    public partial class ToDoListe : ContentPage
    {
        private ToDoListeViewModel _vm;

        public ToDoListe()
        {
            InitializeComponent();

            // DI-Container über App.Services verwenden (Fallback bereits implementiert)
            _vm = App.Services?.GetService<ToDoListeViewModel>() ?? App.Services?.GetService(typeof(ToDoListeViewModel)) as ToDoListeViewModel;
            if (_vm == null)
            {
                // Falls DI nicht verfügbar: versuche manuell (alten Fallback-Code)
                var repo = App.Services?.GetService(typeof(Services.Supabase.SupabaseRepository<TaskItem>)) as Services.Supabase.SupabaseRepository<TaskItem>;
                var listRepo = App.Services?.GetService(typeof(Services.Supabase.SupabaseRepository<TaskList>)) as Services.Supabase.SupabaseRepository<TaskList>;
                var auth = App.Services?.GetService(typeof(Services.Supabase.SupabaseAuthService)) as Services.Supabase.SupabaseAuthService;
                _vm = new ToDoListeViewModel(repo, listRepo, auth);
            }

            BindingContext = _vm;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            _ = _vm.LoadAsync();
        }

        private async void OnAddListClicked(object sender, EventArgs e)
        {
            var name = await DisplayPromptAsync("Neue Liste", "Name der Liste:");
            if (string.IsNullOrWhiteSpace(name)) return;

            try
            {
                await _vm.AddListAsync(name);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"AddList error: {ex}");
                await DisplayAlert("Fehler beim Anlegen", ex.Message, "OK");
            }
        }

        private async void OnAddClicked(object sender, EventArgs e)
        {
            var title = NewTitle.Text?.Trim();
            if (string.IsNullOrEmpty(title)) return;
            var item = new TaskItem { Title = title };
            try
            {
                await _vm.AddAsync(item);
                NewTitle.Text = string.Empty;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Add task error: {ex}");
                await DisplayAlert("Fehler beim Hinzufügen", ex.Message, "OK");
            }
        }

        private async void OnDeleteClicked(object sender, EventArgs e)
        {
            if (sender is Button b && b.BindingContext is TaskItem t)
            {
                await _vm.DeleteAsync(t);
            }
        }

        private async void OnEditClicked(object sender, EventArgs e)
        {
            if (sender is Button b && b.BindingContext is TaskItem t)
            {
                t.Priority = t.Priority == TaskPriority.High ? TaskPriority.Normal : TaskPriority.High;
                await _vm.UpdateAsync(t);
            }
        }

        // nur die relevanten Methoden zeigen - geändert: OnTaskCheckedChanged setzt Status
        private async void OnTaskCheckedChanged(object sender, CheckedChangedEventArgs e)
        {
            if (sender is CheckBox cb && cb.BindingContext is TaskItem t)
            {
                try
                {
                    // Map Checkbox to status field expected by Supabase
                    t.Status = e.Value ? "complete" : "open";
                    await _vm.UpdateAsync(t);
                }
                catch(Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Update task error: {ex}");
                    await DisplayAlert("Fehler beim Aktualisieren", ex.Message, "OK");
                    // optional: undo UI-change
                    cb.IsChecked = !e.Value;
                }
            }
        }
    }
}