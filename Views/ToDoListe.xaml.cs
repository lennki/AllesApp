using AllesApp.Helpers;
using AllesApp.Models;
using AllesApp.ViewModels;
using Microsoft.Maui.Controls;
using System;
using System.Threading.Tasks;

namespace AllesApp.Views
{
    public partial class ToDoListe : ContentPage
    {
        public ToDoListe(ToDoListeViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (BindingContext is ToDoListeViewModel vm && vm.LoadCommand?.CanExecute(null) == true)
            {
                vm.LoadCommand.Execute(null);
                await Task.Delay(10);
            }
            
        }
        private async void CheckBox_CheckedChanged(object sender, CheckedChangedEventArgs e)
        {
            if (sender is CheckBox checkbox &&
                checkbox.BindingContext is TaskItem task)
            {
                task.IsCompleted = e.Value;

                await ((ToDoListeViewModel)BindingContext)
                    .UpdateAsync(task);
            }
        }
    }

}