using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace WinClose;

/// <summary>
/// Lokalny serwer HTTP zdalnego sterowania (LAN; używany też przez usługę Windows).
///
///   GET  /            → stan {name, port, actions}
///   POST /api/power   → wykonaj akcję: nagłówek X-WinClose-Token (lub Authorization: Bearer),
///                       body JSON { "action": "sleep|hibernate|logoff|shutdown" }
/// Odpowiedź jest wysyłana przed wykonaniem akcji (komputer może zniknąć z sieci).
/// </summary>
internal sealed class RemoteHost : IDisposable
{
    private readonly int _port;
    private readonly string _token;
    private readonly string _name;
    private HttpListener? _listener;
    private Thread? _thread;
    private volatile bool _running;

    public RemoteHost(int port, string token, string name)
    {
        _port = port;
        _token = token;
        _name = name;
    }

    public int Port => _port;

    /// <summary>Uruchamia nasłuchiwanie; próbuje prefiksów + → * → 127.0.0.1.</summary>
    public void Start()
    {
        var prefixes = new[]
        {
            $"http://+:{_port}/",
            $"http://*:{_port}/",
            $"http://127.0.0.1:{_port}/",
        };
        Exception? last = null;
        foreach (string prefix in prefixes)
        {
            var listener = new HttpListener();
            listener.Prefixes.Add(prefix);
            try
            {
                listener.Start();
                _listener = listener;
                break;
            }
            catch (Exception ex)
            {
                last = ex;
                try { listener.Close(); } catch { /* ignoruj */ }
            }
        }
        if (_listener is null) throw new InvalidOperationException($"Could not bind port {_port}.", last);

        _running = true;
        _thread = new Thread(Loop) { IsBackground = true, Name = "WinCloseRemoteHttp" };
        _thread.Start();
    }

    private void Loop()
    {
        while (_running && _listener is not null)
        {
            HttpListenerContext ctx;
            try { ctx = _listener.GetContext(); }
            catch { break; } // listener zamknięty (Stop)
            ThreadPool.QueueUserWorkItem(_ => Handle(ctx));
        }
    }

    private void Handle(HttpListenerContext ctx)
    {
        try
        {
            string path = ctx.Request.Url?.AbsolutePath ?? "/";
            string method = ctx.Request.HttpMethod;

            if (method == "GET" && (path == "/" || path == "/health" || path == "/api/status"))
            {
                WriteJson(ctx, 200, StatusJson());
                return;
            }

            if (method == "POST" && path == "/api/power")
            {
                HandlePower(ctx);
                return;
            }

            WriteJson(ctx, 404, new JsonObject { ["ok"] = false, ["error"] = "not found" });
        }
        catch (Exception ex)
        {
            try { WriteJson(ctx, 500, new JsonObject { ["ok"] = false, ["error"] = ex.Message }); } catch { /* klient zniknął */ }
        }
        finally
        {
            try { ctx.Response.Close(); } catch { /* ignoruj */ }
        }
    }

    private JsonObject StatusJson() => new()
    {
        ["app"] = "WinClose",
        ["ok"] = true,
        ["name"] = _name,
        ["port"] = _port,
        ["version"] = 1,
        ["actions"] = new JsonArray("sleep", "hibernate", "logoff", "shutdown"),
    };

    private void HandlePower(HttpListenerContext ctx)
    {
        string body = ReadBody(ctx.Request);
        string? actionText = null;
        string? bodyToken = null;
        try
        {
            using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                if (doc.RootElement.TryGetProperty("action", out var a) && a.ValueKind == JsonValueKind.String)
                    actionText = a.GetString();
                if (doc.RootElement.TryGetProperty("token", out var t) && t.ValueKind == JsonValueKind.String)
                    bodyToken = t.GetString();
            }
        }
        catch { /* niepoprawny JSON → actionText zostaje null */ }

        string? headerToken = ctx.Request.Headers["X-WinClose-Token"];
        if (string.IsNullOrEmpty(headerToken))
        {
            string? auth = ctx.Request.Headers["Authorization"];
            if (auth is not null && auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                headerToken = auth["Bearer ".Length..].Trim();
        }

        if (!RemoteConfig.TokenEquals(headerToken ?? bodyToken, _token))
        {
            WriteJson(ctx, 401, new JsonObject { ["ok"] = false, ["error"] = "unauthorized" });
            return;
        }

        if (!ShutdownService.TryParseRemoteAction(actionText, out var action))
        {
            WriteJson(ctx, 400, new JsonObject { ["ok"] = false, ["error"] = "unknown action" });
            return;
        }

        string name = ShutdownService.RemoteActionName(action);
        WriteJson(ctx, 200, new JsonObject { ["ok"] = true, ["action"] = name, ["name"] = _name });

        // Odpowiedź już wysłana – akcję wykonaj po krótkiej chwili (komputer może się wyłączyć).
        ThreadPool.QueueUserWorkItem(_ =>
        {
            Thread.Sleep(300);
            try { ShutdownService.ExecuteRemote(action); } catch { /* usługa zakończy się razem z systemem */ }
        });
    }

    private static string ReadBody(HttpListenerRequest request)
    {
        if (!request.HasEntityBody) return "";
        var buffer = new byte[8192];
        using var ms = new MemoryStream();
        int read;
        while (ms.Length < 8192 && (read = request.InputStream.Read(buffer, 0, buffer.Length)) > 0)
            ms.Write(buffer, 0, read);
        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static void WriteJson(HttpListenerContext ctx, int status, JsonNode node)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(node.ToJsonString());
        ctx.Response.StatusCode = status;
        ctx.Response.ContentType = "application/json; charset=utf-8";
        ctx.Response.ContentLength64 = bytes.Length;
        ctx.Response.Headers["Cache-Control"] = "no-store";
        ctx.Response.Headers["Access-Control-Allow-Origin"] = "*";
        ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
        ctx.Response.OutputStream.Flush();
    }

    public void Dispose()
    {
        _running = false;
        try { _listener?.Stop(); } catch { /* ignoruj */ }
        try { _listener?.Close(); } catch { /* ignoruj */ }
        _listener = null;
    }
}

/// <summary>
/// Relay w chmurze (Firebase/Firestore): odpytuje zaległe polecenia dla tego komputera
/// co sekundę i wykonuje je od razu. FCM nie może dostarczyć wiadomości do aplikacji
/// Windows (brak klienta FCM na desktopie), dlatego telefon pisze polecenie do Firestore,
/// a potwierdzenie wykonania wraca – dodatkowo Cloud Function wysyła je przez FCM do telefonu.
/// </summary>
internal sealed class FirebaseRelayPoller : IDisposable
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

    private readonly RelayConfig _cfg;
    private readonly string _token;
    private readonly CancellationTokenSource _cts = new();
    private Thread? _thread;

    // Identyfikator tego uruchomienia usługi: zmiana bootId = ponowne uruchomienie komputera/usługi.
    // Cloud Function na tej podstawie wysyła powiadomienie FCM „komputer uruchomiony” (per maszyna).
    private readonly string _bootId = Guid.NewGuid().ToString("N");
    private readonly string _startedAt = DateTime.UtcNow.ToString("o");

    public FirebaseRelayPoller(RelayConfig cfg, string token)
    {
        _cfg = cfg;
        _token = token;
    }

    public void Start()
    {
        _thread = new Thread(Loop) { IsBackground = true, Name = "WinCloseRemoteRelay" };
        _thread.Start();
    }

    private void Loop()
    {
        int backoffMs = 1000;
        var nextHeartbeat = DateTime.MinValue;
        while (!_cts.IsCancellationRequested)
        {
            try
            {
                PollOnce();
                backoffMs = 1000;
            }
            catch { backoffMs = Math.Min(backoffMs * 2, 15000); }

            if (DateTime.UtcNow >= nextHeartbeat)
            {
                SendHeartbeat();
                nextHeartbeat = DateTime.UtcNow.AddMinutes(1);
            }

            try { Task.Delay(backoffMs, _cts.Token).Wait(); } catch { break; }
        }
    }

    /// <summary>Heartbeat: zapisuje w relayu stan komputera (nazwa, bootId, startedAt, lastSeen).</summary>
    private void SendHeartbeat()
    {
        try
        {
            var fields = new JsonObject
            {
                ["computerName"] = Str(RemoteConfig.ComputerName),
                ["bootId"] = Str(_bootId),
                ["startedAt"] = Str(_startedAt),
                ["lastSeen"] = Str(DateTime.UtcNow.ToString("o")),
                ["serviceName"] = Str(RemoteConfig.ServiceName),
            };
            PatchDocument("computers", _cfg.ComputerId, fields,
                ["computerName", "bootId", "startedAt", "lastSeen", "serviceName"]);
        }
        catch { /* kolejna minuta ponowi próbę */ }
    }

    private static JsonObject Str(string value) => new() { ["stringValue"] = value };

    private string BaseUrl =>
        $"https://firestore.googleapis.com/v1/projects/{Uri.EscapeDataString(_cfg.ProjectId)}/databases/(default)/documents";

    private string WithKey(string url) => $"{url}?key={Uri.EscapeDataString(_cfg.ApiKey)}";

    private static JsonObject FieldFilter(string fieldPath, string value) => new()
    {
        ["fieldFilter"] = new JsonObject
        {
            ["field"] = new JsonObject { ["fieldPath"] = fieldPath },
            ["op"] = "EQUAL",
            ["value"] = new JsonObject { ["stringValue"] = value },
        },
    };

    private void PollOnce()
    {
        // Tylko status=pending: odpytujemy co sekundę, więc zapytanie musi zwracać
        // wyłącznie zaległe polecenia (wymaga indeksu złożonego z firestore.indexes.json),
        // inaczej każde odczytanie historii poleceń zużywałoby darmowy limit odczytów.
        var query = new JsonObject
        {
            ["structuredQuery"] = new JsonObject
            {
                ["from"] = new JsonArray(new JsonObject { ["collectionId"] = "commands" }),
                ["where"] = new JsonObject
                {
                    ["compositeFilter"] = new JsonObject
                    {
                        ["op"] = "AND",
                        ["filters"] = new JsonArray(
                            FieldFilter("computerId", _cfg.ComputerId),
                            FieldFilter("status", "pending")),
                    },
                },
                ["orderBy"] = new JsonArray(new JsonObject
                {
                    ["field"] = new JsonObject { ["fieldPath"] = "createdAt" },
                    ["direction"] = "ASCENDING",
                }),
                ["limit"] = 20,
            },
        };

        using var content = new StringContent(query.ToJsonString(), Encoding.UTF8, "application/json");
        using var response = Http.PostAsync(WithKey($"{BaseUrl}:runQuery"), content, _cts.Token).GetAwaiter().GetResult();
        if (!response.IsSuccessStatusCode) return;
        string json = response.Content.ReadAsStringAsync(_cts.Token).GetAwaiter().GetResult();

        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Array) return;

        var pending = new List<(string Id, JsonElement Fields, string CreatedAt)>();
        foreach (var item in doc.RootElement.EnumerateArray())
        {
            if (!item.TryGetProperty("document", out var d)) continue;
            string? name = d.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String ? n.GetString() : null;
            if (string.IsNullOrEmpty(name)) continue;
            string id = name[(name.LastIndexOf('/') + 1)..];
            if (!d.TryGetProperty("fields", out var fields) || fields.ValueKind != JsonValueKind.Object) continue;
            if (FieldString(fields, "status") != "pending") continue;
            pending.Add((id, fields.Clone(), FieldString(fields, "createdAt") ?? ""));
        }

        foreach (var cmd in pending.OrderBy(c => c.CreatedAt, StringComparer.Ordinal))
            ExecuteCommand(cmd.Id, cmd.Fields);
    }

    private void ExecuteCommand(string id, JsonElement fields)
    {
        string? actionText = FieldString(fields, "action");
        string? nonce = FieldString(fields, "nonce");
        string? verifier = FieldString(fields, "verifier");

        // Dokument relay zawiera nonce + SHA-256(token:nonce), nigdy sam token.
        bool authentic = nonce is not null && verifier is not null &&
                         RemoteConfig.TokenEquals(verifier, RemoteConfig.CommandVerifier(_token, nonce));
        if (!authentic ||
            !ShutdownService.TryParseRemoteAction(actionText, out var action))
        {
            Patch(id, "failed", "unauthorized or unknown action");
            return;
        }

        // Najpierw "executing" – przy uśpieniu/hibernacji/zamknięciu odpowiedź może wrócić
        // dopiero po wybudzeniu; status != pending zapobiega ponownemu wykonaniu.
        Patch(id, "executing", null);

        string? error;
        try { (_, error) = ShutdownService.ExecuteRemote(action); }
        catch (Exception ex) { error = ex.Message; }

        if (error is null)
            Patch(id, "done", null);
        else
            Patch(id, "failed", error);
    }

    private void Patch(string id, string status, string? error)
    {
        var fields = new JsonObject
        {
            ["status"] = new JsonObject { ["stringValue"] = status },
        };
        var masks = new List<string> { "status" };
        if (error is not null)
        {
            fields["error"] = new JsonObject { ["stringValue"] = error };
            masks.Add("error");
        }
        PatchDocument("commands", id, fields, masks);
    }

    private void PatchDocument(string collection, string id, JsonObject fields, IReadOnlyList<string> masks)
    {
        try
        {
            var payload = new JsonObject { ["fields"] = fields };
            var query = new List<string> { $"key={Uri.EscapeDataString(_cfg.ApiKey)}" };
            foreach (string mask in masks)
                query.Add($"updateMask.fieldPaths={Uri.EscapeDataString(mask)}");
            string url = $"{BaseUrl}/{Uri.EscapeDataString(collection)}/{Uri.EscapeDataString(id)}?{string.Join("&", query)}";
            using var content = new StringContent(payload.ToJsonString(), Encoding.UTF8, "application/json");
            var request = new HttpRequestMessage(HttpMethod.Patch, url) { Content = content };
            using var response = Http.Send(request, _cts.Token);
        }
        catch { /* kolejna iteracja ponowi odczyt; błąd przekazujemy cicho */ }
    }

    private static string? FieldString(JsonElement fields, string name)
    {
        if (fields.TryGetProperty(name, out var f) && f.ValueKind == JsonValueKind.Object &&
            f.TryGetProperty("stringValue", out var v) && v.ValueKind == JsonValueKind.String)
            return v.GetString();
        return null;
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }
}
