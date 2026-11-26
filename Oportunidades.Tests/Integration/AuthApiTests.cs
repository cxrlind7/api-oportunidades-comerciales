using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Oportunidades.Api.Auth;
using Oportunidades.Tests.Helpers;

namespace Oportunidades.Tests.Integration;

// Prueba de integración del login: hace un login real y luego usa el
// token obtenido para llamar a otro endpoint.
//
// Cómo leer una prueba (patrón "Arrange - Act - Assert"):
//   1) Preparar (crear el cliente).
//   2) Actuar (hacer la petición).
//   3) Comprobar el resultado con .Should()...  Si no se cumple, la prueba falla.
//
// [Collection(...)] = usa la API y base compartidas (ver ApiFactory).
[Collection(ApiCollection.Name)]
public class AuthApiTests
{
    private readonly ApiFactory _factory;

    public AuthApiTests(ApiFactory factory)
    {
        _factory = factory;
    }

    // [Fact] = esto es una prueba (xUnit la encuentra y la ejecuta con "dotnet test").
    [Fact]
    public async Task Login_RegresaUnTokenQueSirve()
    {
        var client = _factory.CrearCliente(rol: null); // sin token todavía

        // Hace POST /api/auth/login con usuario y contraseña de prueba.
        var respuesta = await client.PostAsJsonAsync("/api/auth/login",
            new { usuario = "editor", password = ApiFactory.PasswordEditor });

        respuesta.StatusCode.Should().Be(HttpStatusCode.OK);
        var login = await respuesta.Content.ReadFromJsonAsync<LoginResponse>();

        // uso el token para llamar a otro endpoint
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
        (await client.GetAsync("/api/oportunidades")).StatusCode.Should().Be(HttpStatusCode.OK);
    }
}
