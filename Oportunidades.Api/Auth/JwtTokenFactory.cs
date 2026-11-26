using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Oportunidades.Api.Auth;

// "Fábrica" de tokens JWT. La usan:
//   - AuthController (login) para darle su token al usuario.
//   - Las pruebas de integración para crear tokens de Consulta y Editor.
//
// Importante: usa la MISMA clave, emisor y audiencia que después revisa
// la API al validar (AuthenticationExtensions). Si no coincidieran, la
// API rechazaría sus propios tokens.
// Genera los tokens con la misma key, issuer y audience que valida la API
public sealed class JwtTokenFactory
{
    private readonly JwtSettings _jwt;

    public JwtTokenFactory(IOptions<JwtSettings> options)
    {
        _jwt = options.Value;
    }

    public LoginResponse Crear(string usuario, string rol)
    {
        var ahora = DateTime.UtcNow;
        var expira = ahora.AddMinutes(_jwt.ExpirationMinutes);

        // El "descriptor" es la descripción de lo que llevará el token.
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _jwt.Issuer,       // quién lo emite
            Audience = _jwt.Audience,   // para quién es
            IssuedAt = ahora,           // cuándo se creó
            NotBefore = ahora,          // desde cuándo es válido
            Expires = expira,           // cuándo caduca

            // "Claims" = los datos que viajan dentro del token.
            Claims = new Dictionary<string, object>
            {
                ["sub"] = usuario,                 // "subject": quién es el usuario
                ["role"] = rol,                    // su rol: Consulta o Editor
                ["jti"] = Guid.NewGuid().ToString() // identificador único de este token
            },

            // La firma: se calcula con la clave secreta usando el algoritmo
            // HMAC-SHA256. Esto es lo que impide que alguien falsifique un token.
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key)),
                SecurityAlgorithms.HmacSha256)
        };

        // Genera el texto del token (algo como "eyJhbGciOi...").
        var token = new JsonWebTokenHandler().CreateToken(descriptor);

        // ExpiresIn va en segundos, por eso minutos * 60.
        return new LoginResponse(token, "Bearer", _jwt.ExpirationMinutes * 60, expira, usuario, rol);
    }
}
