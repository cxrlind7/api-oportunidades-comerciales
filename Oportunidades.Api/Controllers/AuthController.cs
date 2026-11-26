// =====================================================================
// LOGIN: para obtener un token de prueba
// =====================================================================
// La prueba técnica dice que se puede usar tokens de prueba "sin
// implementar un endpoint de inicio de sesión", o sea que esto es un
// extra. Se agregó para que sea fácil obtener un token desde Swagger.
//
// Flujo:
//   1) POST /api/auth/login con { "usuario": "editor", "password": "..." }
//   2) Si usuario y contraseña coinciden con la configuración,
//      regresa un "accessToken" (un texto largo, el JWT).
//   3) Ese token se manda en las demás peticiones en el encabezado:
//        Authorization: Bearer <accessToken>
//      En Swagger: botón "Authorize" y pegar el token.
// =====================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oportunidades.Api.Auth;
using Oportunidades.Application.Validation;

namespace Oportunidades.Api.Controllers;

[ApiController]
[Route("api/auth")]
[AllowAnonymous] // cualquiera puede llamar al login (obvio: aún no tiene token)
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly CredencialesService _credenciales;   // revisa usuario/contraseña
    private readonly JwtTokenFactory _tokenFactory;       // fabrica el token

    public AuthController(CredencialesService credenciales, JwtTokenFactory tokenFactory)
    {
        _credenciales = credenciales;
        _tokenFactory = tokenFactory;
    }

    // Regresa el token. Se copia el accessToken y se pega en Authorize de Swagger
    [HttpPost("login")] // URL completa: POST /api/auth/login
    [Consumes("application/json")]
    [ProducesResponseType(typeof(LoginResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public ActionResult<LoginResponse> Login([FromBody] LoginRequest request)
    {
        // 1) Que vengan usuario y contraseña (si no -> 400).
        var errors = new ValidationErrors();
        if (string.IsNullOrWhiteSpace(request.Usuario))
            errors.Add("usuario", "El usuario es obligatorio.");
        if (string.IsNullOrEmpty(request.Password))
            errors.Add("password", "La contraseña es obligatoria.");
        errors.ThrowIfAny();

        // 2) Revisar si coinciden. Regresa (usuario, rol) o null si están mal.
        var autenticado = _credenciales.Validar(request.Usuario!.Trim(), request.Password!);
        if (autenticado is null)
        {
            // Mensaje genérico a propósito: no decimos si lo que falló fue
            // el usuario o la contraseña, para no darle pistas a un atacante.
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "No autorizado",
                detail: "Usuario o contraseña incorrectos.");
        }

        // 3) Todo bien: separar usuario y rol, generar el token y responder 200.
        var (usuario, rol) = autenticado.Value;
        return Ok(_tokenFactory.Crear(usuario, rol));
    }
}
