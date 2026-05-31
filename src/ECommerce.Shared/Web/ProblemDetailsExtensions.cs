using System.Diagnostics;
using ECommerce.Shared.Results;
using Microsoft.AspNetCore.Http;

namespace ECommerce.Shared.Web;

public static class ProblemDetailsExtensions
{
    public static IResult ToProblemDetails(this Error error, int statusCode)
    {
        return Microsoft.AspNetCore.Http.Results.Problem(
            type: $"https://httpstatuses.com/{statusCode}",
            title: error.Code,
            detail: error.Message,
            statusCode: statusCode,
            extensions: new Dictionary<string, object?>
            {
                ["traceId"] = Activity.Current?.Id
            });
    }
}
