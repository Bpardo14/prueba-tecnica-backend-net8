using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Oracle.ManagedDataAccess.Client;

namespace PruebaTecnica.Api.Exceptions;

/// <summary>
/// Centraliza el manejo de excepciones de la API.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title, detail) = exception switch
        {
            OracleException { Number: 20001 } => (
                StatusCodes.Status404NotFound,
                "Registro no encontrado",
                "El registro solicitado no existe."
            ),

            OracleException { Number: 1 } => (
                StatusCodes.Status409Conflict,
                "Registro duplicado",
                "Ya existe un registro con los valores únicos indicados."
            ),

            OracleException { Number: 20002 } => (
                StatusCodes.Status400BadRequest,
                "Página inválida",
                "El número de página debe ser un entero mayor que cero."
            ),

            _ => (
                StatusCodes.Status500InternalServerError,
                "Error interno del servidor",
                "Ocurrió un error inesperado al procesar la solicitud."
            )
        };

        if (statusCode >= 500)
        {
            _logger.LogError(
                exception,
                "Error inesperado. TraceId: {TraceId}",
                httpContext.TraceIdentifier);
        }
        else
        {
            _logger.LogWarning(
                exception,
                "Solicitud rechazada con estado {StatusCode}. TraceId: {TraceId}",
                statusCode,
                httpContext.TraceIdentifier);
        }

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = title,
            Detail = detail,
            Instance = httpContext.Request.Path
        };

        problemDetails.Extensions["traceId"] =
            httpContext.TraceIdentifier;

        return await _problemDetailsService.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = problemDetails,
                Exception = exception
            });
    }
}