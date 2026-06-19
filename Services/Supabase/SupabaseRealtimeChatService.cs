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
            if (_client != null)
                return;

            _client = CreateSupabaseClient();
            if (_client == null)
                throw new InvalidOperationException("Supabase Realtime-Client konnte nicht erstellt werden.");

            await TryApplyStoredSessionAsync(_client);
            await InvokeIfExistsAsync(_client, "InitializeAsync");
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

            AttachInsertHandler(_channel, ChatSchema, ChatTable);

            await InvokeIfExistsAsync(_channel, "Subscribe", "Connect", "SubscribeAsync");
            Debug.WriteLine("Realtime-Chat-Subscription aktiv.");
        }

        public async Task UnsubscribeAsync()
        {
            if (_channel == null)
                return;

            try
            {
                await InvokeIfExistsAsync(_channel, "Unsubscribe", "UnsubscribeAsync", "Disconnect", "DisposeAsync");
            }
            catch
            {
                // ignore
            }
            finally
            {
                _channel = null;
            }
        }

        public async ValueTask DisposeAsync()
        {
            await UnsubscribeAsync();
        }

        private object? CreateSupabaseClient()
        {
            var clientType = typeof(global::Supabase.Client);
            var optionsType = Type.GetType("Supabase.SupabaseOptions, Supabase", throwOnError: false);

            // 1) Versuch: ctor(string url, string apiKey)
            try
            {
                return Activator.CreateInstance(clientType, _settings.Url, _settings.ApiKey);
            }
            catch
            {
            }

            // 2) Versuch: ctor(string url, string apiKey, options)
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

            var authObj = GetPropertyValue(client, new[] { "Auth", "AuthApi", "GoTrue" });
            if (authObj == null)
                return;

            var accessToken = session.Value.AccessToken;
            var refreshToken = session.Value.RefreshToken;

            // verschiedene API-Namen probeweise
            var methodNames = new[]
            {
                "SetSession",
                "SetAuth",
                "SetAuthToken",
                "LoadSession"
            };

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

                        var result = method.Invoke(authObj, args);
                        if (result is Task task)
                            await task;

                        return;
                    }
                    catch
                    {
                        // nächste Methode probieren
                    }
                }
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

        private object? GetRealtimeClient()
        {
            if (_client == null)
                return null;

            return GetPropertyValue(_client, new[] { "Realtime", "RealtimeClient" });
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

        private void AttachInsertHandler(object channel, string schema, string table)
        {
            var methods = channel.GetType()
                .GetMethods(BindingFlags.Public | BindingFlags.Instance)
                .Where(m =>
                    m.Name.Contains("Insert", StringComparison.OrdinalIgnoreCase) ||
                    m.Name.Contains("Postgres", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (methods.Count == 0)
                throw new InvalidOperationException("Keine passende Insert-/Postgres-Methode auf dem Realtime-Channel gefunden.");

            foreach (var method in methods)
            {
                try
                {
                    var callbackParam = method.GetParameters()
                        .FirstOrDefault(p => typeof(Delegate).IsAssignableFrom(p.ParameterType) || p.ParameterType.IsSubclassOf(typeof(MulticastDelegate)));

                    if (callbackParam == null)
                        continue;

                    var callback = CreateCallbackDelegate(callbackParam.ParameterType);
                    var args = BuildInvocationArguments(method, callback, schema, table);
                    if (args == null)
                        continue;

                    method.Invoke(channel, args);
                    Debug.WriteLine($"Realtime-Handler gesetzt über Methode: {method.Name}");
                    return;
                }
                catch
                {
                    // nächste Methode probieren
                }
            }

            throw new InvalidOperationException("Keine passende Realtime-Insert-Methode konnte gebunden werden.");
        }

        private Delegate CreateCallbackDelegate(Type delegateType)
        {
            var invoke = delegateType.GetMethod("Invoke");
            if (invoke == null)
                throw new InvalidOperationException("Callback-Delegat hat keine Invoke-Methode.");

            var parameters = invoke.GetParameters()
                .Select(p => Expression.Parameter(p.ParameterType, p.Name))
                .ToArray();

            Expression payloadExpression;

            if (parameters.Length == 0)
            {
                payloadExpression = Expression.Constant(null, typeof(object));
            }
            else
            {
                var payloadParam = parameters[parameters.Length - 1];
                payloadExpression = Expression.Convert(payloadParam, typeof(object));
            }

            Expression body = Expression.Call(
                Expression.Constant(this),
                typeof(SupabaseRealtimeChatService).GetMethod(nameof(HandleRealtimePayload), BindingFlags.Instance | BindingFlags.NonPublic)!,
                payloadExpression);

            if (invoke.ReturnType != typeof(void))
            {
                body = Expression.Block(body, Expression.Default(invoke.ReturnType));
            }

            return Expression.Lambda(delegateType, body, parameters).Compile();
        }

        private void HandleRealtimePayload(object? payload)
        {
            try
            {
                var message = TryExtractChatMessage(payload);
                if (message == null)
                    return;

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
                return null;

            if (payload is ChatMessage direct)
                return direct;

            var candidate = GetPropertyValue(payload, new[] { "NewRecord", "Record", "New", "Data", "Payload" });
            if (candidate != null && !ReferenceEquals(candidate, payload))
            {
                var nested = TryExtractChatMessage(candidate);
                if (nested != null)
                    return nested;
            }

            try
            {
                var json = JsonSerializer.Serialize(payload);
                return JsonSerializer.Deserialize<ChatMessage>(json, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });
            }
            catch
            {
                return null;
            }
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
                    if (value != null)
                        return value;
                }
            }

            return null;
        }

        private object?[]? BuildInvocationArguments(MethodInfo method, Delegate callback, string schema, string table)
        {
            var parameters = method.GetParameters();
            var args = new object?[parameters.Length];

            for (var i = 0; i < parameters.Length; i++)
            {
                var p = parameters[i];
                var name = p.Name?.ToLowerInvariant() ?? string.Empty;

                if (typeof(Delegate).IsAssignableFrom(p.ParameterType) || p.ParameterType.IsSubclassOf(typeof(MulticastDelegate)))
                {
                    args[i] = callback;
                    continue;
                }

                if (p.ParameterType == typeof(string))
                {
                    if (name.Contains("schema"))
                        args[i] = schema;
                    else if (name.Contains("table"))
                        args[i] = table;
                    else if (name.Contains("topic") || name.Contains("channel") || name.Contains("name"))
                        args[i] = ChatTopic;
                    else
                        args[i] = i == 0 ? ChatTopic : table;

                    continue;
                }

                if (p.ParameterType.IsEnum)
                {
                    // für Methoden, die evtl. ein Event/Operation-Enum erwarten
                    var enumValue = Enum.GetValues(p.ParameterType).Cast<object?>().FirstOrDefault();
                    if (enumValue != null)
                    {
                        args[i] = enumValue;
                        continue;
                    }
                }

                if (!p.ParameterType.IsValueType)
                {
                    var instance = Activator.CreateInstance(p.ParameterType);
                    if (instance != null)
                    {
                        TrySetKnownProperties(instance, schema, table);
                        args[i] = instance;
                        continue;
                    }
                }

                args[i] = p.HasDefaultValue ? p.DefaultValue : GetDefault(p.ParameterType);
            }

            return args;
        }

        private static void TrySetKnownProperties(object instance, string schema, string table)
        {
            var type = instance.GetType();

            foreach (var propName in new[] { "Schema", "SchemaName" })
            {
                var prop = type.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (prop != null && prop.CanWrite && prop.PropertyType == typeof(string))
                    prop.SetValue(instance, schema);
            }

            foreach (var propName in new[] { "Table", "TableName", "Relation", "Channel", "Topic" })
            {
                var prop = type.GetProperty(propName, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);
                if (prop != null && prop.CanWrite && prop.PropertyType == typeof(string))
                {
                    prop.SetValue(instance, table);
                }
            }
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
                    // nächste Methode probieren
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
                    // nächste Methode probieren
                }
            }
        }

        private static object? GetDefault(Type type)
        {
            return type.IsValueType ? Activator.CreateInstance(type) : null;
        }
    }
}