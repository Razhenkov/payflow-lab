using PayFlowLab.Application.Common;

namespace PayFlowLab.Api.Extensions;

public static class ErrorResultExtensions
{
    /// <summary>
    /// Maps an application <see cref="Error"/> to an RFC 7807 Problem Details response.
    /// </summary>
    public static IResult ToProblemResult(this Error error) => error.Type switch
    {
        ErrorType.Validation => Results.ValidationProblem(
            error.FieldErrors?.ToDictionary() ?? [],
            title: error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code }),

        ErrorType.NotFound => Problem(StatusCodes.Status404NotFound, "Resource not found.", error),
        ErrorType.Conflict => Problem(StatusCodes.Status409Conflict, "Conflict.", error),

        ErrorType.Unprocessable => Results.ValidationProblem(
            error.FieldErrors?.ToDictionary() ?? [],
            statusCode: StatusCodes.Status422UnprocessableEntity,
            title: error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code }),

        _ => throw new ArgumentOutOfRangeException(nameof(error), error.Type, "Unknown error type.")
    };

    private static IResult Problem(int statusCode, string title, Error error) =>
        Results.Problem(
            statusCode: statusCode,
            title: title,
            detail: error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
}
