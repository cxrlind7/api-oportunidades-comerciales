namespace Oportunidades.Api.Auth;

// ¿Qué es un JWT? Es un "gafete digital": un texto que dice quién eres y
// qué rol tienes, firmado con una clave secreta que solo conoce el servidor.
// Si alguien lo altera, la firma ya no coincide y el servidor lo rechaza.
//
// Esta clase guarda la sección "Jwt" de la configuración:
//   - Issuer (emisor): quién creó el token (nuestra API).
//   - Audience (audiencia): para quién es el token (nuestra API).
//   - Key: la clave secreta con la que se firma. ¡No se sube a git!
//   - ExpirationMinutes: cuántos minutos dura el token antes de caducar.
// La prueba pide validar firma, emisor, audiencia y expiración.
//
// Sección "Jwt" del appsettings. La Key va en appsettings.Development.json (no se sube a git)
public sealed class JwtSettings
{
    public const string SectionName = "Jwt";
    public const int MinKeyBytes = 32; // HS256 pide mínimo 32 bytes

    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public string Key { get; set; } = string.Empty;
    public int ExpirationMinutes { get; set; } = 60; // si no se configura, 1 hora
}
