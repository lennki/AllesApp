using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Maui.Controls;

namespace AllesApp.ViewModels
{
    public partial class MainPageViewModel : ObservableObject
    {
        // MVVM-Command, das zur ToDo-Liste navigiert
        [RelayCommand]
        private async Task OpenToDoAsync()
        {
            await Shell.Current.GoToAsync("//ToDoListe");
        }

        [RelayCommand]
        private async Task OpenCalendarAsync()
        {
            await Shell.Current.GoToAsync("//Kalender");
        }
    }
}
