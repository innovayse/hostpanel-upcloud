using System.Text.Json;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Infrastructure;

/// <summary>
/// One call to the API, described before it is sent.
/// </summary>
/// <param name="Method">The HTTP method.</param>
/// <param name="Operation">
/// The label of the call, one of <c>UpCloudOperations</c>, used in log lines and exception messages.
/// </param>
/// <param name="Path">The path below the root, with the version segment.</param>
/// <param name="Query">The query arguments in clear text.</param>
/// <param name="Body">The JSON text sent as the body, or <see langword="null"/> for none.</param>
internal sealed record UpCloudCall(
    HttpMethod Method,
    string Operation,
    string Path,
    IReadOnlyList<KeyValuePair<string, string>> Query,
    string? Body)
{
    /// <summary>
    /// Describes the call without its body, which may carry a password.
    /// </summary>
    /// <returns>The description.</returns>
    public override string ToString()
    {
        return $"UpCloudCall {{ Method = {Method}, Operation = {Operation}, Path = {Path} }}";
    }

    /// <summary>
    /// Describes a read.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root, with the version segment.</param>
    /// <param name="query">The query arguments.</param>
    /// <returns>The call.</returns>
    public static UpCloudCall Get(string operation, string path, IReadOnlyList<KeyValuePair<string, string>> query)
    {
        return new UpCloudCall(HttpMethod.Get, operation, path, query, null);
    }

    /// <summary>
    /// Describes a call that starts something and sends no body.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root, with the version segment.</param>
    /// <returns>The call.</returns>
    public static UpCloudCall Post(string operation, string path)
    {
        return new UpCloudCall(HttpMethod.Post, operation, path, [], null);
    }

    /// <summary>
    /// Describes a call that starts something and sends a body.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root, with the version segment.</param>
    /// <param name="body">The body.</param>
    /// <returns>The call.</returns>
    public static UpCloudCall Post<TBody>(string operation, string path, TBody body)
        where TBody : class
    {
        return new UpCloudCall(HttpMethod.Post, operation, path, [], Serialize(body));
    }

    /// <summary>
    /// Describes a call that changes members of something; UpCloud modifies a server with <c>PUT</c>.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root, with the version segment.</param>
    /// <param name="body">The body.</param>
    /// <returns>The call.</returns>
    public static UpCloudCall Put<TBody>(string operation, string path, TBody body)
        where TBody : class
    {
        return new UpCloudCall(HttpMethod.Put, operation, path, [], Serialize(body));
    }

    /// <summary>
    /// Describes a call that deletes something.
    /// </summary>
    /// <param name="operation">The label of the call.</param>
    /// <param name="path">The path below the root, with the version segment.</param>
    /// <param name="query">The query arguments.</param>
    /// <returns>The call.</returns>
    public static UpCloudCall Delete(string operation, string path, IReadOnlyList<KeyValuePair<string, string>> query)
    {
        return new UpCloudCall(HttpMethod.Delete, operation, path, query, null);
    }

    /// <summary>
    /// Writes a body as the JSON text the platform reads, by the type the caller names.
    /// </summary>
    /// <typeparam name="TBody">The Wire record that describes the body.</typeparam>
    /// <param name="body">The body.</param>
    /// <returns>The JSON text.</returns>
    private static string Serialize<TBody>(TBody body)
        where TBody : class
    {
        return JsonSerializer.Serialize(body, UpCloudJson.Options);
    }
}
