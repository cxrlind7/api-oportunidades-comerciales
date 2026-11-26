namespace Oportunidades.Api.Auth;

// Representa la sección "Auth" de la configuración. ASP.NET lee el JSON
// y llena esta clase automáticamente. En appsettings se ve más o menos así:
//
//   "Auth": {
//     "Usuarios": {
//       "consulta": { "Rol": "Consulta", "Password": "..." },
//       "editor":   { "Rol": "Editor",   "Password": "..." }
//     }
//   }
//
// Las contraseñas NO están en appsettings.json (que sí se sube a git),
// sino en appsettings.Development.json (que no se sube). La prueba pide
// "configura las credenciales y claves fuera del repositorio".
// Usuarios para el login. El rol está en appsettings.json y el password en appsettings.Development.json
public sealed class AuthSettings
{
    public const string SectionName = "Auth"; // nombre de la sección en el JSON

    // Diccionario: nombre de usuario -> sus datos (rol y contraseña).
    public Dictionary<string, UsuarioSettings> Usuarios { get; set; } = new();
}

// Datos de un usuario.
public sealed class UsuarioSettings
{
    public string Rol { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}
