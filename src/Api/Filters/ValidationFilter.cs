using FluentValidation;

namespace Api.Filters;

// ДОДАТКОВЕ 2: Фільтр, який автоматично запускає валідатор
public sealed class ValidationFilter<T> : IEndpointFilter where T : class
{
    private readonly IValidator<T> _validator;

    public ValidationFilter(IValidator<T> validator)
    {
        _validator = validator;
    }

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        // Шукаємо наш DTO в аргументах запиту
        var request = context.Arguments.OfType<T>().FirstOrDefault();
        if (request is null)
            return TypedResults.BadRequest();

        var result = await _validator.ValidateAsync(request);

        if (!result.IsValid)
        {
            // Формуємо словник помилок для ValidationProblemDetails
            var errors = result.Errors
                .GroupBy(e => e.PropertyName)
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray()
                );

            return TypedResults.ValidationProblem(errors);
        }

        return await next(context);
    }
}
