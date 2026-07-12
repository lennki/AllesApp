using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using AllesApp.Models;
using AllesApp.Services.Supabase;
using Microsoft.Extensions.Logging;

namespace AllesApp.Services.Tools
{
    public class ToDoTools : IToolHandler
    {
        private readonly SupabaseRepository<TaskItem> _repo;
        private readonly SupabaseRepository<TaskList> _listRepo;
        private readonly SupabaseAuthService _authService;
        private readonly ILogger<ToDoTools> _logger;

        public IReadOnlyCollection<string> SupportedToolNames => new[] { "add_todo", "delete_todo", "get_todos" };

        public ToDoTools(
            SupabaseRepository<TaskItem> repo,
            SupabaseRepository<TaskList> listRepo,
            SupabaseAuthService authService,
            ILogger<ToDoTools> logger)
        {
            _repo = repo ?? throw new ArgumentNullException(nameof(repo));
            _listRepo = listRepo ?? throw new ArgumentNullException(nameof(listRepo));
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public async Task<ToolResult> ExecuteAsync(ToolCallRequest request, CancellationToken cancellationToken = default)
        {
            if (request == null) throw new ArgumentNullException(nameof(request));

            if (string.Equals(request.Tool, "add_todo", StringComparison.OrdinalIgnoreCase))
                return await HandleAddTodoAsync(request.Input, cancellationToken);

            if (string.Equals(request.Tool, "delete_todo", StringComparison.OrdinalIgnoreCase))
                return await HandleDeleteTodoAsync(request.Input, cancellationToken);

            if (string.Equals(request.Tool, "get_todos", StringComparison.OrdinalIgnoreCase))
                return await HandleGetTodosAsync(request.Input, cancellationToken);

            return new ToolResult { Success = false, Output = $"Unknown tool: {request.Tool}" };
        }

        private async Task<ToolResult> HandleAddTodoAsync(string input, CancellationToken cancellationToken)
        {
            try
            {
                var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var payload = JsonSerializer.Deserialize<AddTodoRequest>(input ?? "{}", opts) ?? new AddTodoRequest();

                if (string.IsNullOrWhiteSpace(payload.Title))
                    return new ToolResult { Success = false, Output = "Feld 'title' ist erforderlich." };

                var userId = await GetCurrentUserIdAsync();
                if (!userId.HasValue)
                    return new ToolResult { Success = false, Output = "Aktueller Benutzer konnte nicht ermittelt werden." };

                // TaskItem.DueAt ist non-nullable => immer Wert zuweisen.
                DateTime due = DateTime.UtcNow.Date;
                if (!string.IsNullOrWhiteSpace(payload.DueDate))
                {
                    if (!DateTime.TryParseExact(payload.DueDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
                    {
                        if (!DateTime.TryParse(payload.DueDate, out parsed))
                            return new ToolResult { Success = false, Output = "Datum konnte nicht geparst werden. Erwartetes Format: yyyy-MM-dd." };
                    }
                    due = parsed.Date;
                }

                if (!Enum.TryParse<TaskPriority>(payload.Priority ?? "Normal", true, out var pr)) pr = TaskPriority.Normal;

                // resolve list id by either provided ListId or ListName; if list doesn't exist, create it
                Guid? listId = await ResolveListIdAsync(payload.ListId, payload.ListName, userId.Value);

                var item = new TaskItem
                {
                    Title = payload.Title.Trim(),
                    Notes = payload.Notes,
                    DueAt = due,
                    ListId = listId,
                    Priority = pr,
                    Status = string.IsNullOrWhiteSpace(payload.Status) ? "incomplete" : payload.Status,
                    UserId = userId
                };

                var created = await _repo.AddAsync(item);

                var listPart = !string.IsNullOrWhiteSpace(payload.ListName)
                    ? $" Liste: '{payload.ListName}'"
                    : (listId.HasValue ? $" ListeId: {listId}" : "");

                return new ToolResult
                {
                    Success = true,
                    Output = $"ToDo erstellt: '{created.Title}' (ID: {created.Id}).{listPart}"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Anlegen des ToDos.");
                return new ToolResult { Success = false, Output = "Fehler beim Erstellen des ToDos: " + ex.Message };
            }
        }

        private async Task<ToolResult> HandleDeleteTodoAsync(string input, CancellationToken cancellationToken)
        {
            try
            {
                var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var payload = JsonSerializer.Deserialize<DeleteTodoRequest>(input ?? "{}", opts) ?? new DeleteTodoRequest();

                var userId = await GetCurrentUserIdAsync();
                if (!userId.HasValue)
                    return new ToolResult { Success = false, Output = "Aktueller Benutzer konnte nicht ermittelt werden." };

                if (!string.IsNullOrWhiteSpace(payload.Id) && Guid.TryParse(payload.Id, out var id))
                {
                    await _repo.DeleteAsync(id);
                    return new ToolResult { Success = true, Output = $"ToDo (ID: {id}) gelöscht." };
                }

                var allItems = (await _repo.GetAllAsync()).Where(t => t.UserId == userId).ToList();

                // optional: filter by list name
                if (!string.IsNullOrWhiteSpace(payload.ListName))
                {
                    var lid = await ResolveListIdAsync(null, payload.ListName, userId.Value);
                    if (lid.HasValue)
                        allItems = allItems.Where(t => t.ListId == lid).ToList();
                    else
                        allItems = new List<TaskItem>(); // list not found -> no items
                }

                if (!string.IsNullOrWhiteSpace(payload.Title))
                {
                    var matches = allItems.Where(t => !string.IsNullOrWhiteSpace(t.Title) && t.Title.Contains(payload.Title, StringComparison.OrdinalIgnoreCase)).ToList();
                    if (matches.Count == 0)
                        return new ToolResult { Success = true, Output = "Keine passenden ToDos gefunden." };

                    if (payload.All == true)
                    {
                        foreach (var m in matches) await _repo.DeleteAsync(m.Id);
                        return new ToolResult { Success = true, Output = $"Gelöscht: {matches.Count} ToDo(s) mit Titel-Filter '{payload.Title}'." };
                    }
                    else
                    {
                        var first = matches.First();
                        await _repo.DeleteAsync(first.Id);
                        return new ToolResult { Success = true, Output = $"ToDo gelöscht: '{first.Title}' (ID: {first.Id})." };
                    }
                }

                return new ToolResult { Success = false, Output = "Bitte gib 'id' oder 'title' an (optional 'all'=true). Du kannst optional 'listName' angeben." };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Löschen von ToDos.");
                return new ToolResult { Success = false, Output = "Fehler beim Löschen von ToDos: " + ex.Message };
            }
        }

        private async Task<ToolResult> HandleGetTodosAsync(string input, CancellationToken cancellationToken)
        {
            try
            {
                var opts = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var payload = JsonSerializer.Deserialize<GetTodosRequest>(input ?? "{}", opts) ?? new GetTodosRequest();

                var userId = await GetCurrentUserIdAsync();
                if (!userId.HasValue)
                    return new ToolResult { Success = false, Output = "Aktueller Benutzer konnte nicht ermittelt werden." };

                var items = (await _repo.GetAllAsync()).Where(t => t.UserId == userId).ToList();

                if (!string.IsNullOrWhiteSpace(payload.ListId) && Guid.TryParse(payload.ListId, out var listGuid))
                {
                    items = items.Where(t => t.ListId == listGuid).ToList();
                }
                else if (!string.IsNullOrWhiteSpace(payload.ListName))
                {
                    var lid = await ResolveListIdAsync(null, payload.ListName, userId.Value);
                    if (lid.HasValue)
                        items = items.Where(t => t.ListId == lid).ToList();
                    else
                        items = new List<TaskItem>(); // no list -> no items
                }

                if (!string.IsNullOrWhiteSpace(payload.Status))
                {
                    items = items.Where(t => string.Equals(t.Status, payload.Status, StringComparison.OrdinalIgnoreCase)).ToList();
                }

                if (payload.UpcomingDays.HasValue)
                {
                    var now = DateTime.UtcNow.Date;
                    var to = now.AddDays(payload.UpcomingDays.Value);
                    // TaskItem.DueAt ist non-nullable -> direkt verwenden
                    items = items.Where(t => t.DueAt.Date >= now && t.DueAt.Date <= to).ToList();
                }

                if (items.Count == 0)
                {
                    return new ToolResult { Success = true, Output = "Keine ToDos gefunden." };
                }

                var lines = items.OrderBy(t => t.DueAt)
                    .Select(t => $"- [{(t.IsCompleted ? "x" : " ")}] {t.Title} (ID: {t.Id}) - Fällig: {t.DueAt:yyyy-MM-dd}")
                    .ToList();

                return new ToolResult
                {
                    Success = true,
                    Output = "ToDos:\n" + string.Join("\n", lines)
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Fehler beim Abrufen der ToDos.");
                return new ToolResult { Success = false, Output = "Fehler beim Abrufen der ToDos: " + ex.Message };
            }
        }

        private async Task<Guid?> GetCurrentUserIdAsync()
        {
            var currentUserIdText = await _authService.GetCurrentUserIdAsync();
            return Guid.TryParse(currentUserIdText, out var uid) ? uid : (Guid?)null;
        }

        private static Guid? TryParseGuid(string value)
        {
            return Guid.TryParse(value, out var g) ? g : (Guid?)null;
        }

        /// <summary>
        /// Versucht ListId zu verwenden, sonst ListName aufzulösen.
        /// Falls die Liste mit dem gegebenen Namen nicht existiert, wird sie automatisch angelegt.
        /// Rückgabewert: Id der gefundenen oder neu erstellten Liste oder null.
        /// </summary>
        private async Task<Guid?> ResolveListIdAsync(string listIdText, string listName, Guid userId)
        {
            if (!string.IsNullOrWhiteSpace(listIdText) && Guid.TryParse(listIdText, out var parsed)) return parsed;

            if (string.IsNullOrWhiteSpace(listName)) return null;

            var lists = (await _listRepo.GetAllAsync()).Where(l => l.UserId == userId).ToList();
            var normalized = listName.Trim();

            // exact match first
            var exact = lists.FirstOrDefault(l => string.Equals(l.Name?.Trim(), normalized, StringComparison.OrdinalIgnoreCase));
            if (exact != null) return exact.Id;

            // partial match
            var partial = lists.FirstOrDefault(l => !string.IsNullOrWhiteSpace(l.Name) && l.Name.Contains(normalized, StringComparison.OrdinalIgnoreCase));
            if (partial != null) return partial.Id;

            // wenn nicht gefunden: neue Liste anlegen (Name + userId)
            try
            {
                var newList = new TaskList
                {
                    Name = normalized,
                    UserId = userId
                };
                var created = await _listRepo.AddAsync(newList);
                return created?.Id;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Konnte Liste '{ListName}' nicht automatisch anlegen.", listName);
                return null;
            }
        }

        private class AddTodoRequest
        {
            public string Title { get; set; }
            public string Notes { get; set; }
            public string DueDate { get; set; }
            public string ListId { get; set; }
            public string ListName { get; set; }
            public string Priority { get; set; }
            public string Status { get; set; }
        }

        private class DeleteTodoRequest
        {
            public string Id { get; set; }
            public string Title { get; set; }
            public bool? All { get; set; }
            public string ListName { get; set; }
        }

        private class GetTodosRequest
        {
            public string ListId { get; set; }
            public string ListName { get; set; }
            public string Status { get; set; }
            public int? UpcomingDays { get; set; }
        }
    }
}