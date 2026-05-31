using ECommerce.Modules.Catalog.Application.Products;
using ECommerce.Shared.Results;
using ECommerce.Shared.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ECommerce.Modules.Catalog.Presentation.Endpoints;

public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/catalog/products").WithTags("Catalog");

        group.MapGet("/", async (IProductService service, CancellationToken cancellationToken) =>
        {
            var response = await service.GetProductsAsync(cancellationToken);

            return Results.Ok(response);
        })
        .AllowAnonymous();

        group.MapGet("/{productId:guid}", async (Guid productId, IProductService service, CancellationToken cancellationToken) =>
        {
            var result = await service.GetProductAsync(productId, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .AllowAnonymous();

        group.MapPost("/", async (
            CreateProductRequest request,
            IValidator<CreateProductRequest> validator,
            IProductService service,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationProblem();
            }

            var result = await service.CreateProductAsync(request, cancellationToken);

            return result.IsSuccess
                ? Results.Created($"/api/v1/catalog/products/{result.Value.Id}", result.Value)
                : ToProblem(result.Error);
        })
        .RequireAuthorization("AdminOnly");

        group.MapPut("/{productId:guid}", async (
            Guid productId,
            UpdateProductRequest request,
            IValidator<UpdateProductRequest> validator,
            IProductService service,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationProblem();
            }

            var result = await service.UpdateProductAsync(productId, request, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .RequireAuthorization("AdminOnly");

        group.MapPatch("/{productId:guid}/activate", async (
            Guid productId,
            IProductService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.ActivateProductAsync(productId, cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : ToProblem(result.Error);
        })
        .RequireAuthorization("AdminOnly");

        group.MapPatch("/{productId:guid}/deactivate", async (
            Guid productId,
            IProductService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.DeactivateProductAsync(productId, cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : ToProblem(result.Error);
        })
        .RequireAuthorization("AdminOnly");

        return app;
    }

    private static IResult ToProblem(Error error)
    {
        var statusCode = error.Code switch
        {
            "Catalog.ProductNotFound" => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status400BadRequest
        };

        return error.ToProblemDetails(statusCode);
    }
}
