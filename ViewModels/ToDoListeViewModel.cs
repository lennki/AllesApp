using AllesApp.Models;
using AllesApp.Services.Supabase;
using Microsoft.Maui.Controls;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;

namespace AllesApp.ViewModels
{
    public class ToDoListeViewModel : BindableObject
    {
        private readonly SupabaseRepository<TaskItem> _repo;
        private readonly SupabaseRepository<TaskList> _listRepo;
        private readonly SupabaseAuthService _auth;

        public ObservableCollection<TaskItem> Tasks { get; } = new ObservableCollection<TaskItem>();
        public ObservableCollection<TaskList> Lists { get; } = new ObservableCollection<TaskList>();

        private TaskList? _selectedList;
        public TaskList? SelectedList
        {
            get => _selectedList;
            set
            {
                _selectedList = value;
                OnPropertyChanged();
                // bei Auswahl der Liste neu laden
                if (_selectedList != null)
                    _ = LoadTasksForSelectedListAsync();
            }
        }

        private bool _isBusy;
        public bool IsBusy
        {
            get => _isBusy;
            set { _isBusy = value; OnPropertyChanged(); }
        }

        public ICommand LoadCommand { get; }
        public ICommand AddCommand { get; }
        public ICommand UpdateCommand { get; }
        public ICommand DeleteCommand { get; }
        public ICommand AddListCommand { get; }

        public ToDoListeViewModel(SupabaseRepository<TaskItem> repo, SupabaseRepository<TaskList> listRepo, SupabaseAuthService auth)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _listRepo = listRepo ?? throw new ArgumentNullException(nameof(listRepo));
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));

            LoadCommand = new Command(async () => await LoadAsync());
            AddCommand = new Command<TaskItem>(async (t) => await AddAsync(t));
            UpdateCommand = new Command<TaskItem>(async (t) => await UpdateAsync(t));
            DeleteCommand = new Command<TaskItem>(async (t) => await DeleteAsync(t));
            AddListCommand = new Command(async () => await AddListInteractiveAsync());
        }

        // Gesamt-Ladevorgang: Listen zuerst, dann Tasks der ausgewählten Liste
        public async Task LoadAsync()
        {
            if (IsBusy) return;
            IsBusy = true;
            try
            {
                await LoadListsAsync();
                // setze eine Standard-Auswahl, falls noch keine
                if (SelectedList == null && Lists.Any()) SelectedList = Lists.First();
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task LoadListsAsync()
        {
            var userIdStr = await _auth.GetCurrentUserIdAsync();
            if (string.IsNullOrEmpty(userIdStr)) { Lists.Clear(); return; }
            if (!Guid.TryParse(userIdStr, out var userId)) { Lists.Clear(); return; }

            var allLists = await _listRepo.GetAllAsync();
            var mine = allLists.Where(l => l.CreatorId == userId).OrderBy(l => l.Name);

            Lists.Clear();
            foreach (var l in mine) Lists.Add(l);
        }

        public async Task LoadTasksForSelectedListAsync()
        {
            if (SelectedList == null) return;
            IsBusy = true;
            try
            {
                var userIdStr = await _auth.GetCurrentUserIdAsync();
                if (string.IsNullOrEmpty(userIdStr)) { Tasks.Clear(); return; }
                if (!Guid.TryParse(userIdStr, out var userId)) { Tasks.Clear(); return; }

                var all = await _repo.GetAllAsync();
                var mine = all.Where(t => (t.CreatorId == userId || t.AssignedToUserId == userId) && t.ListId == SelectedList.Id)
                              .OrderByDescending(t => t.Priority).ThenBy(t => t.DueDate);

                Tasks.Clear();
                foreach (var t in mine) Tasks.Add(t);
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task<TaskItem> AddAsync(TaskItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            if (SelectedList == null) throw new InvalidOperationException("Keine Liste ausgewählt");

            var userIdStr = await _auth.GetCurrentUserIdAsync();
            if (!Guid.TryParse(userIdStr, out var userId)) throw new InvalidOperationException("Current user not available");

            item.CreatorId = userId;
            item.CreatedAt = DateTime.UtcNow;
            item.ListId = SelectedList.Id;

            var created = await _repo.AddAsync(item);
            if (created != null)
            {
                Tasks.Insert(0, created);
            }
            return created;
        }

        public async Task<TaskItem> UpdateAsync(TaskItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            item.UpdatedAt = DateTime.UtcNow;
            var updated = await _repo.UpdateAsync(item.Id, item);
            if (updated != null)
            {
                var idx = Tasks.IndexOf(Tasks.FirstOrDefault(t => t.Id == updated.Id));
                if (idx >= 0) Tasks[idx] = updated;
            }
            return updated;
        }

        public async Task DeleteAsync(TaskItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            await _repo.DeleteAsync(item.Id);
            var existing = Tasks.FirstOrDefault(t => t.Id == item.Id);
            if (existing != null) Tasks.Remove(existing);
        }

        public async Task<TaskList> AddListAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));

            var userIdStr = await _auth.GetCurrentUserIdAsync();
            if (!Guid.TryParse(userIdStr, out var userId)) throw new InvalidOperationException("Current user not available");

            var list = new TaskList { Name = name.Trim(), CreatorId = userId };
            var created = await _listRepo.AddAsync(list);
            if (created != null)
            {
                Lists.Add(created);
                SelectedList = created;
            }
            return created;
        }

        // Helper, falls UI aus CodeBehind interaktiv einen Namen abfragt
        public async Task AddListInteractiveAsync()
        {
            // placeholder - UI prompt wird im CodeBehind aufgerufen und ruft AddListAsync(name)
            await Task.CompletedTask;
        }
    }
}