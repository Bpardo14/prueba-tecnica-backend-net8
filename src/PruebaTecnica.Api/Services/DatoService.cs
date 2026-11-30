using PruebaTecnica.Api.DTOs;
using PruebaTecnica.Api.Messaging;
using PruebaTecnica.Api.Models;
using PruebaTecnica.Api.Repositories;

namespace PruebaTecnica.Api.Services;

/// <summary>
/// Implementa la lógica de negocio de los registros.
/// </summary>
public sealed class DatoService : IDatoService
{
    private const int TamanoPagina = 20;
    private const decimal UmbralPesoEspecial = 100.64m;

    private readonly IDatoRepository _repository;
    private readonly IPesoEspecialPublisher _publisher;
    private readonly ILogger<DatoService> _logger;

    public DatoService(
        IDatoRepository repository,
        IPesoEspecialPublisher publisher,
        ILogger<DatoService> logger)
    {
        _repository = repository;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task<PaginacionResponse<DatoResponse>> ListarAsync(
        int pagina,
        CancellationToken cancellationToken)
    {
        if (pagina < 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(pagina));
        }

        var (datos, totalRegistros) =
            await _repository.ListarAsync(
                pagina,
                cancellationToken);

        return new PaginacionResponse<DatoResponse>
        {
            PaginaActual = pagina,
            TamanoPagina = TamanoPagina,
            TotalRegistros = totalRegistros,
            TotalPaginas = (long)Math.Ceiling(
                totalRegistros / (decimal)TamanoPagina),
            Datos = datos.Select(MapearResponse).ToList()
        };
    }

    public async Task<DatoResponse?> ObtenerAsync(
        long id,
        CancellationToken cancellationToken)
    {
        var dato = await _repository.ObtenerAsync(
            id,
            cancellationToken);

        return dato is null
            ? null
            : MapearResponse(dato);
    }

    public async Task<CrearDatoResponse> CrearAsync(
        CrearDatoRequest request,
        CancellationToken cancellationToken)
    {
        var dato = new Dato
        {
            Codigo = request.Codigo,
            Secuencia = request.Secuencia
                ?? throw new ArgumentException(
                    "La secuencia es obligatoria."),

            FechaRecepcion = request.FechaRecepcion
                ?? throw new ArgumentException(
                    "La fecha de recepción es obligatoria."),

            Peso = request.Peso
                ?? throw new ArgumentException(
                    "El peso es obligatorio."),

            Descripcion = request.Descripcion
        };

        // Persistir el registro y confirmar la transacción.
        var id = await _repository.CrearAsync(
            dato,
            cancellationToken);

        // Publicar únicamente después del commit de Oracle.
        if (dato.Peso > UmbralPesoEspecial)
        {
            try
            {
                using var timeout =
                    new CancellationTokenSource(
                        TimeSpan.FromSeconds(10));

                await _publisher.PublicarAsync(
                    id,
                    timeout.Token);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "El registro {Id} fue creado en Oracle, " +
                    "pero no se pudo confirmar la publicación " +
                    "de su notificación en RabbitMQ.",
                    id);
            }
        }

        return new CrearDatoResponse
        {
            Id = id
        };
    }

    public async Task ActualizarDescripcionAsync(
        long id,
        ActualizarDescripcionRequest request,
        CancellationToken cancellationToken)
    {
        await _repository.ActualizarDescripcionAsync(
            id,
            request.Descripcion,
            cancellationToken);
    }

    public async Task EliminarAsync(
        long id,
        CancellationToken cancellationToken)
    {
        await _repository.EliminarAsync(
            id,
            cancellationToken);
    }

    private static DatoResponse MapearResponse(Dato dato)
    {
        return new DatoResponse
        {
            Id = dato.Id,
            Codigo = dato.Codigo,
            Secuencia = dato.Secuencia,
            FechaRecepcion = dato.FechaRecepcion,
            Peso = dato.Peso,
            Descripcion = dato.Descripcion,
            TotalCodigo = dato.TotalCodigo
        };
    }
}