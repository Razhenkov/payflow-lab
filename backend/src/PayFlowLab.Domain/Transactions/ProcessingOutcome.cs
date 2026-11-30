namespace PayFlowLab.Domain.Transactions;

/// <summary>
/// Technical outcome of processing, independent of the business status.
/// </summary>
public enum ProcessingOutcome
{
    /// <summary>Processing has not finished yet.</summary>
    NotProcessed = 1,

    /// <summary>The acquirer returned a response (approval or decline).</summary>
    Completed = 2,

    /// <summary>The acquirer could not be reached or the exchange failed.</summary>
    CommunicationError = 3,

    /// <summary>The acquirer did not respond within the configured timeout.</summary>
    Timeout = 4
}
