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
        private readonly SupabaseRepository<TaskItem>? _repo;
        private readonly SupabaseRepository<TaskList>? _listRepo;
        private readonly SupabaseAuthService? _auth;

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
        public ICommand AddToDoCommand { get; }

        // Fallback-Konstruktor: keine Services vorhanden -> no-op VM, zeigt leere Listen
        public ToDoListeViewModel()
        {
            _repo = null;
            _listRepo = null;
            _auth = null;

            LoadCommand = new Command(async () => await Task.CompletedTask);
            AddCommand = new Command<TaskItem>(async (t) => { await Task.CompletedTask; });
            UpdateCommand = new Command<TaskItem>(async (t) => { await Task.CompletedTask; });
            DeleteCommand = new Command<TaskItem>(async (t) => { await Task.CompletedTask; });
            AddListCommand = new Command(async () => { await Task.CompletedTask; });
            AddToDoCommand = new Command(async () => { await Task.CompletedTask; });
        }

        // Original-Konstruktor für echten Betrieb (bleibt unverändert)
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

            AddToDoCommand = new Command(async () =>
            {
                try
                {
                    var title = await Application.Current.MainPage.DisplayPromptAsync("Neue ToDo", "Titel der Aufgabe:");
                    if (string.IsNullOrWhiteSpace(title)) return;
                    var item = new TaskItem { Title = title.Trim(), Status = "open", CreatedAt = DateTime.UtcNow };
                    await AddAsync(item);
                }
                catch (Exception ex)
                {
                    Debug.WriteLine($"AddToDoCommand error: {ex}");
                    try { await Application.Current.MainPage.DisplayAlert("Fehler", ex.Message, "OK"); } catch { }
                }
            });
        }

        // Statische Fabrik: versucht DI zu nutzen oder erzeugt sinnvollen Fallback
        public static BindableObject CreateFromServices(IServiceProvider? services)
        {
            try
            {
                // Falls VM direkt registriert ist
                if (services != null)
                {
                    var direct = services.GetService<ToDoListeViewModel>();
                    if (direct != null) return direct;

                    var repo = services.GetService<SupabaseRepository<TaskItem>>();
                    var listRepo = services.GetService<SupabaseRepository<TaskList>>();
                    var auth = services.GetService<SupabaseAuthService>();

                    if (repo != null && listRepo != null && auth != null)
                    {
                        return new ToDoListeViewModel(repo, listRepo, auth);
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CreateFromServices error: {ex}");
            }

            // Kein funktionales Backend: sichere Fallback-VM erstellen
            Debug.WriteLine("Supabase services not available - using empty fallback VM.");
            return new EmptyToDoViewModel();
        }

        // Füge Debug-Logging hinzu und (temporär) ein Test-Item, damit du sehen kannst, ob die View Items rendert.
        public async Task LoadAsync()
        {
            Debug.WriteLine("ToDoListeViewModel.LoadAsync start");
            if (IsBusy) return;
            IsBusy = true;
            try
            {
                await LoadListsAsync();
                Debug.WriteLine($"[Debug] Lists.Count={Lists.Count}");
                if (SelectedList == null && Lists.Any()) SelectedList = Lists.First();
                Debug.WriteLine($"[Debug] SelectedList={(SelectedList==null? "null": SelectedList.Name)}");

                // Debug: falls keine Tasks geladen werden (z. B. weil kein Backend / kein SelectedList),
                // erstelle temporär eine Testliste + ein Test-Task, nur zum Sichtbarkeits-Check.
#if DEBUG
                if (!Tasks.Any())
                {
                    // Entferne diesen Block wieder, wenn Anzeige bestätigt ist.
                    var tmpList = new TaskList { Name = "DEBUG-Liste", UserId = Guid.NewGuid() };
                    if (!Lists.Any(l => l.Name == tmpList.Name))
                        Lists.Add(tmpList);

                    SelectedList ??= Lists.First();
                    Tasks.Add(new TaskItem { Title = "DEBUG: Test-Item 1", CreatedAt = DateTime.UtcNow, ListId = SelectedList.Id });
                    Debug.WriteLine("[Debug] Added temporary test TaskItem to Tasks collection.");
                }
#endif
            }
            finally
            {
                IsBusy = false;
                Debug.WriteLine("ToDoListeViewModel.LoadAsync end");
            }
        }

        public async Task LoadListsAsync()
        {
            var userIdStr = await _auth?.GetCurrentUserIdAsync() ?? string.Empty;
            if (string.IsNullOrEmpty(userIdStr)) { Lists.Clear(); return; }
            if (!Guid.TryParse(userIdStr, out var userId)) { Lists.Clear(); return; }

            var allLists = await _listRepo!.GetAllAsync();
            var mine = allLists.Where(l => l.UserId == userId).OrderBy(l => l.Name);

            Lists.Clear();
            foreach (var l in mine) Lists.Add(l);
        }

        public async Task LoadTasksForSelectedListAsync()
        {
            if (SelectedList == null) return;
            IsBusy = true;
            try
            {
                var all = await _repo!.GetAllAsync();
                var mine = all.Where(t => t.ListId == SelectedList.Id)
                              .OrderBy(t => t.DueAt);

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

            var userIdStr = await _auth!.GetCurrentUserIdAsync();
            if (!Guid.TryParse(userIdStr, out var userId)) throw new InvalidOperationException("Current user not available");

            item.UserId = userId;
            item.CreatedAt = DateTime.UtcNow;
            item.ListId = SelectedList.Id;

            try
            {
                var created = await _repo!.AddAsync(item);
                if (created != null) Tasks.Insert(0, created);
                return created;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"AddAsync error: {ex}");
                try { await Application.Current.MainPage.DisplayAlert("Fehler beim Anlegen", ex.Message, "OK"); } catch { }
                return null;
            }
        }

        public async Task<TaskItem> UpdateAsync(TaskItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            item.UpdatedAt = DateTime.UtcNow;
            try
            {
                var updated = await _repo!.UpdateAsync(item.Id, item);
                if (updated != null)
                {
                    var idx = Tasks.IndexOf(Tasks.FirstOrDefault(t => t.Id == updated.Id));
                    if (idx >= 0) Tasks[idx] = updated;
                }
                return updated;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"UpdateAsync error: {ex}");
                try { await Application.Current.MainPage.DisplayAlert("Fehler beim Aktualisieren", ex.Message, "OK"); } catch { }
                return null;
            }
        }

        public async Task DeleteAsync(TaskItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            await _repo!.DeleteAsync(item.Id);
            var existing = Tasks.FirstOrDefault(t => t.Id == item.Id);
            if (existing != null) Tasks.Remove(existing);
        }

        public async Task<TaskList> AddListAsync(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) throw new ArgumentNullException(nameof(name));

            var userIdStr = await _auth!.GetCurrentUserIdAsync();
            if (!Guid.TryParse(userIdStr, out var userId)) throw new InvalidOperationException("Current user not available");

            var list = new TaskList { Name = name.Trim(), UserId = userId };
            var created = await _listRepo!.AddAsync(list);
            if (created != null)
            {
                Lists.Add(created);
                SelectedList = created;
            }
            return created;
        }

        public async Task AddListInteractiveAsync()
        {
            try
            {
                var name = await Application.Current.MainPage.DisplayPromptAsync("Neue Liste", "Name der Liste:");
                if (string.IsNullOrWhiteSpace(name)) return;
                await AddListAsync(name.Trim());
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"AddListInteractiveAsync error: {ex}");
                try { await Application.Current.MainPage.DisplayAlert("Fehler", ex.Message, "OK"); } catch { }
            }
        }

        // Fallback-ViewModel falls keine Services verfügbar sind
        private class EmptyToDoViewModel : BindableObject
        {
            public ObservableCollection<TaskItem> Tasks { get; } = new ObservableCollection<TaskItem>();
            public ObservableCollection<TaskList> Lists { get; } = new ObservableCollection<TaskList>();
            public TaskList? SelectedList { get; set; }
            public bool IsBusy { get; set; }

            public ICommand LoadCommand => new Command(() => { });
            public ICommand AddCommand => new Command(() => { });
            public ICommand UpdateCommand => new Command<TaskItem>((t) => { });
            public ICommand DeleteCommand => new Command<TaskItem>((t) => { });
            public ICommand AddListCommand => new Command(() => { });
            public ICommand AddToDoCommand => new Command(() => { });

            public Task LoadAsync() => Task.CompletedTask;
        }
    }
}