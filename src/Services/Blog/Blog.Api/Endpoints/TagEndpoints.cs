using Blog.Api.Authorization;
using Blog.Application.Tags;
using BuildingBlocks.Common.Http;

namespace Blog.Api.Endpoints;

public static class TagEndpoints
{
    public static IEndpointRouteBuilder MapTagEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/tags").WithTags("Tags");

        group.MapGet("/", async (string? q, int? limit, ITagService tags, CancellationToken ct) =>
            Results.Ok(await tags.SearchAsync(q, limit, ct)));

        group.MapPost("/", async (SaveTagRequest request, ITagService tags, CancellationToken ct) =>
            {
                var result = await tags.GetOrCreateAsync(request, ct);
                if (!result.IsSuccess)
                {
                    return result.ToProblem();
                }

                var (tag, created) = result.Value!;
                return Results.Json(
                    tag,
                    statusCode: created ? StatusCodes.Status201Created : StatusCodes.Status200OK);
            })
            .WithValidation<SaveTagRequest>()
            .RequireAuthorization(BlogPolicies.Write);

        group.MapPut("/{id:guid}", async (Guid id, SaveTagRequest request, ITagService tags, CancellationToken ct) =>
            {
                var result = await tags.RenameAsync(id, request, ct);
                return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
            })
            .WithValidation<SaveTagRequest>()
            .RequireAuthorization(BlogPolicies.Moderate);

        group.MapDelete("/{id:guid}", async (Guid id, ITagService tags, CancellationToken ct) =>
            {
                var result = await tags.DeleteAsync(id, ct);
                return result.IsSuccess ? Results.NoContent() : result.ToProblem();
            })
            .RequireAuthorization(BlogPolicies.Moderate);

        return app;
    }
}