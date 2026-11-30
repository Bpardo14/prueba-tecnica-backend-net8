using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using PruebaTecnica.Api.DTOs;
using PruebaTecnica.Api.Messaging;
using PruebaTecnica.Api.Models;
using PruebaTecnica.Api.Repositories;
using PruebaTecnica.Api.Services;
using Xunit;

namespace PruebaTecnica.Tests;

public sealed class DatoServiceTests
{
    private readonly Mock<IDatoRepository> _repository;
    private readonly Mock<IPesoEspecialPublisher> _publisher;
    private readonly DatoService _service;

    public DatoServiceTests()
    {
        _repository = new Mock<IDatoRepository>();
        _publisher = new Mock<IPesoEspecialPublisher>();

        _service = new DatoService(
            _repository.Object,
            _publisher.Object,
            NullLogger<DatoService>.Instance);
    }



    [Theory]
    [InlineData("85.50")]
    [InlineData("100.63")]
    [InlineData("100.64")]
    public async Task CrearAsync_PesoNoSuperiorAlUmbral_NoPublica(
        string pesoTexto)
    {
        // Arrange
        var peso = decimal.Parse(
            pesoTexto,
            System.Globalization.CultureInfo.InvariantCulture);

        var request = CrearRequest(peso);

        _repository
            .Setup(repository => repository.CrearAsync(
                It.IsAny<Dato>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(100001L);

        // Act
        var resultado = await _service.CrearAsync(
            request,
            CancellationToken.None);

        // Assert
        Assert.Equal(100001L, resultado.Id);

        _publisher.Verify(
            publisher => publisher.PublicarAsync(
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Theory]
    [InlineData("100.6401")]
    [InlineData("150.00")]
    public async Task CrearAsync_PesoSuperiorAlUmbral_PublicaMensaje(
        string pesoTexto)
    {
        // Arrange
        var peso = decimal.Parse(
            pesoTexto,
            System.Globalization.CultureInfo.InvariantCulture);

        var request = CrearRequest(peso);

        _repository
            .Setup(repository => repository.CrearAsync(
                It.IsAny<Dato>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(100002L);

        _publisher
            .Setup(publisher => publisher.PublicarAsync(
                100002L,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var resultado = await _service.CrearAsync(
            request,
            CancellationToken.None);

        // Assert
        Assert.Equal(100002L, resultado.Id);

        _publisher.Verify(
            publisher => publisher.PublicarAsync(
                100002L,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task CrearAsync_FalloRepositorio_NoPublicaMensaje()
    {
        // Arrange
        var request = CrearRequest(150m);

        _repository
            .Setup(repository => repository.CrearAsync(
                It.IsAny<Dato>(),
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new InvalidOperationException(
                    "Error simulado de Oracle"));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _service.CrearAsync(
                request,
                CancellationToken.None));

        _publisher.Verify(
            publisher => publisher.PublicarAsync(
                It.IsAny<long>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task CrearAsync_FalloRabbitMQ_ConservaIdCreado()
    {
        // Arrange
        var request = CrearRequest(150m);

        _repository
            .Setup(repository => repository.CrearAsync(
                It.IsAny<Dato>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(100003L);

        _publisher
            .Setup(publisher => publisher.PublicarAsync(
                100003L,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new InvalidOperationException(
                    "RabbitMQ no disponible"));

        // Act
        var resultado = await _service.CrearAsync(
            request,
            CancellationToken.None);

        // Assert
        Assert.Equal(100003L, resultado.Id);

        _repository.Verify(
            repository => repository.CrearAsync(
                It.IsAny<Dato>(),
                It.IsAny<CancellationToken>()),
            Times.Once);

        _publisher.Verify(
            publisher => publisher.PublicarAsync(
                100003L,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

   

    [Theory]
    [InlineData(100000L, 5000L)]
    [InlineData(21L, 2L)]
    [InlineData(20L, 1L)]
    [InlineData(1L, 1L)]
    [InlineData(0L, 0L)]
    public async Task ListarAsync_CalculaTotalPaginasCorrectamente(
        long totalRegistros,
        long totalPaginasEsperadas)
    {
        // Arrange
        IReadOnlyList<Dato> datos = Array.Empty<Dato>();

        _repository
            .Setup(repository => repository.ListarAsync(
                1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, totalRegistros));

        // Act
        var resultado = await _service.ListarAsync(
            1,
            CancellationToken.None);

        // Assert
        Assert.Equal(1, resultado.PaginaActual);
        Assert.Equal(20, resultado.TamanoPagina);
        Assert.Equal(totalRegistros, resultado.TotalRegistros);
        Assert.Equal(
            totalPaginasEsperadas,
            resultado.TotalPaginas);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task ListarAsync_PaginaInvalida_LanzaExcepcion(
        int pagina)
    {
        // Act & Assert
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _service.ListarAsync(
                pagina,
                CancellationToken.None));

        _repository.Verify(
            repository => repository.ListarAsync(
                It.IsAny<int>(),
                It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task ListarAsync_ConservaTotalCodigo()
    {
        // Arrange
        IReadOnlyList<Dato> datos = new List<Dato>
        {
            new Dato
            {
                Id = 1,
                Codigo = "COD-001",
                Secuencia = 1,
                FechaRecepcion = new DateTime(2026, 11, 30),
                Peso = 85.5m,
                Descripcion = "Registro de prueba",
                TotalCodigo = 20
            }
        };

        _repository
            .Setup(repository => repository.ListarAsync(
                1,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((datos, 20L));

        // Act
        var resultado = await _service.ListarAsync(
            1,
            CancellationToken.None);

        // Assert
        var dato = Assert.Single(resultado.Datos);

        Assert.Equal(1L, dato.Id);
        Assert.Equal("COD-001", dato.Codigo);
        Assert.Equal(20L, dato.TotalCodigo);
    }

    // --------------------------------------------------
    // CONSULTA POR ID
    // --------------------------------------------------

    [Fact]
    public async Task ObtenerAsync_RegistroExistente_RetornaDato()
    {
        // Arrange
        var dato = new Dato
        {
            Id = 100001,
            Codigo = "COD-001",
            Secuencia = 1,
            FechaRecepcion = new DateTime(2026, 11, 30),
            Peso = 85.5m,
            Descripcion = "Registro de prueba"
        };

        _repository
            .Setup(repository => repository.ObtenerAsync(
                100001L,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(dato);

        // Act
        var resultado = await _service.ObtenerAsync(
            100001L,
            CancellationToken.None);

        // Assert
        Assert.NotNull(resultado);
        Assert.Equal(dato.Id, resultado.Id);
        Assert.Equal(dato.Codigo, resultado.Codigo);
        Assert.Equal(dato.Secuencia, resultado.Secuencia);
        Assert.Equal(dato.FechaRecepcion, resultado.FechaRecepcion);
        Assert.Equal(dato.Peso, resultado.Peso);
        Assert.Equal(dato.Descripcion, resultado.Descripcion);
    }

    [Fact]
    public async Task ObtenerAsync_RegistroInexistente_RetornaNull()
    {
        // Arrange
        _repository
            .Setup(repository => repository.ObtenerAsync(
                999999L,
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((Dato?)null);

        // Act
        var resultado = await _service.ObtenerAsync(
            999999L,
            CancellationToken.None);

        // Assert
        Assert.Null(resultado);
    }


    [Theory]
    [InlineData("Nueva descripción")]
    [InlineData(null)]
    public async Task ActualizarDescripcionAsync_InvocaRepositorio(
        string? descripcion)
    {
        // Arrange
        var request = new ActualizarDescripcionRequest
        {
            Descripcion = descripcion
        };

        _repository
            .Setup(repository =>
                repository.ActualizarDescripcionAsync(
                    100001L,
                    descripcion,
                    It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _service.ActualizarDescripcionAsync(
            100001L,
            request,
            CancellationToken.None);

        // Assert
        _repository.Verify(
            repository =>
                repository.ActualizarDescripcionAsync(
                    100001L,
                    descripcion,
                    It.IsAny<CancellationToken>()),
            Times.Once);
    }

 

    [Fact]
    public async Task EliminarAsync_InvocaRepositorio()
    {
        // Arrange
        _repository
            .Setup(repository => repository.EliminarAsync(
                100001L,
                It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        await _service.EliminarAsync(
            100001L,
            CancellationToken.None);

        // Assert
        _repository.Verify(
            repository => repository.EliminarAsync(
                100001L,
                It.IsAny<CancellationToken>()),
            Times.Once);
    }


    private static CrearDatoRequest CrearRequest(decimal peso)
    {
        return new CrearDatoRequest
        {
            Codigo = "COD-TEST-001",
            Secuencia = 1,
            FechaRecepcion = new DateTime(2026, 11, 30),
            Peso = peso,
            Descripcion = "Prueba unitaria"
        };
    }
}