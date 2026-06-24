using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;
using AllesApp.Models;

namespace AllesApp.Services.Supabase
{
    public sealed class SupabaseRealtimeChatService : IAsyncDisposable
    {
        private readonly SupabaseSettings _settings;
        private readonly SupabaseAuthService _authService;

        private object? _client;
        private object? _realtimeClient;
        private object? _channel;

        private Guid _myUserId = Guid.Empty;
        private Guid _friendUserId = Guid.Empty;

        private const string ChatTable = "chat_messages";
        private const string ChatSchema = "public";
        private const string ChatTopic = "public:chat_messages";

        public event EventHandler<ChatMessage>? MessageReceived;

        public SupabaseRealtimeChatService(SupabaseSettings settings, SupabaseAuthService authService)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _authService = authService ?? throw new ArgumentNullException(nameof(authService));
        }

        public async Task InitializeAsync()
        {
            try
            {
                if (_client != null)
                    return;

                _client = CreateSupabaseClient();
                if (_client == null)
                    throw new InvalidOperationException("Supabase Realtime-Client konnte nicht erstellt werden.");

                await TryApplyStoredSessionAsync(_client);
                await InvokeIfExistsAsync(_client, "InitializeAsync");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[Initialize] {ex.GetType().FullName}: {ex.Message}");
                Debug.WriteLine(ex.StackTrace);
                throw;
            }
        }

        public async Task SubscribeAsync(Guid myUserId, Guid friendUserId)
        {
            _myUserId = myUserId;
            _friendUserId = friendUserId;

            await InitializeAsync();
            await UnsubscribeAsync();

            _realtimeClient = GetPropertyValue(_client!, new[] { "Realtime", "RealtimeClient" });
            if (_realtimeClient == null)
                throw new InvalidOperationException("Realtime-Client wurde nicht gefunden.");

            _channel = CreateChannel(_realtimeClient, ChatTopic);
            if (_channel == null)
                throw new InvalidOperationException("Realtime-Channel konnte nicht erstellt werden.");

            AttachPostgresChangeHandler(_channel, ChatSchema, ChatTable);

            try
            {
                Debug.WriteLine("Connecting realtime...");
                await InvokeIfExistsAsync(_realtimeClient, "ConnectAsync", "Connect");
                Debug.WriteLine("Realtime connect done.");

                Debug.WriteLine("Subscribing channel...");
                await InvokeIfExistsAsync(_channel!, "Subscribe", "SubscribeAsync");
                Debug.WriteLine("Channel subscribe done.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"MISSING METHOD: {ex.GetType().Name}: {ex.Message}");
                Debug.WriteLine(ex.StackTrace);
                throw;
            }

            Debug.WriteLine("Realtime-Chat-Subscription aktiv.");
        }

        public async Task UnsubscribeAsync()
        {
            try
            {
                if (_channel != null)
                {
                    await InvokeIfExistsAsync(_channel, "Unsubscribe", "UnsubscribeAsync", "Disconnect", "DisposeAsync");
                }
            }
            catch
            {
            }

            try
            {
                if (_realtimeClient != null)
                {
                    await InvokeIfExistsAsync(_realtimeClient, "Disconnect", "DisconnectAsync");
                }
            }
            catch
            {
            }

            _channel = null;
            _realtimeClient = null;
        }

        public async ValueTask DisposeAsync()
        {
            await UnsubscribeAsync();
        }

        private object? CreateSupabaseClient()
        {
            var clientType = typeof(global::Supabase.Client);
            var optionsType = Type.GetType("Supabase.SupabaseOptions, Supabase", throwOnError: false);

            try
            {
                return Activator.CreateInstance(clientType, _settings.Url, _settings.ApiKey);
            }
            catch
            {
            }

            try
            {
                object? options = null;

                if (optionsType != null)
                {
                    options = Activator.CreateInstance(optionsType);

                    var autoConnectProp = optionsType.GetProperty("AutoConnectRealtime", BindingFlags.Public | BindingFlags.Instance);
                    if (autoConnectProp != null && autoConnectProp.CanWrite && autoConnectProp.PropertyType == typeof(bool))
                    {
                        autoConnectProp.SetValue(options, true);
                    }
                }

                return Activator.CreateInstance(clientType, _settings.Url, _settings.ApiKey, options);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"CreateSupabaseClient failed: {ex.Message}");
                return null;
            }
        }

        private async Task TryApplyStoredSessionAsync(object client)
        {
            var session = await _authService.GetStoredSessionAsync();
            if (session == null)
                return;

            var accessToken = session.Value.AccessToken;
            var refreshToken = session.Value.RefreshToken;

            // 1) Auth setzen (bei dir klappt LoadSession ( ) offenbar)
            var authObj = GetPropertyValue(client, new[] { "Auth", "AuthApi", "GoTrue" });
            if (authObj == null)
                return;

            var methodNames = new[] { "SetSession", "SetAuth", "SetAuthToken", "LoadSession" };

            bool authApplied = false;

            foreach (var methodName in methodNames)
            {
                var methods = authObj.GetType()
                    .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .Where(m => string.Equals(m.Name, methodName, StringComparison.OrdinalIgnoreCase))
                    .ToList();

                foreach (var method in methods)
                {
                    try
                    {
                        var args = BuildArgumentsForSessionMethod(method, accessToken, refreshToken);
                        if (args == null)
                            continue;

                        Debug.WriteLine($"Trying Auth method: {method.Name} ({string.Join(", ", method.GetParameters().Select(p => p.ParameterType.Name))})");

                        var result = method.Invoke(authObj, args);
                        if (result is Task task)
                            await task;

                        authApplied = true;
                        Debug.WriteLine($"Auth applied via: {method.Name}");
                        break;
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine($"Auth method failed: {method.Name} -> {ex.GetType().Name}: {ex.Message}");
                        Debug.WriteLine(ex.StackTrace);
                    }
                }

                if (authApplied)
                    break;
            }

            if (!authApplied)
                Debug.WriteLine("Auth-Session konnte via Reflection nicht gesetzt werden.");

            // 2) Danach: Realtime explizit authentifizieren (oft nötig)
            try
            {
                // 2) Danach: Realtime explizit authentifizieren (DEAKTIVIERT)

                // In deinem Setup führt das Reflection-Setzen (z.B. SetAuth(string)) zu:

                // System.MissingMethodException. Daher lassen wir es weg.

                // Session wird bereits über LoadSession/Auth gesetzt.

                return;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Realtime auth setup failed: {ex.GetType().Name}: {ex.Message}");
            }
        }

        private static object?[]? BuildArgumentsForSessionMethod(MethodInfo method, string accessToken, string refreshToken)
        {
            var parameters = method.GetParameters();
            if (parameters.Length == 0)
                return Array.Empty<object?>();

            if (parameters.Length == 1)
            {
                var p = parameters[0];

                if (p.ParameterType == typeof(string))
                    return new object?[] { accessToken };

                if (p.ParameterType.IsInstanceOfType(accessToken))
                    return new object?[] { accessToken };
            }

            if (parameters.Length == 2)
            {
                if (parameters[0].ParameterType == typeof(string) && parameters[1].ParameterType == typeof(string))
                    return new object?[] { accessToken, refreshToken };
            }

            return null;
        }

        private object? CreateChannel(object realtimeClient, string topic)
        {
            var method = realtimeClient.GetType().GetMethod("Channel", new[] { typeof(string) });
            if (method == null)
                throw new InvalidOperationException("Methode Channel(string) wurde nicht gefunden.");

            try
            {
                var result = method.Invoke(realtimeClient, new object?[] { topic });
                Debug.WriteLine($"Channel-Ergebnis: {result?.GetType().FullName ?? "null"}");
                return result;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Channel(string) fehlgeschlagen: {ex}");
                throw;
            }
        }

        private void AttachPostgresChangeHandler(object channel, string schema, string table)
        {
            


            var method = channel.GetType()
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .FirstOrDefault(m =>
                    string.Equals(m.Name, "AddPostgresChangeHandler", StringComparison.OrdinalIgnoreCase) &&
                    m.GetParameters().Length == 2);

            if (method == null)
                throw new InvalidOperationException("AddPostgresChangeHandler(ListenType, PostgresChangesHandler) wurde nicht gefunden.");

            var parameters = method.GetParameters();
            var listenTypeArg = BuildListenTypeArgument(parameters[0].ParameterType);
            var callback = CreateCallbackDelegate(parameters[1].ParameterType);

            method.Invoke(channel, new object?[] { listenTypeArg, callback });
            Debug.WriteLine($"Realtime-Handler gesetzt über Methode: {method.Name}");

            Debug.WriteLine($"Attach handler: schema={schema} table={table}");
            Debug.WriteLine($"Using method: {method}");
            Debug.WriteLine($"ListenType param type: {parameters[0].ParameterType}");
            Debug.WriteLine($"Callback param type: {parameters[1].ParameterType}");

            Debug.WriteLine($"Built listenTypeArg type: {listenTypeArg?.GetType().FullName}");
            Debug.WriteLine($"Built callback delegate type: {callback?.GetType().FullName}");

        }

        private static object BuildListenTypeArgument(Type enumType)
        {
            if (!enumType.IsEnum)
                return GetDefault(enumType)!;

            var insertName = Enum.GetNames(enumType)
                .FirstOrDefault(n => string.Equals(n, "Insert", StringComparison.OrdinalIgnoreCase));

            if (insertName != null)
                return Enum.Parse(enumType, insertName, ignoreCase: true);

            return Enum.GetValues(enumType).Cast<object>().First();
        }

        private Delegate CreateCallbackDelegate(Type delegateType)
        {
            Debug.WriteLine("[RECEIVED] Postgres change callback fired");


            var invoke = delegateType.GetMethod("Invoke");
            if (invoke == null)
                throw new InvalidOperationException("Callback-Delegat hat keine Invoke-Methode.");

            var parameters = invoke.GetParameters()
                .Select(p => Expression.Parameter(p.ParameterType, p.Name))
                .ToArray();

            Debug.WriteLine("Callback Invoke params:");
            foreach (var p in invoke.GetParameters())
                Debug.WriteLine($"- {p.ParameterType.FullName}");

            Expression payloadExpression;

            if (parameters.Length == 0)
            {
                payloadExpression = Expression.Constant(null, typeof(object));
            }
            else
            {
                var payloadParam = parameters.FirstOrDefault(p =>
                    p.Type != typeof(System.Threading.CancellationToken) &&
                    !string.Equals(p.Name, "cancellationToken", StringComparison.OrdinalIgnoreCase) &&
                    !p.Type.Name.Contains("CancellationToken", StringComparison.OrdinalIgnoreCase)
                ) ?? parameters.Last();

                payloadExpression = Expression.Convert(payloadParam, typeof(object));
            }

            var handleMethod = typeof(SupabaseRealtimeChatService).GetMethod(nameof(HandleRealtimePayload), BindingFlags.Instance | BindingFlags.NonPublic)!;

            Expression body = Expression.Call(
                Expression.Constant(this),
                handleMethod,
                payloadExpression);

            if (invoke.ReturnType == typeof(void))
            {
                return Expression.Lambda(delegateType, body, parameters).Compile();
            }

            if (typeof(Task).IsAssignableFrom(invoke.ReturnType))
            {
                body = Expression.Block(body, Expression.Constant(Task.CompletedTask, typeof(Task)));
            }
            else
            {
                body = Expression.Block(body, Expression.Default(invoke.ReturnType));
            }

            return Expression.Lambda(delegateType, body, parameters).Compile();
        }

        private void HandleRealtimePayload(object? payload)
        {
            Debug.WriteLine($"Realtime payload erhalten: {payload?.GetType().FullName ?? "null"}");

            try
            {
                var message = TryExtractChatMessage(payload);
                if (message == null)
                {
                    Debug.WriteLine("Realtime payload konnte nicht in ChatMessage umgewandelt werden.");
                    return;
                }

                Debug.WriteLine($"Realtime message: {message.Id} {message.SenderId} -> {message.RecipientUserId}: {message.Text}");

                if (!IsCurrentConversation(message))
                    return;

                MessageReceived?.Invoke(this, message);
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Realtime payload handling failed: {ex.Message}");
            }
        }

        private bool IsCurrentConversation(ChatMessage msg)
        {
            return _myUserId != Guid.Empty
                && _friendUserId != Guid.Empty
                && (
                    (msg.SenderId == _myUserId && msg.RecipientUserId == _friendUserId) ||
                    (msg.SenderId == _friendUserId && msg.RecipientUserId == _myUserId)
                );
        }

        private static ChatMessage? TryExtractChatMessage(object? payload)
        {
            if (payload == null)
            {
                Debug.WriteLine("[TryExtractChatMessage] payload is null");
                return null;
            }

            Debug.WriteLine($"[TryExtractChatMessage] payloadType={payload.GetType().FullName}");

            try
            {
                Debug.WriteLine($"[TryExtractChatMessage] payloadJson={JsonSerializer.Serialize(payload)}");
            }
            catch { }

            if (payload is ChatMessage direct)
                return direct;

            var nested = GetPropertyValue(payload, new[] { "NewRecord", "Record", "New", "Data", "Payload", "Row", "Value" });
            if (nested != null && !ReferenceEquals(nested, payload))
            {
                var extracted = TryExtractChatMessage(nested);
                if (extracted != null)
                    return extracted;
            }

            var id = TryGetGuid(payload, "id", "Id");
            var senderId = TryGetGuid(payload, "sender_id", "senderId", "SenderId");
            var recipientId = TryGetGuid(payload, "recipient_user_id", "recipientUserId", "RecipientUserId");
            var text = TryGetString(payload, "text", "Text");
            var sentAt = TryGetDateTime(payload, "sent_at", "sentAt", "SentAt") ?? DateTime.UtcNow;

            if (senderId != Guid.Empty && recipientId != Guid.Empty && !string.IsNullOrWhiteSpace(text))
            {
                return new ChatMessage
                {
                    Id = id == Guid.Empty ? Guid.NewGuid() : id,
                    SenderId = senderId,
                    RecipientUserId = recipientId,
                    Text = text!,
                    SentAt = sentAt
                };
            }

            try
            {
                var json = JsonSerializer.Serialize(payload);
                var message = JsonSerializer.Deserialize<ChatMessage>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (message != null &&
                    message.SenderId != Guid.Empty &&
                    message.RecipientUserId != Guid.Empty &&
                    !string.IsNullOrWhiteSpace(message.Text))
                {
                    return message;
                }
            }
            catch
            {
            }

            return null;
        }

        private static Guid TryGetGuid(object obj, params string[] names)
        {
            var value = GetPropertyValue(obj, names);

            if (value is Guid g)
                return g;

            if (value is string s && Guid.TryParse(s, out var parsed))
                return parsed;

            if (value is JsonElement el)
            {
                if (el.ValueKind == JsonValueKind.String && Guid.TryParse(el.GetString(), out var elGuid))
                    return elGuid;
            }

            return Guid.Empty;
        }

        private static string? TryGetString(object obj, params string[] names)
        {
            var value = GetPropertyValue(obj, names);

            if (value is string s)
                return s;

            if (value is JsonElement el && el.ValueKind == JsonValueKind.String)
                return el.GetString();

            return value?.ToString();
        }

        private static DateTime? TryGetDateTime(object obj, params string[] names)
        {
            var value = GetPropertyValue(obj, names);

            if (value is DateTime dt)
                return dt;

            if (value is string s && DateTime.TryParse(s, out var parsed))
                return parsed;

            if (value is JsonElement el && el.ValueKind == JsonValueKind.String)
            {
                if (DateTime.TryParse(el.GetString(), out var parsed2))
                    return parsed2;
            }

            return null;
        }

        private static object? GetPropertyValue(object obj, IEnumerable<string> propertyNames)
        {
            var type = obj.GetType();

            foreach (var name in propertyNames)
            {
                var prop = type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (prop != null)
                {
                    var value = prop.GetValue(obj);
                    if (value != null) return value;
                }

                var field = type.GetField(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (field != null)
                {
                    var value = field.GetValue(obj);
                    if (value != null) return value;
                }
            }

            return null;
        }

        private static object? InvokeFirstMethod(object target, IEnumerable<string> methodNames, params object?[] args)
        {
            var type = target.GetType();

            foreach (var name in methodNames)
            {
                var method = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m =>
                        string.Equals(m.Name, name, StringComparison.OrdinalIgnoreCase) &&
                        m.GetParameters().Length == args.Length);

                if (method == null)
                    continue;

                try
                {
                    return method.Invoke(target, args);
                }
                catch
                {
                }
            }

            return null;
        }

        private static async Task InvokeIfExistsAsync(object target, params string[] methodNames)
        {
            var type = target.GetType();

            foreach (var methodName in methodNames)
            {
                var method = type.GetMethods(BindingFlags.Public | BindingFlags.Instance)
                    .FirstOrDefault(m =>
                        string.Equals(m.Name, methodName, StringComparison.OrdinalIgnoreCase) &&
                        m.GetParameters().Length == 0);

                if (method == null)
                    continue;

                try
                {
                    var result = method.Invoke(target, Array.Empty<object?>());
                    if (result is Task task)
                        await task;
                    return;
                }
                catch
                {
                }
            }
        }

        private static object? GetDefault(Type type)
        {
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }
}