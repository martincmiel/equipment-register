using System.Text.Json.Serialization;
using EquipmentRegister.Api;
using EquipmentRegister.Application.Dtos;
using EquipmentRegister.Application.Repositories;
using EquipmentRegister.Application.Services;
using EquipmentRegister.Application.Validation;
using EquipmentRegister.Persistence;
using FluentValidation;

var builder = WebApplication.CreateBuilder(args);

// Relative to the content root, which is the API project folder under dotnet run, so the default
// "../../data" is the repo's data folder.
var dataDirectory = Path.GetFullPath(
    builder.Configuration["Storage:DataDirectory"]
        ?? throw new InvalidOperationException("Storage:DataDirectory is not set."),
    builder.Environment.ContentRootPath);

// Numbers must arrive as JSON numbers. By default "25990" is accepted as a price, and the OpenAPI
// document types every number as number-or-string. The MVC option sets what the controllers accept,
// the HTTP option what the document says; with only one of them, the two disagree.
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.NumberHandling = JsonNumberHandling.Strict);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks();
builder.Services.AddSingleton<IEquipmentRepository>(new JsonEquipmentRepository(dataDirectory));
builder.Services.AddSingleton<ICategoryRepository>(new JsonCategoryRepository(dataDirectory));
builder.Services.AddScoped<IValidator<EquipmentRequest>, EquipmentRequestValidator>();
builder.Services.AddScoped<EquipmentService>();
builder.Services.AddHostedService<StartupDataCheck>();

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "EquipmentRegister API v1"));
}

app.MapHealthChecks("/health");
app.MapControllers();

app.Run();
