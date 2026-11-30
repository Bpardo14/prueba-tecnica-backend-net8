using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using PruebaTecnica.Api.DTOs;
using Xunit;

namespace PruebaTecnica.Tests;

public sealed class DtoValidationTests
{
    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web);

    // --------------------------------------------------
    // VALIDACIONES DE CREACIÓN
    // --------------------------------------------------

    [Fact]
    public void CrearDatoRequest_DatosValidos_AceptaSolicitud()
    {
        var request = CrearRequest();

        var errores = Validar(request);

        Assert.Empty(errores);
    }

    [Fact]
    public void CrearDatoRequest_CodigoVacio_RechazaSolicitud()
    {
        var request = new CrearDatoRequest
        {
            Codigo = "",
            Secuencia = 1,
            FechaRecepcion = DateTime.Now,
            Peso = 85.5m
        };

        var errores = Validar(request);

        Assert.Contains(errores,
            error => error.MemberNames.Contains("Codigo"));
    }

    [Fact]
    public void CrearDatoRequest_CodigoExcedeLongitud_RechazaSolicitud()
    {
        var request = new CrearDatoRequest
        {
            Codigo = new string('A', 33),
            Secuencia = 1,
            FechaRecepcion = DateTime.Now,
            Peso = 85.5m
        };

        var errores = Validar(request);

        Assert.Contains(errores,
            error => error.MemberNames.Contains("Codigo"));
    }

    [Fact]
    public void CrearDatoRequest_CamposObligatoriosAusentes_RechazaSolicitud()
    {
        var request = new CrearDatoRequest
        {
            Codigo = "COD-TEST"
        };

        var errores = Validar(request);

        Assert.Contains(errores,
            error => error.MemberNames.Contains("Secuencia"));

        Assert.Contains(errores,
            error => error.MemberNames.Contains("FechaRecepcion"));

        Assert.Contains(errores,
            error => error.MemberNames.Contains("Peso"));
    }

    [Fact]
    public void CrearDatoRequest_PesoExcedePrecision_RechazaSolicitud()
    {
        var request = CrearRequest(1000000000000000m);

        var errores = Validar(request);

        Assert.NotEmpty(errores);
    }

    [Fact]
    public void CrearDatoRequest_PesoExcedeEscala_RechazaSolicitud()
    {
        var request = CrearRequest(100.12345m);

        var errores = Validar(request);

        Assert.NotEmpty(errores);
    }

    [Fact]
    public void CrearDatoRequest_CuatroDecimales_AceptaSolicitud()
    {
        var request = CrearRequest(100.6401m);

        var errores = Validar(request);

        Assert.Empty(errores);
    }

    // --------------------------------------------------
    // VALIDACIONES DE ACTUALIZACIÓN
    // --------------------------------------------------

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    [InlineData(320)]
    public void ActualizarDescripcion_LongitudValida_AceptaSolicitud(
        int longitud)
    {
        var request = new ActualizarDescripcionRequest
        {
            Descripcion = new string('A', longitud)
        };

        var errores = Validar(request);

        Assert.Empty(errores);
    }

    [Fact]
    public void ActualizarDescripcion_Excede320Caracteres_RechazaSolicitud()
    {
        var request = new ActualizarDescripcionRequest
        {
            Descripcion = new string('A', 321)
        };

        var errores = Validar(request);

        Assert.Contains(errores,
            error => error.MemberNames.Contains("Descripcion"));
    }

    [Fact]
    public void ActualizarDescripcion_ValorNull_AceptaSolicitud()
    {
        const string json = """
            {
                "descripcion": null
            }
            """;

        var request =
            JsonSerializer.Deserialize<ActualizarDescripcionRequest>(
                json, JsonOptions);

        Assert.NotNull(request);
        Assert.Null(request.Descripcion);
        Assert.Empty(Validar(request));
    }

    [Fact]
    public void ActualizarDescripcion_CampoAusente_RechazaSolicitud()
    {
        const string json = "{}";

        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<ActualizarDescripcionRequest>(
                json, JsonOptions));
    }

    [Theory]
    [InlineData("id", "123")]
    [InlineData("codigo", "\"OTRO-CODIGO\"")]
    [InlineData("secuencia", "99")]
    [InlineData("peso", "150.50")]
    [InlineData("fechaRecepcion", "\"2026-11-30T12:00:00\"")]
    [InlineData("campoDesconocido", "\"valor\"")]
    public void ActualizarDescripcion_CampoNoPermitido_RechazaSolicitud(
        string campo,
        string valor)
    {
        var json =
            $"{{\"descripcion\":\"Nueva descripción\",\"{campo}\":{valor}}}";

        Assert.Throws<JsonException>(() =>
            JsonSerializer.Deserialize<ActualizarDescripcionRequest>(
                json, JsonOptions));
    }

    // --------------------------------------------------
    // MÉTODOS AUXILIARES
    // --------------------------------------------------

    private static CrearDatoRequest CrearRequest(
        decimal peso = 85.5m)
    {
        return new CrearDatoRequest
        {
            Codigo = "COD-TEST",
            Secuencia = 1,
            FechaRecepcion = new DateTime(2026, 11, 30),
            Peso = peso,
            Descripcion = "Registro de prueba"
        };
    }

    private static List<ValidationResult> Validar(object request)
    {
        var resultados = new List<ValidationResult>();

        Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            resultados,
            validateAllProperties: true);

        return resultados;
    }
}