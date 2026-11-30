using OrderFlow.BuildingBlocks;

namespace OrderFlow.Api.Common;

internal static class ResultExtensions
{
    public static IResult ToProblem(this Error error)
    {
        var (status, title) = error.Type switch
        {
            ErrorType.Validation => (StatusCodes.Status400BadRequest, "Bad Request"),
            ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not Found"),
            ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict"),
            _ => (StatusCodes.Status500InternalServerError, "Server Error"),
        };

        return Results.Problem(statusCode: status, title: title, detail: error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }
}