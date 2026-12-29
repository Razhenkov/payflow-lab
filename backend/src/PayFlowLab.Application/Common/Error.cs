namespace PayFlowLab.Application.Common;

public enum ErrorType
{
    Validation = 1,
    NotFound = 2,
    Conflict = 3,

    /// <summary>The request is well-formed but refers to something in a state that does not allow it (HTTP 422).</summary>
    Unprocessable = 4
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

    /// <summary>A well-formed request that cannot be processed, reported against one field.</summary>
    public static Error Unprocessable(string code, string field, string message) =>
        new(code, message, ErrorType.Unprocessable, new Dictionary<string, string[]> { [field] = [message] });
}
