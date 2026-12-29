namespace PayFlowLab.Domain.Merchants;

public enum MerchantStatus
{
    /// <summary>Can take part in new simulated transactions.</summary>
    Active = 1,

    /// <summary>New simulated transactions are refused; existing ones are unaffected.</summary>
    Suspended = 2
}
