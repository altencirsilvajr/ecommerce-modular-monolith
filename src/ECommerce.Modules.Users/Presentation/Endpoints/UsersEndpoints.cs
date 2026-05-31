using System.Security.Claims;
using ECommerce.Modules.Users.Application.Authentication;
using ECommerce.Shared.Results;
using ECommerce.Shared.Web;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace ECommerce.Modules.Users.Presentation.Endpoints;

public static class UsersEndpoints
{
    public static IEndpointRouteBuilder MapUsersEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/v1/users").WithTags("Users");

        group.MapPost("/register", async (
            RegisterUserRequest request,
            IValidator<RegisterUserRequest> validator,
            IUserAuthenticationService service,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationProblem();
            }

            var result = await service.RegisterAsync(request, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .AllowAnonymous();

        group.MapPost("/login", async (
            LoginUserRequest request,
            IValidator<LoginUserRequest> validator,
            IUserAuthenticationService service,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationProblem();
            }

            var result = await service.LoginAsync(request, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .AllowAnonymous();

        group.MapPost("/refresh", async (
            RefreshTokenRequest request,
            IValidator<RefreshTokenRequest> validator,
            IUserAuthenticationService service,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationProblem();
            }

            var result = await service.RefreshAsync(request, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .AllowAnonymous();

        group.MapPost("/logout", async (
            LogoutRequest request,
            IValidator<LogoutRequest> validator,
            IUserAuthenticationService service,
            CancellationToken cancellationToken) =>
        {
            var validationResult = await validator.ValidateAsync(request, cancellationToken);
            if (!validationResult.IsValid)
            {
                return validationResult.ToValidationProblem();
            }

            var result = await service.LogoutAsync(request, cancellationToken);

            return result.IsSuccess
                ? Results.NoContent()
                : ToProblem(result.Error);
        })
        .RequireAuthorization();

        group.MapGet("/me", async (
            ClaimsPrincipal principal,
            IUserAuthenticationService service,
            CancellationToken cancellationToken) =>
        {
            var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier) ??
                         principal.FindFirstValue("sub");

            if (!Guid.TryParse(userId, out var parsedUserId))
            {
                return Results.Unauthorized();
            }

            var result = await service.GetMeAsync(parsedUserId, cancellationToken);

            return result.IsSuccess
                ? Results.Ok(result.Value)
                : ToProblem(result.Error);
        })
        .RequireAuthorization();

        return app;
    }

    private static IResult ToProblem(Error error)
    {
        var statusCode = error.Code switch
        {
            "Users.EmailAlreadyRegistered" => StatusCodes.Status409Conflict,
            "Users.InvalidPassword" => StatusCodes.Status400BadRequest,
            "Users.InvalidCredentials" => StatusCodes.Status401Unauthorized,
            "Users.InvalidRefreshToken" => StatusCodes.Status401Unauthorized,
            "Users.NotFound" => StatusCodes.Status404NotFound,
            _ => StatusCodes.Status400BadRequest
        };

        return error.ToProblemDetails(statusCode);
    }
}
