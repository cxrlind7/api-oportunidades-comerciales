using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace Oportunidades.Api.Auth;

// Revisa si un usuario y contraseña son correctos, comparándolos con los
// que están en la configuración (AuthSettings). Lo usa AuthController.
public sealed class CredencialesService
{
    // IOptions<AuthSettings> = forma en que ASP.NET entrega la configuración ya leída.
    private readonly IOptions<AuthSettings> _settings;

    public CredencialesService(IOptions<AuthSettings> settings)
    {
        _settings = settings;
    }

    // El tipo de regreso "(string Usuario, string Rol)?" significa:
    // regresa una pareja (usuario, rol), o null si no coincide.
    // Regresa el usuario y su rol, o null si el usuario o el password están mal
    public (string Usuario, string Rol)? Validar(string usuario, string password)
    {
        // Busca el usuario sin importar mayúsculas ("Editor" = "editor").
        // FirstOrDefault = "dame el primero que cumpla, o vacío si ninguno".
        var encontrado = _settings.Value.Usuarios
            .FirstOrDefault(u => string.Equals(u.Key, usuario, StringComparison.OrdinalIgnoreCase));

        // Detalle de seguridad: si el usuario no existe, de todas formas se
        // hace la comparación (contra un texto vacío). Así la respuesta tarda
        // lo mismo exista o no el usuario, y un atacante no puede adivinar
        // qué usuarios existen midiendo el tiempo de respuesta.
        //
        // FixedTimeEquals compara siempre en el mismo tiempo (una comparación
        // normal se detiene en la primera letra diferente, y eso da pistas).
        // Se comparan los "hash" (huella digital SHA256) para que ambos
        // textos tengan el mismo tamaño.
        // comparo siempre aunque no exista el usuario, así no se puede saber cuáles existen por el tiempo de respuesta
        var esperado = encontrado.Value?.Password ?? string.Empty;
        var coincide = CryptographicOperations.FixedTimeEquals(Hash(password), Hash(esperado));

        // Solo es válido si el usuario existe Y la contraseña coincide.
        return encontrado.Value is not null && coincide
            ? (encontrado.Key, encontrado.Value.Rol)
            : null;
    }

    // Convierte un texto en su huella SHA256 (32 bytes, siempre el mismo tamaño).
    private static byte[] Hash(string valor) => SHA256.HashData(Encoding.UTF8.GetBytes(valor));
}
