using System.Text.Json;
using Microsoft.Extensions.Options;
using PruebaTecnica.Api.Configuration;
using RabbitMQ.Client;

namespace PruebaTecnica.Api.Messaging;

/// <summary>
/// Publica notificaciones de pesos especiales en RabbitMQ.
/// </summary>
public sealed class RabbitMqPesoEspecialPublisher
    : IPesoEspecialPublisher
{
    private readonly RabbitMqOptions _options;

    private readonly ILogger<RabbitMqPesoEspecialPublisher> _logger;

    public RabbitMqPesoEspecialPublisher(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqPesoEspecialPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
    }

    public async Task PublicarAsync(
        long id,
        CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(5)
        };

        await using var connection =
            await factory.CreateConnectionAsync(
                cancellationToken);

        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);

        await using var channel =
            await connection.CreateChannelAsync(
                channelOptions,
                cancellationToken);

        var body = JsonSerializer.SerializeToUtf8Bytes(
            new { id });

        var properties = new BasicProperties
        {
            ContentType = "application/json",
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: _options.QueueName,
            mandatory: true,
            basicProperties: properties,
            body: body,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Notificación publicada en {QueueName}. ID: {Id}",
            _options.QueueName,
            id);
    }
}