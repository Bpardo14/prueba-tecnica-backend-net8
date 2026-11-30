using System.Reflection;
using Microsoft.OpenApi.Models;
using Microsoft.AspNetCore.Mvc;
using PruebaTecnica.Api.Configuration;
using PruebaTecnica.Api.Exceptions;
using PruebaTecnica.Api.Messaging;
using PruebaTecnica.Api.Repositories;
using PruebaTecnica.Api.Services;
using PruebaTecnica.Api.OpenApi;

var builder = WebApplication.CreateBuilder(args);

// Controllers and input validation
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors
                        .Select(error =>
                        {
                            if (entry.Key.StartsWith("$") ||
                                string.IsNullOrWhiteSpace(error.ErrorMessage))
                            {
                                return "El contenido JSON contiene " +
                                       "campos o valores no permitidos.";
                            }

                            return error.ErrorMessage;
                        })
                        .ToArray());

            var problemDetails = new ValidationProblemDetails(errors)
            {
                Type = "https://www.rfc-editor.org/rfc/rfc9110#section-15.5.1",
                Title = "Error de validación",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Uno o más campos de la solicitud no son válidos.",
                Instance = context.HttpContext.Request.Path
            };

            problemDetails.Extensions["traceId"] =
                context.HttpContext.TraceIdentifier;

            var result = new BadRequestObjectResult(problemDetails);

            result.ContentTypes.Add("application/problem+json");

            return result;
        };
    });

// Global exception handling
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Prueba Técnica API",
        Version = "v1",
        Description =
            "API REST para la gestión de registros en Oracle " +
            "y publicación de notificaciones de pesos especiales " +
            "mediante RabbitMQ."
    });
    

    var xmlFile =
        $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";

    var xmlPath = Path.Combine(
        AppContext.BaseDirectory,
        xmlFile);

    options.IncludeXmlComments(
        xmlPath,
        includeControllerXmlComments: true);
        options.OperationFilter<ProblemDetailsOperationFilter>();
        options.SchemaFilter<StrictRequestSchemaFilter>();
});

// Dependency injection
builder.Services.AddSingleton<OracleConnectionFactory>();
builder.Services.AddScoped<IDatoRepository, OracleDatoRepository>();
builder.Services.AddScoped<IDatoService, DatoService>();

// RabbitMQ
builder.Services.Configure<RabbitMqOptions>(
    builder.Configuration.GetSection(
        RabbitMqOptions.SectionName));

builder.Services.AddSingleton<
    IPesoEspecialPublisher,
    RabbitMqPesoEspecialPublisher>();

var app = builder.Build();

// Error handling middleware
app.UseExceptionHandler();
app.UseStatusCodePages();

// Swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();