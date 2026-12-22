using BuildingBlocks.Common.Outcomes;
using Microsoft.AspNetCore.Http;

namespace BuildingBlocks.Common.Http;

public static class ResultExtensions
{
    /// <summary>
    /// Maps a failed result to a ProblemDetails response; the first error decides the status code.
    /// Must only be called for a failed result.
    /// </summary>
    public static IResult ToProblem(this Result result) => FromErrors(result.Errors);

    public static IResult ToProblem<T>(this Result<T> result) => FromErrors(result.Errors);

    private static IResult FromErrors(IReadOnlyList<Error> errors)
    {
        var first = errors[0];

        return first.Type switch
        {
            ErrorType.Unauthorized => Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: first.Description),
            ErrorType.Conflict => Results.Problem(statusCode: StatusCodes.Status409Conflict, title: first.Description),
            ErrorType.NotFound => Results.Problem(statusCode: StatusCodes.Status404NotFound, title: first.Description),
            _ => Results.ValidationProblem(
                errors
                    .GroupBy(e => e.Code)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray()))
        };
    }
}