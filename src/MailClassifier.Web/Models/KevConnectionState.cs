namespace MailClassifier.Web.Models;

/// <summary>
/// What the user interface currently knows about the reachability of the Kev server.
/// The state is only ever derived from a real GET /v1/models call.
/// </summary>
public enum KevConnectionState
{
    /// <summary>No check has been performed yet in this session.</summary>
    Unknown,

    /// <summary>A check is in flight.</summary>
    Checking,

    /// <summary>The last check reached the server.</summary>
    Connected,

    /// <summary>The last check failed.</summary>
    Disconnected,
}
