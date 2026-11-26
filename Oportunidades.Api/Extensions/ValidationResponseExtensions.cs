// =====================================================================
// PERSONALIZAR EL 400 "AUTOMÁTICO" DE ASP.NET
// =====================================================================
// Hay dos tipos de errores 400 en esta API:
//
//   a) Los NUESTROS: el JSON está bien formado pero los datos no cumplen
//      las reglas (nombre vacío, monto negativo...). Los genera
//      OportunidadValidator y los responde GlobalExceptionHandler.
//
//   b) Los AUTOMÁTICOS de ASP.NET: el JSON ni siquiera se puede leer.
//      Ejemplos: falta una llave "}", se manda "abc" en montoEstimado, o
//      la URL trae /api/oportunidades/hola (id que no es número).
//      Esto falla ANTES de llegar a nuestro código.
//
// Por defecto, (b) responde con mensajes en inglés y nombres raros como
// "$.montoEstimado". Este archivo cambia ese formato para que se parezca
// a (a): mismo título, campos en minúscula y mensajes en español.
// =====================================================================

using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace Oportunidades.Api.Extensions;

public static class ValidationResponseExtensions
{
    // Nombre del "campo" que se usa cuando el problema es el body completo.
    private const string CampoCuerpo = "body";

    // Cambia el 400 automático de [ApiController] (JSON mal escrito, tipo incorrecto, id que no es número)
    // para que use los mismos nombres de campo que mis validaciones
    public static IServiceCollection ConfigureValidationResponses(this IServiceCollection services)
    {
        // "Cuando el modelo sea inválido, usa MI función CrearRespuesta".
        services.Configure<ApiBehaviorOptions>(options =>
            options.InvalidModelStateResponseFactory = CrearRespuesta);

        return services;
    }

    private static IActionResult CrearRespuesta(ActionContext context)
    {
        // Nombres de los parámetros que vienen del body en este endpoint
        // (por ejemplo "request"). Sirve para reconocer errores del body completo.
        var parametrosCuerpo = context.ActionDescriptor.Parameters
            .Where(p => p.BindingInfo?.BindingSource == BindingSource.Body)
            .Select(p => p.Name)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        // "ModelState" es donde ASP.NET anota los errores al leer la petición.
        // Aquí se sacan las claves (nombres de campo) que tienen al menos un error.
        var conError = context.ModelState
            .Where(e => e.Value is { Errors.Count: > 0 })
            .Select(e => e.Key)
            .ToList();

        // Cuando un campo trae un tipo incorrecto, ASP.NET reporta DOS errores:
        // el del campo ("montoEstimado") y uno genérico de "el body es
        // obligatorio". El genérico confunde, así que si hay errores de
        // campos específicos, se omite el genérico.
        // cuando un campo trae un tipo incorrecto también sale "request is required", ese lo quito
        var hayErroresEspecificos = conError.Any(k => !EsErrorDeCuerpo(k, parametrosCuerpo));

        // Se arma una lista NUEVA de errores, ya limpia.
        var errores = new ModelStateDictionary();
        foreach (var clave in conError)
        {
            if (EsErrorDeCuerpo(clave, parametrosCuerpo))
            {
                // Solo se agrega el error del body si NO hay otros más específicos,
                // y solo una vez.
                if (!hayErroresEspecificos && !errores.ContainsKey(CampoCuerpo))
                    errores.AddModelError(CampoCuerpo, "El body es obligatorio y debe ser un JSON válido.");
                continue; // "continue" = salta al siguiente elemento del foreach
            }

            var campo = NormalizarCampo(clave);
            errores.AddModelError(campo, $"El valor de '{campo}' no es válido.");
        }

        // Crea la respuesta en formato estándar ValidationProblemDetails
        // (el que pide la prueba) con status 400.
        var factory = context.HttpContext.RequestServices.GetRequiredService<ProblemDetailsFactory>();
        var problem = factory.CreateValidationProblemDetails(
            context.HttpContext,
            errores,
            StatusCodes.Status400BadRequest,
            title: "Hay datos inválidos en la petición.");
        problem.Instance = context.HttpContext.Request.Path; // la URL que falló

        return new BadRequestObjectResult(problem)
        {
            ContentTypes = { "application/problem+json" }
        };
    }

    // ¿La clave se refiere al body completo y no a un campo en particular?
    // "" o "$" = la raíz del JSON; o el nombre del parámetro (ej. "request").
    private static bool EsErrorDeCuerpo(string clave, HashSet<string> parametrosCuerpo) =>
        clave is "" or "$" || parametrosCuerpo.Contains(clave);

    // Limpia el nombre del campo para que coincida con el JSON:
    //   quita el prefijo "$." y pone la primera letra en minúscula.
    // "$.montoEstimado" → "montoEstimado"; "Id" → "id"
    private static string NormalizarCampo(string clave)
    {
        var campo = clave.StartsWith("$.", StringComparison.Ordinal) ? clave[2..] : clave; // [2..] = desde el 3er carácter
        return campo.Length > 0 ? char.ToLowerInvariant(campo[0]) + campo[1..] : campo;
    }
}
