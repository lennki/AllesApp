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

        private void ListMenuButton_Clicked(object sender, EventArgs e)
        {
            ListMenuOverlay.IsVisible = !ListMenuOverlay.IsVisible;
        }

        private void ListMenu_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selected = e.CurrentSelection?.FirstOrDefault() as Models.TaskList;
            if (selected != null && BindingContext is ToDoListeViewModel vm)
            {
                vm.SelectedList = selected;
            }

            ListMenuOverlay.IsVisible = false;
            if (sender is CollectionView cv) cv.SelectedItem = null;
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