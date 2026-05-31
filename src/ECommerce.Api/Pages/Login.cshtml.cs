using ECommerce.Modules.Users.Application.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace ECommerce.Api.Pages;

public sealed class LoginModel : PageModel
{
    private readonly IUserAuthenticationService _authenticationService;

    public LoginModel(IUserAuthenticationService authenticationService)
    {
        _authenticationService = authenticationService;
    }

    [BindProperty]
    public string Email { get; set; } = string.Empty;

    [BindProperty]
    public string Password { get; set; } = string.Empty;

    public AuthResponse? Auth { get; private set; }
    public string? Error { get; private set; }

    public async Task OnPostAsync(CancellationToken cancellationToken)
    {
        var result = await _authenticationService.LoginAsync(new LoginUserRequest(Email, Password), cancellationToken);
        if (result.IsSuccess)
        {
            Auth = result.Value;
        }
        else
        {
            Error = result.Error.Message;
        }
    }
}
