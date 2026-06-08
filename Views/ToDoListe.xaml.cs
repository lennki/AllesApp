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
            await _vm.AddListAsync(name);
        }

        private async void OnAddClicked(object sender, EventArgs e)
        {
            var title = NewTitle.Text?.Trim();
            if (string.IsNullOrEmpty(title)) return;
            var item = new TaskItem { Title = title };
            await _vm.AddAsync(item);
            NewTitle.Text = string.Empty;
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

        private async void OnTaskCheckedChanged(object sender, CheckedChangedEventArgs e)
        {
            if (sender is CheckBox cb && cb.BindingContext is TaskItem t)
            {
                t.IsCompleted = e.Value;
                await _vm.UpdateAsync(t);
            }
        }
    }
}