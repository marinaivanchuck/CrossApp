using Api.Endpoints;
using Api.Handlers;
using Api.Contracts;
using Core;                                  // ДОДАНО: для SampleData
using Core.Abstractions;
using Core.Storage;
using FluentValidation;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// 1. OpenAPI та ProblemDetails
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();

// 2. Обробник доменних винятків (Додаткове 3)
builder.Services.AddExceptionHandler<DomainExceptionHandler>();

// 3. Реєстрація сховища в DI (Singleton) з тестовими даними
builder.Services.AddSingleton<ICatalogStore>(sp =>
{
    return new InMemoryCatalogStore(SampleData.Products());
});

// 4. Реєстрація FluentValidation (Додаткове 2)
builder.Services.AddScoped<IValidator<SaveProductRequest>, SaveProductRequestValidator>();

var app = builder.Build();

// 5. Підключення обробника помилок
app.UseExceptionHandler();
app.UseStatusCodePages();

// 6. OpenAPI + Scalar лише в Development
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(options =>
    {
        options.WithTitle("CrossApp API")
               .WithTheme(ScalarTheme.Moon);
    });
}

// 7. Health check
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// 8. Маршрути
app.MapProducts();

app.Run();

public partial class Program { }
