namespace PruebaTecnica.Api.Messaging;

/// <summary>
/// Define la publicación de notificaciones de pesos especiales.
/// </summary>
public interface IPesoEspecialPublisher
{
    Task PublicarAsync(
        long id,
        CancellationToken cancellationToken);
}