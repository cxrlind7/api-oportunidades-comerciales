// =====================================================================
// AYUDANTE DE PRUEBAS: levanta la API completa dentro de las pruebas
// =====================================================================
// Las pruebas de integración necesitan la API funcionando "de verdad"
// (con seguridad, validaciones y SQL Server real). Esta clase:
//   1) Crea una base de datos de pruebas vacía (TestDatabase).
//   2) Arranca la API en memoria (sin abrir un puerto real) con una
//      configuración propia: clave JWT y contraseñas de prueba.
//   3) Da clientes HTTP ya "logueados" con el rol que se pida.
//   4) Al terminar todas las pruebas, apaga la API y borra la base.
//
// WebApplicationFactory<Program> es una herramienta de Microsoft que
// arranca el Program.cs de la API dentro de la prueba.
// =====================================================================

using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oportunidades.Api.Auth;

namespace Oportunidades.Tests.Helpers;

// Levanta la API en memoria con su propia config y una base de pruebas en SQL Server.
// Uso el ambiente "Testing" para no depender de appsettings.Development.json
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Contraseñas solo para las pruebas (no son las reales).
    public const string PasswordConsulta = "consulta-pruebas";
    public const string PasswordEditor = "editor-pruebas";

    private readonly TestDatabase _database = new();

    // Aquí se cambia la configuración de la API solo para las pruebas.
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // AddInMemoryCollection = configuración escrita aquí mismo, que
        // tiene prioridad sobre la de los archivos appsettings.
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _database.ConnectionString,
                ["Jwt:Key"] = "clave-exclusiva-de-pruebas-de-integracion-0123456789",
                ["Auth:Usuarios:consulta:Password"] = PasswordConsulta,
                ["Auth:Usuarios:editor:Password"] = PasswordEditor
            }));
    }

    // Crea un "cliente HTTP" (como un Postman dentro del código) para hacer
    // peticiones a la API. Si se pasa un rol, le pone un token de ese rol
    // en el encabezado Authorization. Con rol null va sin token (para probar el 401).
    // Cliente con token del rol que le pase. Si rol es null va sin token
    public HttpClient CrearCliente(string? rol)
    {
        var client = CreateClient();
        if (rol is not null)
        {
            // Pide a la API su propia fábrica de tokens y genera uno.
            var token = Services.GetRequiredService<JwtTokenFactory>().Crear($"pruebas-{rol.ToLowerInvariant()}", rol);
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
        }

        return client;
    }

    // xUnit llama a esto ANTES de las pruebas: crea la base de pruebas.
    public Task InitializeAsync() => _database.CrearAsync();

    // xUnit llama a esto DESPUÉS de todas las pruebas: apaga la API y borra la base.
    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await _database.EliminarAsync();
    }
}

// Agrupa las clases de prueba que comparten la misma API y base de datos,
// para no crear y borrar la base una vez por cada clase de prueba.
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "API contra SQL Server";
}
