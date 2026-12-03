using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json.Nodes;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Support;

/// <summary>
/// A small UpCloud API 1.3 written from its documentation: servers, plans, zones and templates kept in memory, with the
/// authentication and the error shape (<c>{"error": {"error_code", "error_message"}}</c>) the plugin depends on. The
/// bodies follow the examples of the documentation, with synthetic values. It records every request. A test can force
/// any answer through <see cref="Override"/>, make the platform unreachable with <see cref="Unreachable"/>, and refuse
/// creates with <see cref="CreateRefusal"/>. A change takes effect at once and is shown to the next
/// <see cref="ActionPolls"/> reads as the state from before it, which is how the plugin is made to wait.
/// </summary>
internal sealed class FakeUpCloud : HttpMessageHandler
{
    /// <summary>
    /// The API token the fake accepts; synthetic.
    /// </summary>
    public const string Token = "ucat_SAMPLE0123456789ABCDEFGHIJ";

    /// <summary>
    /// The sub account user name the fake accepts; synthetic.
    /// </summary>
    public const string Username = "api-sample";

    /// <summary>
    /// The sub account password the fake accepts; synthetic.
    /// </summary>
    public const string Password = "Sub-pass 4471";

    /// <summary>
    /// The root password the fake generates on a create; synthetic.
    /// </summary>
    public const string GeneratedPassword = "Gen7pass";

    /// <summary>
    /// The UUID of the native Debian template.
    /// </summary>
    public const string DebianTemplate = "01000000-0000-4000-8000-000020070100";

    /// <summary>
    /// The UUID of the cloud-init Ubuntu template.
    /// </summary>
    public const string UbuntuTemplate = "01000000-0000-4000-8000-000030240200";

    /// <summary>
    /// The path prefix of the API.
    /// </summary>
    private const string Prefix = "/1.3/";

    /// <summary>
    /// The plans of <c>GET /1.3/plan</c>: one listed twice and one without a disk, as the GPU plans of the documentation.
    /// </summary>
    private static readonly (string Name, int Cores, int Memory, int Storage, string? Tier)[] Plans =
    [
        ("1xCPU-2GB", 1, 2048, 50, "maxiops"),
        ("2xCPU-4GB", 2, 4096, 80, "maxiops"),
        ("1xCPU-1GB", 1, 1024, 25, "maxiops"),
        ("2xCPU-4GB", 2, 4096, 80, "maxiops"),
        ("GPU-8xCPU-64GB-1xL40S", 8, 65536, 0, null),
    ];

    /// <summary>
    /// The storages of <c>GET /1.3/storage/template</c>: two online templates, one template still being made, and one
    /// that is not a template.
    /// </summary>
    private static readonly (string Uuid, string Title, string Type, string State, string TemplateType)[] Templates =
    [
        (DebianTemplate, "Debian GNU/Linux 12 (Bookworm)", "template", "online", "native"),
        (UbuntuTemplate, "Ubuntu Server 24.04 LTS (Noble Numbat)", "template", "online", "cloud-init"),
        ("01000000-0000-4000-8000-000099990100", "Template in the making", "template", "maintenance", "native"),
        ("01000000-0000-4000-8000-000099990200", "A normal disk", "normal", "online", "native"),
    ];

    /// <summary>
    /// The zones of <c>GET /1.3/zone</c>.
    /// </summary>
    private static readonly string[] Zones = ["de-fra1", "fi-hel1", "us-nyc1"];

    /// <summary>
    /// The number the next server gets.
    /// </summary>
    private int _nextNumber = 1;

    /// <summary>
    /// Gets the servers by UUID.
    /// </summary>
    public Dictionary<Guid, FakeServer> Servers { get; } = [];

    /// <summary>
    /// Gets every request, in order.
    /// </summary>
    public List<RecordedRequest> Requests { get; } = [];

    /// <summary>
    /// Gets or sets how many reads show the state from before a change; zero shows the end state at once.
    /// </summary>
    public int ActionPolls { get; set; } = 1;

    /// <summary>
    /// Gets or sets a value indicating whether a stop is accepted but never carried out.
    /// </summary>
    public bool StopHangs { get; set; }

    /// <summary>
    /// Gets or sets the HTTP status and error code every create is refused with, or <see langword="null"/>.
    /// </summary>
    public (HttpStatusCode Status, string Code)? CreateRefusal { get; set; }

    /// <summary>
    /// Gets or sets the HTTP status and error code every rebuild is refused with, or <see langword="null"/>.
    /// </summary>
    public (HttpStatusCode Status, string Code)? RebuildRefusal { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the fake answers every request with a transport fault.
    /// </summary>
    public bool Unreachable { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether a create is carried out and its answer is lost on the way, as when a
    /// connection drops after the platform accepted the call.
    /// </summary>
    public bool LoseCreateAnswer { get; set; }

    /// <summary>
    /// Gets or sets a value indicating whether the fake ignores the label filter and lists every server.
    /// </summary>
    public bool IgnoreLabelFilter { get; set; }

    /// <summary>
    /// Gets or sets a function that may answer a request in place of the fake, or return <see langword="null"/>.
    /// </summary>
    public Func<RecordedRequest, HttpResponseMessage?>? Override { get; set; }

    /// <summary>
    /// Builds an error answer in the shape of the platform.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="code">The error code.</param>
    /// <param name="message">The message; a test puts caller text in it to prove the plugin never reads it.</param>
    /// <returns>The answer.</returns>
    public static HttpResponseMessage Error(HttpStatusCode status, string code, string message = "Synthetic message.")
    {
        return Json(status, new JsonObject
        {
            ["error"] = new JsonObject { ["error_code"] = code, ["error_message"] = message },
        });
    }

    /// <summary>
    /// Builds a JSON answer.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="body">The body.</param>
    /// <returns>The answer.</returns>
    public static HttpResponseMessage Json(HttpStatusCode status, JsonNode body)
    {
        return new HttpResponseMessage(status)
        {
            Content = new StringContent(body.ToJsonString(), Encoding.UTF8, "application/json"),
        };
    }

    /// <summary>
    /// Adds a server.
    /// </summary>
    /// <param name="hostname">The host name.</param>
    /// <param name="state">The state word.</param>
    /// <param name="serviceId">The service whose label the server carries, or <see langword="null"/> for none.</param>
    /// <returns>The server.</returns>
    public FakeServer AddServer(string hostname, string state = "started", int? serviceId = 42)
    {
        var number = _nextNumber++;
        var server = new FakeServer
        {
            Id = new Guid($"00798b85-efdc-41ca-8021-{number:D12}"),
            Hostname = hostname,
            State = state,
            Ipv4 = "192.0.2." + (number % 250 + 1).ToString(CultureInfo.InvariantCulture),
        };
        if (serviceId is { } id)
        {
            server.Labels.Add(new("hostpanel_service", id.ToString(CultureInfo.InvariantCulture)));
        }

        Servers[server.Id] = server;
        return server;
    }

    /// <summary>
    /// Counts the requests sent with a method to a path below <c>/1.3/</c>.
    /// </summary>
    /// <param name="method">The HTTP method.</param>
    /// <param name="path">The path below the version segment.</param>
    /// <returns>The count.</returns>
    public int Count(HttpMethod method, string path)
    {
        return Requests.Count(request => request.Method == method && request.Path == Prefix + path);
    }

    /// <summary>
    /// Finds a server by host name.
    /// </summary>
    /// <param name="hostname">The host name.</param>
    /// <returns>The server, or <see langword="null"/>.</returns>
    public FakeServer? Find(string hostname)
    {
        return Servers.Values.FirstOrDefault(server => server.Hostname == hostname);
    }

    /// <inheritdoc/>
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        var body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(ct);
        var uri = request.RequestUri ?? throw new InvalidOperationException("A request has no address.");
        var query = Query(uri.Query);
        var recorded = new RecordedRequest(
            request.Method,
            uri.Scheme,
            uri.Host,
            uri.Port,
            uri.AbsolutePath,
            uri.Query,
            query,
            body,
            request.Headers.Authorization?.ToString() ?? string.Empty);
        Requests.Add(recorded);
        if (Unreachable)
        {
            throw new HttpRequestException("Connection refused (api.upcloud.com:443)");
        }

        if (Override?.Invoke(recorded) is { } forced)
        {
            forced.RequestMessage ??= request;
            return forced;
        }

        if (!IsAuthorized(recorded.Authorization))
        {
            var unauthorized = Error(HttpStatusCode.Unauthorized, "AUTHENTICATION_FAILED");
            unauthorized.RequestMessage = request;
            return unauthorized;
        }

        var answer = Route(recorded);
        if (LoseCreateAnswer && recorded.Method == HttpMethod.Post && recorded.Path == Prefix + "server")
        {
            throw new HttpRequestException("Connection reset (api.upcloud.com:443)");
        }

        // A real transport tells which request an answer belongs to; the client checks the address it came from.
        answer.RequestMessage ??= request;
        return answer;
    }

    /// <summary>
    /// Reads the query of an address into names and values.
    /// </summary>
    /// <param name="text">The query, with or without its question mark.</param>
    /// <returns>The arguments; a repeated name keeps its last value.</returns>
    private static Dictionary<string, string> Query(string text)
    {
        var arguments = new Dictionary<string, string>();
        foreach (var pair in text.TrimStart('?').Split('&', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = pair.Split('=', 2);
            arguments[Uri.UnescapeDataString(parts[0])] = parts.Length > 1 ? Uri.UnescapeDataString(parts[1]) : string.Empty;
        }

        return arguments;
    }

    /// <summary>
    /// Tells whether an authorization header carries the token or the sub account.
    /// </summary>
    /// <param name="header">The header as sent.</param>
    /// <returns><see langword="true"/> for accepted credentials.</returns>
    private static bool IsAuthorized(string header)
    {
        var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes(Username + ":" + Password));
        return header == "Bearer " + Token || header == "Basic " + basic;
    }

    /// <summary>
    /// Answers a request by its method and path.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Route(RecordedRequest request)
    {
        var path = request.Path.StartsWith(Prefix, StringComparison.Ordinal) ? request.Path[Prefix.Length..] : request.Path;
        var segments = path.Split('/');
        return (request.Method.Method, segments) switch
        {
            ("GET", ["account"]) => Json(HttpStatusCode.OK, new JsonObject
            {
                ["account"] = new JsonObject { ["credits"] = 9972.2324, ["username"] = Username },
            }),
            ("GET", ["zone"]) => ListZones(),
            ("GET", ["plan"]) => ListPlans(),
            ("GET", ["storage", "template"]) => ListTemplates(),
            ("GET", ["server"]) => ListServers(request),
            ("POST", ["server"]) => Create(request),
            ("GET", ["server", var id]) => WithServer(id, server => Json(HttpStatusCode.OK, Envelope(server, true, null, true))),
            ("POST", ["server", var id, "start"]) => WithServer(id, Start),
            ("POST", ["server", var id, "stop"]) => WithServer(id, server => Stop(server, request)),
            ("POST", ["server", var id, "restart"]) => WithServer(id, Restart),
            ("POST", ["server", var id, "rebuild"]) => WithServer(id, server => Rebuild(server, request)),
            ("PUT", ["server", var id]) => WithServer(id, server => Modify(server, request)),
            ("DELETE", ["server", var id]) => WithServer(id, Delete),
            _ => Error(HttpStatusCode.NotFound, "RESOURCE_NOT_FOUND"),
        };
    }

    /// <summary>
    /// Runs a handler on the server a path names, or answers <c>SERVER_NOT_FOUND</c>.
    /// </summary>
    /// <param name="id">The UUID from the path.</param>
    /// <param name="handler">The handler.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage WithServer(string id, Func<FakeServer, HttpResponseMessage> handler)
    {
        return Guid.TryParse(id, out var uuid) && Servers.TryGetValue(uuid, out var server)
            ? handler(server)
            : Error(HttpStatusCode.NotFound, "SERVER_NOT_FOUND", "The server " + id + " does not exist.");
    }

    /// <summary>
    /// Answers <c>GET /1.3/zone</c>.
    /// </summary>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage ListZones()
    {
        var zones = new JsonArray();
        foreach (var zone in Zones)
        {
            zones.Add(new JsonObject { ["description"] = "Zone " + zone, ["id"] = zone, ["public"] = "yes" });
        }

        return Json(HttpStatusCode.OK, new JsonObject { ["zones"] = new JsonObject { ["zone"] = zones } });
    }

    /// <summary>
    /// Answers <c>GET /1.3/plan</c>.
    /// </summary>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage ListPlans()
    {
        var plans = new JsonArray();
        foreach (var plan in Plans)
        {
            plans.Add(new JsonObject
            {
                ["core_number"] = plan.Cores,
                ["memory_amount"] = plan.Memory,
                ["name"] = plan.Name,
                ["public_traffic_out"] = plan.Memory,
                ["storage_size"] = plan.Storage,
                ["storage_tier"] = plan.Tier,
            });
        }

        return Json(HttpStatusCode.OK, new JsonObject { ["plans"] = new JsonObject { ["plan"] = plans } });
    }

    /// <summary>
    /// Answers <c>GET /1.3/storage/template</c>.
    /// </summary>
    /// <returns>The answer.</returns>
    private static HttpResponseMessage ListTemplates()
    {
        var storages = new JsonArray();
        foreach (var template in Templates)
        {
            storages.Add(new JsonObject
            {
                ["access"] = "public",
                ["license"] = 0,
                ["size"] = 4,
                ["state"] = template.State,
                ["template_type"] = template.TemplateType,
                ["title"] = template.Title,
                ["type"] = template.Type,
                ["uuid"] = template.Uuid,
            });
        }

        return Json(HttpStatusCode.OK, new JsonObject { ["storages"] = new JsonObject { ["storage"] = storages } });
    }

    /// <summary>
    /// Answers <c>GET /1.3/server</c>, with the label filter or a page.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage ListServers(RecordedRequest request)
    {
        IEnumerable<FakeServer> listed = Servers.Values;
        if (request.Query.TryGetValue("label", out var label) && !IgnoreLabelFilter)
        {
            var parts = label.Split('=', 2);
            listed = listed.Where(server => server.Labels.Any(pair => pair.Key == parts[0] && pair.Value == parts[1]));
        }

        var offset = request.Query.TryGetValue("offset", out var o) ? int.Parse(o, CultureInfo.InvariantCulture) : 0;
        var limit = request.Query.TryGetValue("limit", out var l) ? int.Parse(l, CultureInfo.InvariantCulture) : 100;
        var page = new JsonArray();
        foreach (var server in listed.Skip(offset).Take(limit))
        {
            page.Add(Envelope(server, false, null, true)["server"]?.DeepClone());
        }

        return Json(HttpStatusCode.OK, new JsonObject { ["servers"] = new JsonObject { ["server"] = page } });
    }

    /// <summary>
    /// Answers <c>POST /1.3/server</c>: a server in <c>maintenance</c> with its addresses and the generated password.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Create(RecordedRequest request)
    {
        if (CreateRefusal is { } refusal)
        {
            return Error(refusal.Status, refusal.Code);
        }

        var asked = JsonNode.Parse(request.Body)?["server"] ?? throw new InvalidOperationException("No server.");
        var server = AddServer((string?)asked["hostname"] ?? string.Empty, "maintenance", null);
        server.Plan = (string?)asked["plan"] ?? string.Empty;
        server.Zone = (string?)asked["zone"] ?? string.Empty;
        foreach (var label in asked["labels"]?["label"]?.AsArray() ?? new JsonArray())
        {
            server.Labels.Add(new((string?)label?["key"] ?? string.Empty, (string?)label?["value"] ?? string.Empty));
        }

        // The server comes up after the next reads, as a created server leaves maintenance.
        server.PreviousState = "maintenance";
        server.State = "started";
        server.StaleReads = ActionPolls;
        var createsPassword = (string?)asked["login_user"]?["create_password"] != "no";
        var envelope = Envelope(server, true, createsPassword ? GeneratedPassword : null, false);
        envelope["server"]!["state"] = "maintenance";
        return Json(HttpStatusCode.Accepted, envelope);
    }

    /// <summary>
    /// Answers a start.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Start(FakeServer server)
    {
        if (server.State != "stopped")
        {
            return Error(HttpStatusCode.Conflict, "SERVER_STATE_ILLEGAL");
        }

        server.Change("started", server.Plan, ActionPolls);
        return Json(HttpStatusCode.OK, Envelope(server, true, null, false));
    }

    /// <summary>
    /// Answers a stop; the state the documentation shows in the answer is still <c>started</c>.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="request">The request.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Stop(FakeServer server, RecordedRequest request)
    {
        if (server.State != "started")
        {
            return Error(HttpStatusCode.Conflict, "SERVER_STATE_ILLEGAL");
        }

        server.Stops.Add((string?)JsonNode.Parse(request.Body)?["stop_server"]?["stop_type"] ?? string.Empty);
        if (!StopHangs)
        {
            server.Change("stopped", server.Plan, ActionPolls);
        }

        var envelope = Envelope(server, true, null, false);
        envelope["server"]!["state"] = "started";
        return Json(HttpStatusCode.OK, envelope);
    }

    /// <summary>
    /// Answers a restart.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Restart(FakeServer server)
    {
        return server.State != "started"
            ? Error(HttpStatusCode.Conflict, "SERVER_STATE_ILLEGAL")
            : Json(HttpStatusCode.OK, Envelope(server, true, null, false));
    }

    /// <summary>
    /// Answers a rebuild as the documentation describes it: a stopped server only, the detached disk replaced by a new
    /// one, <c>202</c> with the server in <c>maintenance</c>, and <c>stopped</c> again after the next reads.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="request">The request.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Rebuild(FakeServer server, RecordedRequest request)
    {
        if (RebuildRefusal is { } refusal)
        {
            return Error(refusal.Status, refusal.Code);
        }

        if (server.State != "stopped")
        {
            return Error(HttpStatusCode.Conflict, "SERVER_STATE_ILLEGAL");
        }

        var asked = JsonNode.Parse(request.Body)?["server_rebuild"];
        if (!Guid.TryParse((string?)asked?["detach_disk"], out var detach) || !server.DiskIds.Remove(detach))
        {
            return Error(HttpStatusCode.Conflict, "STORAGE_DETACH_REQUIRED");
        }

        server.DiskIds.Insert(0, new Guid($"02000000-0000-4000-8000-{server.Rebuilds.Count + 1:D12}"));
        server.Rebuilds.Add(request.Body);
        server.State = "maintenance";
        server.Change("stopped", server.Plan, ActionPolls);
        var envelope = Envelope(server, true, null, false);
        envelope["server"]!["state"] = "maintenance";
        return Json(HttpStatusCode.Accepted, envelope);
    }

    /// <summary>
    /// Answers a modify that names a plan.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="request">The request.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Modify(FakeServer server, RecordedRequest request)
    {
        var asked = JsonNode.Parse(request.Body)?["server"];
        if (asked?["remote_access_enabled"] is not null || asked?["remote_access_password"] is not null)
        {
            return ModifyRemoteAccess(server, asked);
        }

        var plan = (string?)asked?["plan"] ?? string.Empty;
        var known = Plans.FirstOrDefault(candidate => candidate.Name == plan);
        if (known.Name is null)
        {
            return Error(HttpStatusCode.BadRequest, "PLAN_INVALID");
        }

        server.Cores = known.Cores;
        server.MemoryMebibytes = known.Memory;
        server.Change(server.State, plan, ActionPolls);
        return Json(HttpStatusCode.Accepted, Envelope(server, true, null, false));
    }

    /// <summary>
    /// Answers a modify of the remote access: the password must be 8 characters of a-z, A-Z and 0-9, as documented.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="asked">The <c>server</c> member of the body.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage ModifyRemoteAccess(FakeServer server, JsonNode? asked)
    {
        var password = (string?)asked?["remote_access_password"];
        if (password is not null && !System.Text.RegularExpressions.Regex.IsMatch(password, "^[a-zA-Z0-9]{8}$"))
        {
            return Error(HttpStatusCode.BadRequest, "REMOTE_ACCESS_PASSWORD_INVALID");
        }

        server.RemoteAccessEnabled = (string?)asked?["remote_access_enabled"] == "yes" || server.RemoteAccessEnabled;
        server.RemoteAccessPassword = password ?? server.RemoteAccessPassword;
        return Json(HttpStatusCode.Accepted, Envelope(server, true, null, false));
    }

    /// <summary>
    /// Answers a delete, which needs a stopped server.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <returns>The answer.</returns>
    private HttpResponseMessage Delete(FakeServer server)
    {
        if (server.State != "stopped")
        {
            return Error(HttpStatusCode.Conflict, "SERVER_STATE_ILLEGAL");
        }

        Servers.Remove(server.Id);
        return new HttpResponseMessage(HttpStatusCode.NoContent);
    }

    /// <summary>
    /// Builds the body of a server as the documentation shows it: counts as text, labels, and for the details the
    /// addresses and the disks.
    /// </summary>
    /// <param name="server">The server.</param>
    /// <param name="details">Whether to add the addresses and the disks, as the details of one server have.</param>
    /// <param name="password">The generated password of a create answer, or <see langword="null"/>.</param>
    /// <param name="isRead">
    /// Whether the body answers a read, which counts against the stale reads; the answer of a change shows the server as
    /// it is now and counts nothing.
    /// </param>
    /// <returns>The body.</returns>
    private static JsonObject Envelope(FakeServer server, bool details, string? password, bool isRead)
    {
        var (state, plan) = isRead ? server.Read() : (server.State, server.Plan);
        var labels = new JsonArray();
        foreach (var label in server.Labels)
        {
            labels.Add(new JsonObject { ["key"] = label.Key, ["value"] = label.Value });
        }

        var body = new JsonObject
        {
            ["core_number"] = server.Cores.ToString(CultureInfo.InvariantCulture),
            ["hostname"] = server.Hostname,
            ["labels"] = new JsonObject { ["label"] = labels },
            ["license"] = 0,
            ["memory_amount"] = server.MemoryMebibytes.ToString(CultureInfo.InvariantCulture),
            ["plan"] = plan,
            ["state"] = state,
            ["tags"] = new JsonObject { ["tag"] = new JsonArray() },
            ["title"] = server.Hostname,
            ["uuid"] = server.Id.ToString("D"),
            ["zone"] = server.Zone,
        };
        if (details)
        {
            body["ip_addresses"] = new JsonObject
            {
                ["ip_address"] = new JsonArray
                {
                    new JsonObject { ["access"] = "utility", ["address"] = "10.0.0.10", ["family"] = "IPv4" },
                    new JsonObject { ["access"] = "public", ["address"] = server.Ipv4, ["family"] = "IPv4" },
                    new JsonObject { ["access"] = "public", ["address"] = server.Ipv6, ["family"] = "IPv6" },
                },
            };
            var disks = new JsonArray();
            for (var index = 0; index < server.DiskIds.Count; index++)
            {
                disks.Add(new JsonObject
                {
                    ["address"] = "virtio:" + index.ToString(CultureInfo.InvariantCulture),
                    ["storage"] = server.DiskIds[index].ToString("D"),
                    ["storage_size"] = index == 0 ? server.DiskGibibytes : 0,
                    ["storage_title"] = "Disk",
                    ["type"] = "disk",
                    ["boot_disk"] = "0",
                });
            }

            disks.Add(new JsonObject
            {
                ["address"] = "ide:0:0",
                ["storage"] = "01000000-0000-4000-8000-000000000002",
                ["storage_size"] = 1,
                ["storage_title"] = "Install media",
                ["type"] = "cdrom",
                ["boot_disk"] = "0",
            });
            body["storage_devices"] = new JsonObject { ["storage_device"] = disks };
        }

        if (password is not null)
        {
            body["password"] = password;
        }

        if (details)
        {
            body["remote_access_enabled"] = server.RemoteAccessEnabled ? "yes" : "no";
            body["remote_access_type"] = server.RemoteAccessType;
            body["remote_access_host"] = server.RemoteAccessHost;
            body["remote_access_port"] = server.RemoteAccessPort;
            body["remote_access_password"] = server.RemoteAccessPassword;
        }

        return new JsonObject { ["server"] = body };
    }
}
