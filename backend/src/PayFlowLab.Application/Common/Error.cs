namespace PayFlowLab.Application.Common;

public enum ErrorType
{
    Validation = 1,
    NotFound = 2,
    Conflict = 3
}

/// <summary>
/// An expected, business-level failure returned from a use case.
/// </summary>
public sealed record Error(
    string Code,
    string Message,
    ErrorType Type,
    IReadOnlyDictionary<string, string[]>? FieldErrors = null)
{
    public static Error Validation(IReadOnlyDictionary<string, string[]> fieldErrors) =>
        new("validation_failed", "One or more validation errors occurred.", ErrorType.Validation, fieldErrors);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);
}
