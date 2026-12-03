using System.Net;
using Hostpanel.Sdk.Plugins.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Enums;
using Innovayse.Hostpanel.Plugins.UpCloud.Domain.Exceptions;

namespace Innovayse.Hostpanel.Plugins.UpCloud.Tests.Domain;

/// <summary>
/// The classification of error answers: by the HTTP status and the error code alone.
/// </summary>
public sealed class UpCloudErrorsTests
{
    /// <summary>
    /// The clear refusals of the documentation map to their failure.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="code">The error code.</param>
    /// <param name="expected">The failure expected.</param>
    [Theory]
    [InlineData(HttpStatusCode.NotFound, "SERVER_NOT_FOUND", UpCloudFailure.NotFound)]
    [InlineData(HttpStatusCode.NotFound, "STORAGE_NOT_FOUND", UpCloudFailure.NotFound)]
    [InlineData(HttpStatusCode.Unauthorized, "AUTHENTICATION_FAILED", UpCloudFailure.AccessDenied)]
    [InlineData(HttpStatusCode.Forbidden, "SERVER_FORBIDDEN", UpCloudFailure.AccessDenied)]
    [InlineData(HttpStatusCode.Forbidden, "SERVER_CORE_LIMIT_REACHED", UpCloudFailure.LimitReached)]
    [InlineData(HttpStatusCode.Forbidden, "SERVER_MEMORY_LIMIT_REACHED", UpCloudFailure.LimitReached)]
    [InlineData(HttpStatusCode.PaymentRequired, "INSUFFICIENT_CREDITS", UpCloudFailure.LimitReached)]
    public void Classify_ADocumentedRefusal_IsAFailure(HttpStatusCode status, string code, UpCloudFailure expected)
    {
        Assert.Equal(expected, UpCloudErrors.Classify(status, code));
    }

    /// <summary>
    /// An answer without a well formed code, a state conflict, a bad request, a rate limit or a server error is not a
    /// refusal: the caller throws.
    /// </summary>
    /// <param name="status">The HTTP status.</param>
    /// <param name="code">The error code, or <see langword="null"/>.</param>
    [Theory]
    [InlineData(HttpStatusCode.NotFound, null)]
    [InlineData(HttpStatusCode.NotFound, "server not found")]
    [InlineData(HttpStatusCode.NotFound, "RESOURCE_MISSING")]
    [InlineData(HttpStatusCode.Conflict, "SERVER_STATE_ILLEGAL")]
    [InlineData(HttpStatusCode.BadRequest, "SERVER_INVALID")]
    [InlineData(HttpStatusCode.TooManyRequests, "TOO_MANY_REQUESTS")]
    [InlineData(HttpStatusCode.InternalServerError, "INTERNAL_ERROR")]
    [InlineData(HttpStatusCode.Forbidden, "SOMETHING_ELSE")]
    public void Classify_AnythingElse_IsNotAFailure(HttpStatusCode status, string? code)
    {
        Assert.Null(UpCloudErrors.Classify(status, code));
    }

    /// <summary>
    /// The refusals the host shows map to their reason, and the outcomes of their own are never shown as a refusal.
    /// </summary>
    [Fact]
    public void ToRefusal_MapsRefusalsAndThrowsForTheRest()
    {
        Assert.Equal(PanelRefusalReason.AccessDenied, UpCloudErrors.ToRefusal(UpCloudFailure.AccessDenied));
        Assert.Equal(PanelRefusalReason.LimitReached, UpCloudErrors.ToRefusal(UpCloudFailure.LimitReached));
        Assert.Throws<UpCloudApiException>(() => UpCloudErrors.ToRefusal(UpCloudFailure.NotFound));
        Assert.Throws<UpCloudApiException>(() => UpCloudErrors.ToRefusal(UpCloudFailure.Unfinished));
    }

    /// <summary>
    /// The kind of an unknown outcome follows the HTTP status.
    /// </summary>
    [Fact]
    public void KindOf_FollowsTheStatus()
    {
        Assert.Equal(UpCloudApiFailureKind.RateLimited, UpCloudErrors.KindOf(HttpStatusCode.TooManyRequests));
        Assert.Equal(UpCloudApiFailureKind.Unsettled, UpCloudErrors.KindOf(HttpStatusCode.Conflict));
        Assert.Equal(UpCloudApiFailureKind.ServerError, UpCloudErrors.KindOf(HttpStatusCode.BadGateway));
        Assert.Equal(UpCloudApiFailureKind.Unexpected, UpCloudErrors.KindOf(HttpStatusCode.BadRequest));
    }
}
