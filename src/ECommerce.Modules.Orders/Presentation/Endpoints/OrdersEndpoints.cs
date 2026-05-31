using System.Security.Claims;
using ECommerce.Modules.Orders.Application.Orders;
using ECommerce.Shared.Results;
using ECommerce.Shared.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ECommerce.Modules.Orders.Presentation.Endpoints;

public static class OrdersEndpoints
{
    public static IEndpointRouteBuilder MapOrdersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/orders").WithTags("Orders").RequireAuthorization();

        group.MapPost("/", async (
            ClaimsPrincipal principal,
            HttpRequest httpRequest,
            CreateOrderRequest request,
            IValidator<CreateOrderRequest> validator,
            IOrderService service,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationProblem();
            }

            if (!TryGetUserId(principal, out var customerId))
            {
                return Results.Unauthorized();
            }

            var idempotencyKey = httpRequest.Headers["Idempotency-Key"].FirstOrDefault();
            var result = await service.CreateOrderAsync(customerId, request, idempotencyKey ?? string.Empty, cancellationToken);

            return result.IsSuccess
                ? Results.Accepted($"/api/v1/orders/{result.Value.Id}", result.Value)
                : ToProblem(result.Error);
        });

        group.MapGet("/{orderId:guid}", async (
            ClaimsPrincipal principal,
            Guid orderId,
            IOrderService service,
            CancellationToken cancellationToken) =>
        {
            if (!TryGetUserId(principal, out var requesterId))
            {
                return Results.Unauthorized();
            }

            var isAdmin = principal.IsInRole("Admin");
            var result = await service.GetOrderAsync(requesterId, orderId, isAdmin, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        });

        group.MapGet("/my", async (
            ClaimsPrincipal principal,
            IOrderService service,
            CancellationToken cancellationToken) =>
        {
            if (!TryGetUserId(principal, out var customerId))
            {
                return Results.Unauthorized();
            }

            var response = await service.GetMyOrdersAsync(customerId, cancellationToken);

            return Results.Ok(response);
        });

        return app;
    }

    private static bool TryGetUserId(ClaimsPrincipal principal, out Guid userId)
    {
        var value = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");

        return Guid.TryParse(value, out userId);
    }

    private static IResult ToProblem(Error error)
    {
        var statusCode = error.Code switch
        {
            "Orders.NotFound" => StatusCodes.Status404NotFound,
            "Orders.Forbidden" => StatusCodes.Status403Forbidden,
            "Orders.ProductNotPurchasable" => StatusCodes.Status422UnprocessableEntity,
            "Idempotency.KeyRequired" => StatusCodes.Status400BadRequest,
            "Idempotency.PayloadMismatch" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest
        };

        return error.ToProblemDetails(statusCode);
    }
}
