using System.Net;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;

/// <summary>
/// An answer or a state of UpCloud that leaves the outcome of an operation unknown. The host treats the operation as
/// unfinished and retries it. The message names the operation, the HTTP status and a short problem, and nothing else: no
/// response body, no address, no credential and no name. It never carries an inner exception, because the message of a
/// transport fault holds the host and the port.
/// </summary>
public sealed class UpCloudApiException : Exception
{
    /// <summary>
    /// Initializes the exception for a problem that has no single call or HTTP status.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="problem">What was wrong, in words that carry no platform text and no caller value.</param>
    public UpCloudApiException(UpCloudApiFailureKind kind, string problem)
        : base($"UpCloud: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Initializes the exception for a problem with one call that has no single HTTP status.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call, for example <c>get server</c>.</param>
    /// <param name="problem">What was wrong, in words that carry no platform text and no caller value.</param>
    public UpCloudApiException(UpCloudApiFailureKind kind, string operation, string problem)
        : base($"UpCloud {operation}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Initializes the exception for an answer of the platform.
    /// </summary>
    /// <param name="kind">Why the outcome is unknown.</param>
    /// <param name="operation">The label of the call, for example <c>get server</c>.</param>
    /// <param name="httpStatus">The HTTP status the platform answered.</param>
    /// <param name="problem">What was wrong, in words that carry no platform text and no caller value.</param>
    public UpCloudApiException(
        UpCloudApiFailureKind kind,
        string operation,
        HttpStatusCode httpStatus,
        string problem)
        : base($"UpCloud {operation} failed with HTTP {(int)httpStatus}: {problem}.")
    {
        Kind = kind;
    }

    /// <summary>
    /// Gets why the outcome is unknown.
    /// </summary>
    public UpCloudApiFailureKind Kind { get; }
}
