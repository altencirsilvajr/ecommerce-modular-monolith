using System.Security.Claims;
using ECommerce.Modules.Inventory.Application.Stock;
using ECommerce.Shared.Results;
using ECommerce.Shared.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ECommerce.Modules.Inventory.Presentation.Endpoints;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/inventory/products").WithTags("Inventory");

        group.MapGet("/{productId:guid}", async (
            Guid productId,
            IStockService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.GetStockAsync(productId, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .RequireAuthorization();

        group.MapPost("/{productId:guid}/adjust", async (
            ClaimsPrincipal principal,
            HttpRequest httpRequest,
            Guid productId,
            AdjustStockRequest request,
            IValidator<AdjustStockRequest> validator,
            IStockService service,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationProblem();
            }

            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.Unauthorized();
            }

            var idempotencyKey = httpRequest.Headers["Idempotency-Key"].FirstOrDefault();
            var result = await service.AdjustStockAsync(productId, request, idempotencyKey ?? string.Empty, userId, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .RequireAuthorization("AdminOnly");

        return app;
    }

    private static IResult ToProblem(Error error)
    {
        var statusCode = error.Code switch
        {
            "Inventory.StockNotFound" => StatusCodes.Status404NotFound,
            "Inventory.InsufficientStock" => StatusCodes.Status409Conflict,
            "Idempotency.KeyRequired" => StatusCodes.Status400BadRequest,
            "Idempotency.PayloadMismatch" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return error.ToProblemDetails(statusCode);
    }
}
