using AllesApp.Models;
using AllesApp.Services.Supabase;
using Microsoft.Maui.Controls;
using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.ComponentModel;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;


namespace AllesApp.ViewModels
{
    public class ToDoListeViewModel : BindableObject
    {
        // track items that are currently being updated to avoid recursion/loops
        private readonly HashSet<Guid> _itemsUpdating = new HashSet<Guid>();
        private readonly SupabaseRepository<TaskItem>? _repo;
        private readonly SupabaseRepository<TaskList>? _listRepo;
        private readonly SupabaseAuthService? _auth;

        public ObservableCollection<TaskItem> Tasks { get; } = new ObservableCollection<TaskItem>();
        public ObservableCollection<TaskList> Lists { get; } = new ObservableCollection<TaskList>();
        public ObservableCollection<TaskList> EditableLists { get; } = new();

        private bool _isEditPopupVisible;
        public bool IsEditPopupVisible
        {
            get => _isEditPopupVisible;
            set { _isEditPopupVisible = value; OnPropertyChanged(); }
        }

        private TaskList? _selectedList;
        public TaskList? SelectedList
        {
            get => _selectedList;
            set
            {
                var old = _selectedList;
                _selectedList = value;
                OnPropertyChanged();
                try
                {
                    Debug.WriteLine($"SelectedList changed from '{old?.Name ?? "<null>"}' ({old?.Id}) to '{_selectedList?.Name ?? "<null>"}' ({_selectedList?.Id})");
                }
                catch { }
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
        public ICommand DeleteToDoCommand { get; }
        public ICommand DeleteListCommand { get; }
        public ICommand AddListCommand { get; }
        public ICommand AddToDoCommand { get; }
        public ICommand OpenEditListCommand { get; }
        public ICommand CancelEditListViewCommand { get; }
        public ICommand EditToDoInteractiveCommand { get; }
        public ICommand EditListInteractiveCommand { get; }

        // Fallback-Konstruktor: keine Services vorhanden -> no-op VM, zeigt leere Listen
        public ToDoListeViewModel()
        {
            _repo = null;
            _listRepo = null;
            _auth = null;

            LoadCommand = new Command(async () => await Task.CompletedTask);
            AddCommand = new Command<TaskItem>(async (t) => { await Task.CompletedTask; });
            UpdateCommand = new Command<TaskItem>(async (t) => { await Task.CompletedTask; });
            DeleteToDoCommand = new Command<TaskItem>(async (t) => { await Task.CompletedTask; });
            DeleteListCommand = new Command<TaskItem>(async (t) => { await Task.CompletedTask; });
            AddListCommand = new Command(async () => { await Task.CompletedTask; });
            AddToDoCommand = new Command(async () => { await Task.CompletedTask; });
            OpenEditListCommand = new Command(async () => { await Task.CompletedTask; });
            CancelEditListViewCommand = new Command(async () => { await Task.CompletedTask; });
            EditToDoInteractiveCommand = new Command(async () => { await Task.CompletedTask; });
            EditListInteractiveCommand = new Command(async () => { await Task.CompletedTask; });

        }

        // Original-Konstruktor für echten Betrieb (bleibt unverändert)
        public ToDoListeViewModel(SupabaseRepository<TaskItem> repo, SupabaseRepository<TaskList> listRepo, SupabaseAuthService auth)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _listRepo = listRepo ?? throw new ArgumentNullException(nameof(listRepo));
            _auth = auth ?? throw new ArgumentNullException(nameof(auth));

            LoadCommand = new Command(async () => await LoadAsync());
            AddListCommand = new Command(async () => await AddListInteractiveAsync());
            AddToDoCommand = new Command(async () => await AddToDo());
            

            AddCommand = new Command<TaskItem>(async (t) =>
            {
                if (t == null) { Debug.WriteLine("[Debug] AddCommand invoked with null parameter"); return; }
                await AddAsync(t);
            });

            UpdateCommand = new Command<TaskItem>(async (t) =>
            {
                if (t == null) { Debug.WriteLine("[Debug] UpdateCommand invoked with null parameter"); return; }
                await UpdateAsync(t);
            });

            DeleteToDoCommand = new Command<TaskItem>(async (t) =>
            {
                if (t == null) { Debug.WriteLine("[Debug] DeleteToDoCommand invoked with null parameter"); return; }
                await DeleteToDoAsync(t);
            });

            DeleteListCommand = new Command<TaskList>(async (l) =>
            {
                if (l == null) { Debug.WriteLine("[Debug] DeleteListCommand invoked with null parameter"); return; }
                await DeleteListAsync(l);
            });

            OpenEditListCommand = new Command(async () =>
            {
                await OpenEditListAsync();
                IsEditPopupVisible = true;
            });

            CancelEditListViewCommand =  new Command(async () =>
            {
                IsEditPopupVisible = false;
            });

            EditToDoInteractiveCommand = new Command<TaskItem>(async (t) => 
            { 
                if (t == null) { Debug.WriteLine("[Debug] EditToDoInteractiveCommand invoked with null parameter"); return; }
                await EditToDoInteractiveAsync(t);
            });

            EditListInteractiveCommand = new Command<TaskList>(async (l) =>
            {
                if (l == null) { Debug.WriteLine("[Debug] EditListInteractiveCommand invoked with null parameter"); return; }
                await EditListInteractiveAsync(l);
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
            if (_auth == null || _listRepo == null)
            {
                Debug.WriteLine("[Debug] LoadListsAsync: auth or listRepo is null, clearing Lists.");
                Lists.Clear();
                return;
            }

            try
            {
                var userIdStr = await _auth.GetCurrentUserIdAsync();
                if (string.IsNullOrEmpty(userIdStr)) { Debug.WriteLine("[Debug] LoadListsAsync: userIdStr empty"); Lists.Clear(); return; }
                if (!Guid.TryParse(userIdStr, out var userId)) { Debug.WriteLine("[Debug] LoadListsAsync: userIdStr not a GUID"); Lists.Clear(); return; }

                //GetAllAsync ist ineffizient, da er alle Listen aller Nutzer zurückgibt und wir dann clientseitig filtern müssen. Besser wäre eine serverseitige Filterung, z.B. über einen RPC oder eine Query mit Filterparameter. Aber solange das Backend das nicht unterstützt, müssen wir mit diesem Ansatz leben.
                var allLists = await _listRepo.GetAllAsync() ?? Enumerable.Empty<TaskList>();
                var safeLists = allLists.Where(l => l != null).ToList();

                if (safeLists.Count != allLists.Count())
                    Debug.WriteLine($"[Warning] LoadListsAsync: repository returned {allLists.Count()} entries but {safeLists.Count} non-null.");

                var mine = safeLists.Where(l => l.UserId == userId).OrderBy(l => l.Name).ToList();

                // Preserve currently selected list by Id if possible to avoid Picker jumping to first entry
                var currentSelectedId = SelectedList?.Id;

                Lists.Clear();
                foreach (var l in mine) Lists.Add(l);
               
                if (currentSelectedId != null)
                {
                    var preserved = Lists.FirstOrDefault(x => x.Id == currentSelectedId);
                    if (preserved != null) //Dieser check ist wahrscheinlich überflüssig weil currentSelectedId ja nur gesetzt ist wenn vorher schon eine Liste ausgewählt war, die ja in der neuen Liste enthalten sein sollte. Aber sicher ist sicher.
                    {
                        SelectedList = preserved;
                    }
                    else if (SelectedList == null && Lists.Any()) //Diese Elseif ist doppelt und wird direkt darunter nochmal geprüft, aber falls die vorher ausgewählte Liste nicht mehr exist Dementsprechent kann dieser Check Gelöscht werden, da er sowieso immer true sein wird wenn die vorher ausgewählte Liste nicht mehr existiert.
                    {
                        SelectedList = Lists.First();
                    }
                }
                else if (SelectedList == null && Lists.Any())
                {
                    SelectedList = Lists.First();
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadListsAsync error: {ex}");
                try { await Application.Current.MainPage.DisplayAlert("Fehler beim Laden der Listen", ex.Message, "OK"); } catch { }
                Lists.Clear();
            }
        }

        public async Task LoadTasksForSelectedListAsync()
        {
            if (SelectedList == null)
            {
                Debug.WriteLine("[Debug] LoadTasksForSelectedListAsync: SelectedList is null -> clearing Tasks.");
                Tasks.Clear();
                return;
            }

            if (_repo == null)
            {
                Debug.WriteLine("[Debug] LoadTasksForSelectedListAsync: _repo is null -> clearing Tasks.");
                Tasks.Clear();
                return;
            }

            IsBusy = true;
            try
            {
                var all = await _repo.GetAllAsync() ?? Enumerable.Empty<TaskItem>();
                var allList = all.ToList();
                var safeAll = allList.Where(t => t != null).ToList();
                if (safeAll.Count != allList.Count)
                {
                    Debug.WriteLine($"[Warning] LoadTasksForSelectedListAsync: repository returned {allList.Count} entries but {safeAll.Count} non-null.");
                    for (int i = 0; i < allList.Count; i++)
                    {
                        if (allList[i] == null)
                            Debug.WriteLine($"[Warning] LoadTasksForSelectedListAsync: null element at index {i} in repository result.");
                    }
                }

                var mine = safeAll.Where(t => t.ListId == SelectedList.Id)
                                  .OrderBy(t => t.DueAt);

                Tasks.Clear();
                foreach (var t in mine) Tasks.Add(t);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"LoadTasksForSelectedListAsync error: {ex}");
                try { await Application.Current.MainPage.DisplayAlert("Fehler beim Laden der Tasks", ex.Message, "OK"); } catch { }
                Tasks.Clear();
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
                Debug.WriteLine($"AddAsync: created -> Id={created?.Id}, ListId={created?.ListId}");
                return created;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"AddAsync error: {ex}");
                try { await Application.Current.MainPage.DisplayAlert("Fehler beim Anlegen", ex.Message, "OK"); } catch { }
                return null;
            }
        }

        private async Task<string?> CallNameDisplay()
        {
            var name = await Application.Current.MainPage.DisplayPromptAsync("Bearbeiten", "Neuer Name:");

            if (string.IsNullOrWhiteSpace(name))
                return null;

            return name.Trim();
        }

        public async Task EditToDoInteractiveAsync(TaskItem item)
        {
            if (item == null) return;

            var newName = await CallNameDisplay();

            if (string.IsNullOrWhiteSpace(newName))
                return;

            if (newName == item.Title)
                return;

            item.Title = newName;

            await UpdateAsync(item);
        }

        public async Task EditListInteractiveAsync(TaskList list)
        {
            if (list == null) return;

            var newName = await CallNameDisplay();

            if (string.IsNullOrWhiteSpace(newName))
                return;

            if (newName == list.Name)
                return;

            list.Name = newName;
            await _listRepo.UpdateAsync(list.Id, list);

            var index = Lists.IndexOf(list);
            if (index >= 0)
                Lists[index] = list;
        }

        public async Task EditListAsync()
        {
            if (_listRepo == null)
                return;

            try
            {
                foreach (var list in EditableLists)
                {
                    var original = Lists.FirstOrDefault(x => x.Id == list.Id);
                    if (original == null)
                        continue;

                    // nur speichern wenn geändert
                    if (original.Name != list.Name)
                    {
                        original.Name = list.Name;

                        await _listRepo.UpdateAsync(original.Id, original);
                    }
                }

                await LoadListsAsync();

                IsEditPopupVisible = false;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"EditListAsync error: {ex}");
                await Application.Current.MainPage.DisplayAlert("Fehler", ex.Message, "OK");
            }
        }
        private async Task OpenEditListAsync()
        {
            EditableLists.Clear();

            foreach (var l in Lists)
            {
                // Clone → verhindert sofortiges Speichern beim Tippen
                EditableLists.Add(new TaskList
                {
                    Id = l.Id,
                    Name = l.Name,
                    UserId = l.UserId
                });
            }
        }

        public async Task<TaskItem> UpdateAsync(TaskItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));

            // avoid re-entrancy: if we are already updating this item due to PropertyChanged handler, skip
            if (_itemsUpdating.Contains(item.Id))
            {
                Debug.WriteLine($"UpdateAsync: skipping update for {item.Id} because update is already in progress.");
                return item;
            }

            item.UpdatedAt = DateTime.UtcNow;
            try
            {
                _itemsUpdating.Add(item.Id);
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
            finally
            {
                _itemsUpdating.Remove(item.Id);
            }
        }

        private void SubscribeToTaskItem(TaskItem item)
        {
            if (item == null) return;
            item.PropertyChanged += TaskItem_PropertyChanged;
        }

        private void UnsubscribeFromTaskItem(TaskItem item)
        {
            if (item == null) return;
            try { item.PropertyChanged -= TaskItem_PropertyChanged; } catch { }
        }

        private void TaskItem_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (sender is TaskItem ti && (e.PropertyName == nameof(TaskItem.IsCompleted) || e.PropertyName == nameof(TaskItem.Status)))
            {
                // fire-and-forget update; UpdateAsync handles reentrancy
                _ = UpdateAsync(ti);
            }
        }

        public async Task DeleteToDoAsync(TaskItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            await _repo!.DeleteAsync(item.Id);
            var existing = Tasks.FirstOrDefault(t => t.Id == item.Id);
            if (existing != null) Tasks.Remove(existing);
        }

        public async Task DeleteListAsync(TaskList list)
        {
            if (list == null) return;
            var tasksToDelete = Tasks.Where(t => t.ListId == list.Id).ToList();

            foreach (var task in tasksToDelete)
            {
                await _repo!.DeleteAsync(task.Id);
            }

            await _listRepo!.DeleteAsync(list.Id);

            Lists.Remove(list);

            foreach (var task in tasksToDelete)
                Tasks.Remove(task);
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

        public async Task AddToDo()
        {
            try
            {
                var title = await Application.Current.MainPage.DisplayPromptAsync("Neue ToDo", "Titel der Aufgabe:");
                if (string.IsNullOrWhiteSpace(title)) return; // Abbruch beim Cancel oder leerem Titel

                var priority = await Application.Current.MainPage.DisplayActionSheet("Priorität", "Abbrechen", null, "Niedrig", "Mittel", "Hoch");
                // Bei Auswahl "Abbrechen" oder leer -> Vorgang abbrechen
                if (string.IsNullOrWhiteSpace(priority) || priority == "Abbrechen") return;

                // Zeige nach Priorität eine kleine modale Seite mit DatePicker an
                var dueAt = await ShowDatePickerAsync();
                if (!dueAt.HasValue) return; // Abbruch, wenn der Nutzer auf "Abbrechen" im DatePicker klickt

                var item = new TaskItem { Title = title.Trim(), Status = "incomplete", CreatedAt = DateTime.UtcNow};
                item.DueAt = dueAt.Value;

                try
                {
                    if (!string.IsNullOrEmpty(priority))
                    {
                        item.Priority = priority.Equals("Hoch", StringComparison.OrdinalIgnoreCase) ? TaskPriority.High
                                        : priority.Equals("Niedrig", StringComparison.OrdinalIgnoreCase) ? TaskPriority.Low
                                        : TaskPriority.Normal;
                    }
                }
                catch { }

                await AddAsync(item);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"AddToDoTask error: {ex}");
                try { await Application.Current.MainPage.DisplayAlert("Fehler", ex.Message, "OK"); } catch { }
            }
        }

        // Kleine modale Seite mit DatePicker zur Auswahl eines Datums
        private async Task<DateTime?> ShowDatePickerAsync()
        {
            var tcs = new TaskCompletionSource<DateTime?>();

            try
            {
                var page = new ContentPage
                {
                    Title = "Fälligkeitsdatum",
                    Content = new VerticalStackLayout
                    {
                        Padding = new Thickness(20),
                        Spacing = 12,
                        Children =
                        {
                            new Label { Text = "Wähle ein Datum:", FontAttributes = FontAttributes.Bold },
                            new DatePicker { Date = DateTime.Now, MinimumDate = DateTime.Now.AddYears(-1), MaximumDate = DateTime.Now.AddYears(10) },
                            new HorizontalStackLayout
                            {
                                Spacing = 10,
                                Children =
                                {
                                    new Button { Text = "Abbrechen" },
                                    new Button { Text = "OK" }
                                }
                            }
                        }
                    }
                };

                // Controls access
                var datePicker = (DatePicker)((VerticalStackLayout)page.Content).Children[1];
                var btnCancel = (Button)((HorizontalStackLayout)((VerticalStackLayout)page.Content).Children[2]).Children[0];
                var btnOk = (Button)((HorizontalStackLayout)((VerticalStackLayout)page.Content).Children[2]).Children[1];

                btnCancel.Clicked += async (s, e) =>
                {
                    try { await Application.Current.MainPage.Navigation.PopModalAsync(); } catch { }
                    tcs.TrySetResult(null); // Abbruch
                };

                btnOk.Clicked += async (s, e) =>
                {
                    var selected = datePicker.Date;
                    try { await Application.Current.MainPage.Navigation.PopModalAsync(); } catch { }
                    tcs.TrySetResult(selected);
                };

                // Push modal (await, damit die Navigation abgeschlossen ist bevor wir weiterarbeiten)
                await Application.Current.MainPage.Navigation.PushModalAsync(page);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"ShowDatePickerAsync error: {ex}");
                tcs.TrySetResult(null);
            }

            return await tcs.Task;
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