// =====================================================================
// CONFIGURACIÓN DE SEGURIDAD (JWT + roles)
// =====================================================================
// Este archivo responde el punto 5 de la prueba técnica:
//   - Proteger los endpoints con tokens JWT Bearer.
//   - Validar firma, emisor, audiencia y expiración del token.
//   - Rol Consulta: solo GET. Rol Editor: todo.
//   - 401 si no hay token válido, 403 si el rol no tiene permiso.
//
// "this IServiceCollection services" en el parámetro convierte este método
// en un "método de extensión": permite escribir en Program.cs
//   builder.Services.AddJwtAuthentication();
// como si fuera un método que siempre hubiera existido.
// =====================================================================

using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Oportunidades.Api.Auth;

namespace Oportunidades.Api.Extensions;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
    {
        // ---- 1) Leer y revisar la configuración "Jwt" ----
        // BindConfiguration = llenar JwtSettings con la sección "Jwt" del appsettings.
        // Cada .Validate(condición, mensaje) es una revisión. Si alguna no se
        // cumple, la API NO arranca y muestra el mensaje. ValidateOnStart hace
        // que esto se revise al arrancar y no hasta la primera petición.
        // Si falta algo de la config la API no arranca y dice qué falta
        services.AddOptions<JwtSettings>()
            .BindConfiguration(JwtSettings.SectionName)
            .Validate(s => !string.IsNullOrWhiteSpace(s.Issuer), "Falta Jwt:Issuer en appsettings.json")
            .Validate(s => !string.IsNullOrWhiteSpace(s.Audience), "Falta Jwt:Audience en appsettings.json")
            .Validate(s => Encoding.UTF8.GetByteCount(s.Key) >= JwtSettings.MinKeyBytes,
                "Falta Jwt:Key o es muy corta (mínimo 32 caracteres). Revisa appsettings.Development.json")
            .Validate(s => s.ExpirationMinutes is > 0 and <= 1440,
                "Jwt:ExpirationMinutes debe estar entre 1 y 1440") // 1440 min = 24 horas
            .ValidateOnStart();

        // ---- 2) Leer y revisar los usuarios de prueba ("Auth") ----
        services.AddOptions<AuthSettings>()
            .BindConfiguration(AuthSettings.SectionName)
            .Validate(s => s.Usuarios.Count > 0, "No hay usuarios en Auth:Usuarios")
            .Validate(s => s.Usuarios.Values.All(u => Roles.Todos.Contains(u.Rol)),
                "Cada usuario debe tener rol Consulta o Editor")
            .Validate(s => s.Usuarios.Values.All(u => !string.IsNullOrEmpty(u.Password)),
                "Falta el password de algún usuario. Revisa appsettings.Development.json")
            .ValidateOnStart();

        // ---- 3) Registrar nuestras clases de seguridad ----
        // "Singleton" = se crea UNA sola instancia y se comparte en toda la app
        // (no guardan nada por petición, así que es seguro compartirlas).
        services.AddSingleton<JwtTokenFactory>();
        services.AddSingleton<CredencialesService>();

        // ---- 4) Activar la autenticación por token JWT "Bearer" ----
        // "Bearer" = "el portador": quien traiga el token en el encabezado
        // Authorization: Bearer <token>   es tratado como su dueño.
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();

        // ---- 5) Reglas para decidir si un token es válido ----
        // Lo configuro con IOptions para que las pruebas puedan cambiar la config
        services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<IOptions<JwtSettings>>((options, jwtOptions) =>
            {
                var jwt = jwtOptions.Value;

                options.MapInboundClaims = false; // para que "role" y "sub" lleguen con ese nombre
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    // FIRMA: el token debe estar firmado con nuestra clave secreta
                    // y solo con el algoritmo HS256. Si alguien lo modifica, falla.
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
                    ValidAlgorithms = [SecurityAlgorithms.HmacSha256],

                    // EMISOR: debe haberlo creado nuestra API.
                    ValidateIssuer = true,
                    ValidIssuer = jwt.Issuer,

                    // AUDIENCIA: debe ser un token hecho para nuestra API.
                    ValidateAudience = true,
                    ValidAudience = jwt.Audience,

                    // EXPIRACIÓN: debe traer fecha de caducidad y no haber caducado.
                    // ClockSkew = tolerancia de reloj. Por defecto .NET da 5 minutos
                    // extra; aquí es cero: caducado es caducado.
                    ValidateLifetime = true,
                    RequireExpirationTime = true,
                    ClockSkew = TimeSpan.Zero,

                    // Le dice a .NET en qué dato del token está el nombre
                    // del usuario ("sub") y su rol ("role").
                    NameClaimType = "sub",
                    RoleClaimType = "role"
                };
            });

        // ---- 6) Políticas de permisos (quién puede qué) ----
        // Lectura:   rol Consulta o Editor  -> usado en los GET.
        // Escritura: solo rol Editor        -> usado en POST y PATCH.
        // Si el token es válido pero el rol no está en la lista -> 403 Forbidden.
        services.AddAuthorizationBuilder()
            .AddPolicy(Politicas.Lectura, policy => policy.RequireRole(Roles.Consulta, Roles.Editor))
            .AddPolicy(Politicas.Escritura, policy => policy.RequireRole(Roles.Editor));

        return services;
    }
}
