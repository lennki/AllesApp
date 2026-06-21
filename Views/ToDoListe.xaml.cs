using AllesApp.ViewModels;
using Microsoft.Maui.Controls;
using System;
using AllesApp.Helpers;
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

            try
            {
                if (BindingContext is ToDoListeViewModel vm && vm.LoadCommand?.CanExecute(null) == true)
                {
                    vm.LoadCommand.Execute(null);
                    await Task.Delay(10);
                }
            }
            catch (Exception ex)
            {
                await PageDebugHelper.LogExceptionAsync(this, "OnAppearing.ExecuteLoadCommand", ex);
            }
        }
    }
}