// =====================================================================
// PRUEBAS DE INTEGRACIÓN: la API completa contra SQL Server real
// =====================================================================
// "Integración" = se prueba todo junto: HTTP + seguridad + validaciones
// + base de datos. La prueba técnica (punto 6) pide como mínimo:
//   - Alta y consulta contra SQL Server mediante la API  -> Crear_YLuegoConsultar
//   - Rechazo de entrada inválida (400)                  -> Crear_ConDatosInvalidos_Regresa400
//   - Solicitud sin token (401)                          -> SinToken_Regresa401
//   - Escritura con rol Consulta (403)                   -> RolConsulta_NoPuede..._Regresa403
// Además se agregaron pruebas extra de 400 en el filtro y de 404.
//
// Se ejecutan con:  dotnet test
// =====================================================================

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Oportunidades.Api.Auth;
using Oportunidades.Application.DTOs;
using Oportunidades.Domain.Enums;
using Oportunidades.Tests.Helpers;

namespace Oportunidades.Tests.Integration;

[Collection(ApiCollection.Name)]
public class OportunidadesApiTests
{
    private const string Ruta = "/api/oportunidades";

    // Opciones para leer el JSON de respuesta igual que lo escribe la API
    // (nombres en camelCase y el estado como texto, no como número).
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly ApiFactory _factory;

    public OportunidadesApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    // Crea una oportunidad como Editor y luego la consulta como Consulta.
    [Fact]
    public async Task Crear_YLuegoConsultar()
    {
        var editor = _factory.CrearCliente(Roles.Editor);

        // El nombre va con espacios (" ERP ") para comprobar que se limpian.
        var respuesta = await editor.PostAsJsonAsync(Ruta, new { nombre = " ERP ", cliente = "ACME", montoEstimado = 2500.50m });

        // Debe responder 201 y traer el encabezado Location.
        respuesta.StatusCode.Should().Be(HttpStatusCode.Created);
        respuesta.Headers.Location.Should().NotBeNull();

        var creada = await respuesta.Content.ReadFromJsonAsync<OportunidadResponse>(Json);
        creada!.Nombre.Should().Be("ERP");                       // sin espacios
        creada.Estado.Should().Be(EstadoOportunidad.Nueva);      // inicia en Nueva

        // la consulto con el rol Consulta usando la URL del Location
        var consulta = _factory.CrearCliente(Roles.Consulta);
        var obtenida = await consulta.GetFromJsonAsync<OportunidadResponse>(respuesta.Headers.Location, Json);

        // Lo que se consultó debe ser idéntico a lo que se creó.
        obtenida.Should().BeEquivalentTo(creada);
    }

    // Lista de casos inválidos: cada renglón es (body a enviar, campo que debe marcar error).
    public static TheoryData<object, string> DatosInvalidos => new()
    {
        { new { nombre = "   ", cliente = "ACME", montoEstimado = 10m }, "nombre" },                  // nombre solo con espacios
        { new { nombre = "ERP", cliente = new string('c', 121), montoEstimado = 10m }, "cliente" },   // cliente de 121 caracteres (máx. 120)
        { new { nombre = "ERP", cliente = "ACME", montoEstimado = -5m }, "montoEstimado" }            // monto negativo
    };

    // [Theory] + [MemberData] = la misma prueba se ejecuta una vez por cada
    // renglón de DatosInvalidos (aquí, 3 veces).
    [Theory]
    [MemberData(nameof(DatosInvalidos))]
    public async Task Crear_ConDatosInvalidos_Regresa400(object body, string campo)
    {
        var respuesta = await _factory.CrearCliente(Roles.Editor).PostAsJsonAsync(Ruta, body);

        // Debe ser 400 y el error debe mencionar el campo correcto.
        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problema = await respuesta.Content.ReadFromJsonAsync<ValidationProblemDetails>(Json);
        problema!.Errors.Should().ContainKey(campo);
    }

    // Filtro con un estado que no existe -> 400.
    [Fact]
    public async Task Listar_ConEstadoQueNoExiste_Regresa400()
    {
        var respuesta = await _factory.CrearCliente(Roles.Consulta).GetAsync($"{Ruta}?estado=Cancelada");

        respuesta.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    // Id que no existe en la base -> 404.
    [Fact]
    public async Task Consultar_IdQueNoExiste_Regresa404()
    {
        var respuesta = await _factory.CrearCliente(Roles.Consulta).GetAsync($"{Ruta}/999999");

        respuesta.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    // Sin token -> 401 (no sabemos quién eres).
    [Fact]
    public async Task SinToken_Regresa401()
    {
        var respuesta = await _factory.CrearCliente(rol: null).GetAsync(Ruta);

        respuesta.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    // Rol Consulta intentando crear -> 403 (sabemos quién eres, pero no tienes permiso).
    [Fact]
    public async Task RolConsulta_NoPuedeCrear_Regresa403()
    {
        var respuesta = await _factory.CrearCliente(Roles.Consulta)
            .PostAsJsonAsync(Ruta, new { nombre = "ERP", cliente = "ACME", montoEstimado = 10m });

        respuesta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    // Rol Consulta intentando cambiar estado -> 403.
    [Fact]
    public async Task RolConsulta_NoPuedeCambiarEstado_Regresa403()
    {
        var respuesta = await _factory.CrearCliente(Roles.Consulta)
            .PatchAsJsonAsync($"{Ruta}/1/estado", new { estado = "EnSeguimiento" });

        respuesta.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}
