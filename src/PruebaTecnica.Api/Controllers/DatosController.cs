using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using PruebaTecnica.Api.DTOs;
using PruebaTecnica.Api.Services;

namespace PruebaTecnica.Api.Controllers;

/// <summary>
/// Permite gestionar los registros almacenados en Oracle.
/// </summary>
[ApiController]
[Route("api/datos")]

public sealed class DatosController : ControllerBase
{
    private readonly IDatoService _service;

    public DatosController(IDatoService service)
    {
        _service = service;
    }

    /// <summary>
    /// Obtiene un listado paginado de registros.
    /// </summary>
    /// <param name="pagina">Número de página solicitada.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Listado de hasta 20 registros y metadatos de paginación.</returns>
    [HttpGet]
    [ProducesResponseType(
        typeof(PaginacionResponse<DatoResponse>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<PaginacionResponse<DatoResponse>>> Listar(
        [FromQuery, Range(1, int.MaxValue)] int pagina = 1,
        CancellationToken cancellationToken = default)
    {
        if (Request.Query.Keys.Any(
            key => !string.Equals(
                key,
                "pagina",
                StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(
                "query",
                "El único parámetro permitido es pagina.");

            return ValidationProblem(ModelState);
        }

        if (Request.Query["pagina"].Count > 1)
        {
            ModelState.AddModelError(
                "pagina",
                "Solo se permite un número de página.");

            return ValidationProblem(ModelState);
        }

        var resultado = await _service.ListarAsync(
            pagina,
            cancellationToken);

        return Ok(resultado);
    }

    /// <summary>
    /// Obtiene un registro mediante su identificador.
    /// </summary>
    /// <param name="id">Identificador del registro.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Registro correspondiente al identificador.</returns>
    [HttpGet("{id}")]
    [ProducesResponseType(
        typeof(DatoResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<DatoResponse>> Obtener(
        [FromRoute, Range(1, long.MaxValue)] long id,
        CancellationToken cancellationToken)
    {
        var dato = await _service.ObtenerAsync(
            id,
            cancellationToken);

        if (dato is null)
        {
            return Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Registro no encontrado",
                detail: $"No existe un registro con ID {id}.");
        }

        return Ok(dato);
    }

    /// <summary>
    /// Crea un nuevo registro y devuelve su identificador.
    /// </summary>
    /// <param name="request">Datos del nuevo registro.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Identificador generado por Oracle.</returns>
    [HttpPost]
    [Consumes("application/json")]
    [ProducesResponseType(
        typeof(CrearDatoResponse),
        StatusCodes.Status201Created)]
    [ProducesResponseType(
        typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status409Conflict)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<CrearDatoResponse>> Crear(
        [FromBody] CrearDatoRequest request,
        CancellationToken cancellationToken)
    {
        var resultado = await _service.CrearAsync(
            request,
            cancellationToken);

        return CreatedAtAction(
            nameof(Obtener),
            new { id = resultado.Id },
            resultado);
    }

    /// <summary>
    /// Actualiza exclusivamente la descripción de un registro.
    /// </summary>
    /// <param name="id">Identificador del registro.</param>
    /// <param name="request">Nueva descripción.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    [HttpPatch("{id}")]
    [Consumes("application/json")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(
        typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status415UnsupportedMediaType)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> ActualizarDescripcion(
        [FromRoute, Range(1, long.MaxValue)] long id,
        [FromBody] ActualizarDescripcionRequest request,
        CancellationToken cancellationToken)
    {
        await _service.ActualizarDescripcionAsync(
            id,
            request,
            cancellationToken);

        return NoContent();
    }

    /// <summary>
    /// Elimina un registro mediante su identificador.
    /// </summary>
    /// <param name="id">Identificador del registro.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    [HttpDelete("{id}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(
        typeof(ValidationProblemDetails),
        StatusCodes.Status400BadRequest)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status404NotFound)]
    [ProducesResponseType(
        typeof(ProblemDetails),
        StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> Eliminar(
        [FromRoute, Range(1, long.MaxValue)] long id,
        CancellationToken cancellationToken)
    {
        await _service.EliminarAsync(
            id,
            cancellationToken);

        return NoContent();
    }
}