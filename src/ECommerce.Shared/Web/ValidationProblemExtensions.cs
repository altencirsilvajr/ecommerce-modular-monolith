using FluentValidation.Results;
using Microsoft.AspNetCore.Http;

namespace ECommerce.Shared.Web;

public static class ValidationProblemExtensions
{
    public static IResult ToValidationProblem(this ValidationResult validationResult)
    {
        var errors = validationResult.Errors
            .GroupBy(error => error.PropertyName)
            .ToDictionary(
                group => group.Key,
                group => group.Select(error => error.ErrorMessage).ToArray());

        return Microsoft.AspNetCore.Http.Results.ValidationProblem(errors);
    }
}
