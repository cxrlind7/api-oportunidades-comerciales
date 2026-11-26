// =====================================================================
// REGISTRO DE PIEZAS (inyección de dependencias) de la parte de negocio
// =====================================================================
// La "inyección de dependencias" funciona como un directorio telefónico:
// aquí se anota "cuando alguien pida X, entrégale Y". Después, cuando
// ASP.NET crea un controller que pide un IOportunidadService, busca en
// este directorio y le entrega un OportunidadService ya armado (con su
// repositorio, que a su vez trae su fábrica de conexiones, etc.).
// Nadie tiene que hacer "new" a mano.
// =====================================================================

using Microsoft.Extensions.Options;
using Oportunidades.Application.Interfaces;
using Oportunidades.Application.Services;
using Oportunidades.Infrastructure.Persistence;
using Oportunidades.Infrastructure.Repositories;

namespace Oportunidades.Api.Extensions;

// Guarda la cadena de conexión leída de la configuración.
public sealed class SqlServerSettings
{
    public string ConnectionString { get; set; } = string.Empty;
}

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddOportunidades(this IServiceCollection services)
    {
        // 1) Leer "ConnectionStrings:DefaultConnection" de appsettings y
        //    revisar que exista. Si falta, la API no arranca y avisa.
        //    Así se cumple "configura por ambiente la conexión a SQL Server".
        services.AddOptions<SqlServerSettings>()
            .Configure<IConfiguration>((settings, configuration) =>
                settings.ConnectionString = configuration.GetConnectionString("DefaultConnection") ?? string.Empty)
            .Validate(s => !string.IsNullOrWhiteSpace(s.ConnectionString),
                "Falta ConnectionStrings:DefaultConnection. Revisa appsettings.Development.json")
            .ValidateOnStart();

        // 2) La fábrica de conexiones: una sola para toda la app (Singleton).
        //    "sp => ..." es una función que dice cómo crearla: toma la
        //    cadena de conexión ya leída y se la pasa al constructor.
        services.AddSingleton(sp =>
            new SqlConnectionFactory(sp.GetRequiredService<IOptions<SqlServerSettings>>().Value.ConnectionString));

        // 3) "Scoped" = se crea uno nuevo por cada petición HTTP.
        //    Se lee: "cuando pidan la interface (izquierda), entrega la clase (derecha)".
        services.AddScoped<IOportunidadRepository, OportunidadRepository>();
        services.AddScoped<IOportunidadService, OportunidadService>();

        return services;
    }
}
