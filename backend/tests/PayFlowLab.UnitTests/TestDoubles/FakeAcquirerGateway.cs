using PayFlowLab.Application.Transactions.Abstractions;

namespace PayFlowLab.UnitTests.TestDoubles;

/// <summary>
/// Gateway whose behaviour is set per test. Records every call.
/// </summary>
internal sealed class FakeAcquirerGateway : IAcquirerGateway
{
    private readonly TaskCompletionSource _called = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _callCount;

    public Func<AuthorizationRequest, CancellationToken, Task<AuthorizationResponse>> Behavior { get; set; } =
        (_, _) => Task.FromResult(Approve());

    public int CallCount => _callCount;

    public AuthorizationRequest? LastRequest { get; private set; }

    /// <summary>Completes when the gateway is first called.</summary>
    public Task Called => _called.Task;

    public Task<AuthorizationResponse> AuthorizeAsync(AuthorizationRequest request, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _callCount);
        LastRequest = request;
        _called.TrySetResult();
        return Behavior(request, cancellationToken);
    }

    public static AuthorizationResponse Approve() => new(true, "00", "Approved (simulated)", "ABC123");

    public static AuthorizationResponse Decline() => new(false, "51", "Insufficient funds (simulated)", null);

    /// <summary>Never responds; completes only when cancelled.</summary>
    public static async Task<AuthorizationResponse> Hang(AuthorizationRequest _, CancellationToken ct)
    {
        await Task.Delay(Timeout.Infinite, ct);
        throw new InvalidOperationException("Unreachable.");
    }
}
