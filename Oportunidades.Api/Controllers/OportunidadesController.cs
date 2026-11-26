// =====================================================================
// EL CONTROLLER: la "recepción" de la API
// =====================================================================
// Aquí se definen los 4 endpoints (URLs) que pide la prueba técnica.
// El controller es intencionalmente "flaco": no valida ni decide nada,
// solo recibe la petición, se la pasa al servicio y regresa el resultado.
//
// Las líneas entre corchetes [ ... ] se llaman "atributos". Son etiquetas
// que le dan instrucciones a ASP.NET sin escribir código extra:
//   [Route("...")]          -> la URL base del controller.
//   [HttpPost], [HttpGet]   -> qué método HTTP atiende cada función.
//   [Authorize(...)]        -> quién puede usarla (seguridad).
//   [ProducesResponseType]  -> SOLO documentación para Swagger: le dice qué
//                              respuestas puede dar (201, 400, 404...).
//                              No cambia el comportamiento.
// =====================================================================

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Oportunidades.Api.Auth;
using Oportunidades.Application.DTOs;
using Oportunidades.Application.Interfaces;

namespace Oportunidades.Api.Controllers;

// El controller solo recibe y responde. Las validaciones están en el servicio
// y los errores los convierte GlobalExceptionHandler.
[ApiController]                    // activa comportamientos útiles de API (ej. 400 automático si el JSON está mal)
[Route("api/oportunidades")]       // todas las URLs de esta clase empiezan con /api/oportunidades
[Authorize]                        // TODOS los endpoints exigen un token válido (si no -> 401)
[Produces("application/json")]     // responde en JSON
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class OportunidadesController : ControllerBase
{
    private readonly IOportunidadService _service;

    // ASP.NET entrega el servicio automáticamente (inyección de dependencias).
    public OportunidadesController(IOportunidadService service)
    {
        _service = service;
    }

    // ------------------------------------------------------------
    // POST /api/oportunidades   -> crear     (solo rol Editor)
    // Body: { "nombre": "...", "cliente": "...", "montoEstimado": 123.45 }
    // Respuesta: 201 Created + la oportunidad + encabezado Location
    // ------------------------------------------------------------
    [HttpPost]
    [Authorize(Policy = Politicas.Escritura)] // solo Editor; rol Consulta -> 403
    [Consumes("application/json")]
    [ProducesResponseType(typeof(OportunidadResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    // [FromBody] = el request se lee del cuerpo (JSON) de la petición.
    public async Task<ActionResult<OportunidadResponse>> Crear([FromBody] CrearOportunidadRequest request, CancellationToken cancellationToken)
    {
        var creada = await _service.CrearAsync(request, cancellationToken);

        // La prueba pide 201 + encabezado "Location" con la URL del nuevo recurso.
        // CreatedAtAction arma esa URL usando el método ObtenerPorId y el id
        // nuevo, por ejemplo:  Location: /api/oportunidades/7
        // CreatedAtAction pone el 201 y el header Location
        return CreatedAtAction(nameof(ObtenerPorId), new { id = creada.Id }, creada);
    }

    // ------------------------------------------------------------
    // GET /api/oportunidades/{id}   -> consultar una  (Consulta o Editor)
    // Respuesta: 200 OK, o 404 si no existe, o 400 si id <= 0
    // ------------------------------------------------------------
    // "{id}" en la ruta = esa parte de la URL se guarda en el parámetro id.
    // Ej.: /api/oportunidades/15  -> id = 15
    [HttpGet("{id}")]
    [Authorize(Policy = Politicas.Lectura)]
    [ProducesResponseType(typeof(OportunidadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OportunidadResponse>> ObtenerPorId(int id, CancellationToken cancellationToken)
    {
        // Ok(...) = responder 200 con ese objeto en JSON.
        // Si no existe, el servicio lanza NotFoundException y esta línea
        // nunca llega a responder; lo hace GlobalExceptionHandler con 404.
        return Ok(await _service.ObtenerPorIdAsync(id, cancellationToken));
    }

    // ------------------------------------------------------------
    // GET /api/oportunidades?estado=EnSeguimiento   -> listar  (Consulta o Editor)
    // Respuesta: 200 OK con una lista (vacía si no hay coincidencias)
    // ------------------------------------------------------------
    // [FromQuery] = el valor se lee de la URL, después del "?".
    // estado es opcional, si no viene regresa todas
    [HttpGet]
    [Authorize(Policy = Politicas.Lectura)]
    [ProducesResponseType(typeof(IReadOnlyList<OportunidadResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<OportunidadResponse>>> Listar([FromQuery] string? estado, CancellationToken cancellationToken)
    {
        return Ok(await _service.ListarAsync(estado, cancellationToken));
    }

    // ------------------------------------------------------------
    // PATCH /api/oportunidades/{id}/estado   -> cambiar estado  (solo Editor)
    // Body: { "estado": "EnSeguimiento" }
    // Respuesta: 200 OK, 404 si no existe, 409 si el cambio no se permite
    //            o si otra petición la modificó al mismo tiempo.
    // ------------------------------------------------------------
    // PATCH = modificar solo una parte del recurso (aquí, solo el estado).
    [HttpPatch("{id}/estado")]
    [Authorize(Policy = Politicas.Escritura)]
    [Consumes("application/json")]
    [ProducesResponseType(typeof(OportunidadResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OportunidadResponse>> ActualizarEstado(int id, [FromBody] ActualizarEstadoRequest request, CancellationToken cancellationToken)
    {
        return Ok(await _service.ActualizarEstadoAsync(id, request, cancellationToken));
    }
}
