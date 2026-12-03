namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure.Configuration;

/// <summary>
/// The labels of the calls, used in log lines and exception messages. A label names the call and nothing the caller
/// sent.
/// </summary>
internal static class UpCloudOperations
{
    /// <summary>
    /// <c>GET /1.3/server/{uuid}</c>.
    /// </summary>
    public const string GetServer = "get server";

    /// <summary>
    /// <c>GET /1.3/server</c>.
    /// </summary>
    public const string ListServers = "list servers";

    /// <summary>
    /// <c>GET /1.3/plan</c>.
    /// </summary>
    public const string ListPlans = "list plans";

    /// <summary>
    /// <c>GET /1.3/zone</c>.
    /// </summary>
    public const string ListZones = "list zones";

    /// <summary>
    /// <c>GET /1.3/storage/template</c>.
    /// </summary>
    public const string ListTemplates = "list templates";

    /// <summary>
    /// <c>GET /1.3/account</c>.
    /// </summary>
    public const string GetAccount = "get account";

    /// <summary>
    /// <c>POST /1.3/server</c>.
    /// </summary>
    public const string CreateServer = "create server";

    /// <summary>
    /// <c>POST /1.3/server/{uuid}/start</c>.
    /// </summary>
    public const string StartServer = "start server";

    /// <summary>
    /// <c>POST /1.3/server/{uuid}/stop</c>.
    /// </summary>
    public const string StopServer = "stop server";

    /// <summary>
    /// <c>POST /1.3/server/{uuid}/restart</c>.
    /// </summary>
    public const string RestartServer = "restart server";

    /// <summary>
    /// <c>PUT /1.3/server/{uuid}</c>.
    /// </summary>
    public const string ChangePlan = "change plan";

    /// <summary>
    /// <c>PUT /1.3/server/{uuid}</c> with the remote access members.
    /// </summary>
    public const string EnableRemoteAccess = "enable remote access";

    /// <summary>
    /// <c>POST /1.3/server/{uuid}/rebuild</c>.
    /// </summary>
    public const string RebuildServer = "rebuild server";

    /// <summary>
    /// <c>DELETE /1.3/server/{uuid}</c>.
    /// </summary>
    public const string DeleteServer = "delete server";
}
