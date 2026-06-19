using AllesApp.ViewModels;
using Microsoft.Maui.Controls;

namespace AllesApp.Views
{
    public partial class ToDoListe : ContentPage
    {
        public ToDoListe(ToDoListeViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            // Minimal: View ruft nur das VM-Command auf, keine Business-Logik im Code-Behind.
            if (BindingContext is ToDoListeViewModel vm && vm.LoadCommand?.CanExecute(null) == true)
                vm.LoadCommand.Execute(null);
        }
    }
}