// =====================================================================
// SWAGGER / OPENAPI: la documentación interactiva de la API
// =====================================================================
// OpenAPI es un formato estándar para describir una API (qué URLs tiene,
// qué recibe, qué responde). La prueba pide "publica el contrato de la API
// en OpenAPI". Swagger lee esa descripción y genera una página web donde
// se pueden ver y probar los endpoints sin escribir código.
// En desarrollo se abre en:  https://localhost:PUERTO/swagger
// =====================================================================

using Microsoft.OpenApi.Models;

namespace Oportunidades.Api.Extensions;

public static class SwaggerExtensions
{
    private const string BearerScheme = "Bearer";

    public static IServiceCollection AddSwaggerWithJwt(this IServiceCollection services)
    {
        // Descubre automáticamente todos los endpoints de los controllers.
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            // Título y descripción que aparecen arriba en la página de Swagger.
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "API de Oportunidades Comerciales",
                Version = "v1",
                Description = "Alta, consulta y cambio de estado de oportunidades."
            });

            // Le explica a Swagger que la API usa tokens JWT. Esto hace que
            // aparezca el botón "Authorize" con candado, donde se pega el token.
            // botón Authorize en Swagger
            options.AddSecurityDefinition(BearerScheme, new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Pega el accessToken del login (sin Bearer)."
            });

            // Le dice a Swagger que mande ese token en TODAS las peticiones
            // que haga desde la página (después de haber dado "Authorize").
            options.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = BearerScheme }
                    },
                    Array.Empty<string>()
                }
            });
        });

        return services;
    }
}
