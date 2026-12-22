using Blog.Api.Authorization;
using Blog.Application.Categories;
using BuildingBlocks.Common.Http;

namespace Blog.Api.Endpoints;

public static class CategoryEndpoints
{
    public static IEndpointRouteBuilder MapCategoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/categories").WithTags("Categories");

        group.MapGet("/", async (ICategoryService categories, CancellationToken ct) =>
            Results.Ok(await categories.ListAsync(ct)));

        group.MapPost("/", async (SaveCategoryRequest request, ICategoryService categories, CancellationToken ct) =>
            {
                var result = await categories.CreateAsync(request, ct);
                return result.IsSuccess
                    ? Results.Json(result.Value, statusCode: StatusCodes.Status201Created)
                    : result.ToProblem();
            })
            .WithValidation<SaveCategoryRequest>()
            .RequireAuthorization(BlogPolicies.Moderate);

        group.MapPut("/{id:guid}", async (
                Guid id, SaveCategoryRequest request, ICategoryService categories, CancellationToken ct) =>
            {
                var result = await categories.UpdateAsync(id, request, ct);
                return result.IsSuccess ? Results.Ok(result.Value) : result.ToProblem();
            })
            .WithValidation<SaveCategoryRequest>()
            .RequireAuthorization(BlogPolicies.Moderate);

        group.MapDelete("/{id:guid}", async (Guid id, ICategoryService categories, CancellationToken ct) =>
            {
                var result = await categories.DeleteAsync(id, ct);
                return result.IsSuccess ? Results.NoContent() : result.ToProblem();
            })
            .RequireAuthorization(BlogPolicies.Moderate);

        return app;
    }
}