using ECommerce.Modules.Payments.Application.Payments;
using ECommerce.Shared.Results;
using ECommerce.Shared.Web;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ECommerce.Modules.Payments.Presentation.Endpoints;

public static class PaymentsEndpoints
{
    public static IEndpointRouteBuilder MapPaymentsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/payments").WithTags("Payments").RequireAuthorization();

        group.MapGet("/{orderId:guid}", async (
            Guid orderId,
            IPaymentService service,
            CancellationToken cancellationToken) =>
        {
            var result = await service.GetPaymentByOrderAsync(orderId, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        });

        return app;
    }

    private static IResult ToProblem(Error error)
    {
        var statusCode = error.Code switch
        {
            "Payments.NotFound" => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status400BadRequest
        };

        return error.ToProblemDetails(statusCode);
    }
}
