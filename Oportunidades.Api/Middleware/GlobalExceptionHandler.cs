// =====================================================================
// MANEJO GLOBAL DE ERRORES: un solo lugar que traduce errores a HTTP
// =====================================================================
// En lugar de poner try/catch en cada endpoint, las capas de abajo
// simplemente LANZAN errores con nombre, y todos "caen" aquí.
// Este archivo decide qué código HTTP responder:
//
//   Error lanzado                        ->  Respuesta HTTP
//   ----------------------------------------------------------------
//   RequestValidationException           ->  400 Bad Request (con los campos)
//   NotFoundException                    ->  404 Not Found
//   ConflictException (y sus hijas)      ->  409 Conflict
//   Cualquier otro error inesperado      ->  500 Internal Server Error
//
// La prueba (punto 4) pide: usar ProblemDetails en 400/404/409/500, y en
// el 500 registrar el detalle internamente (log) pero al cliente darle
// solo un mensaje genérico (para no revelar detalles internos).
// =====================================================================

using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Oportunidades.Application.Validation;
using Oportunidades.Domain.Exceptions;

namespace Oportunidades.Api.Middleware;

// Aquí caen todas las excepciones y se convierten a ProblemDetails:
// validación = 400, no existe = 404, conflicto = 409, cualquier otra = 500
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetailsService; // escribe la respuesta
    private readonly ProblemDetailsFactory _problemDetailsFactory;  // arma el objeto de error
    private readonly ILogger<GlobalExceptionHandler> _logger;       // escribe en el log

    public GlobalExceptionHandler(
        IProblemDetailsService problemDetailsService,
        ProblemDetailsFactory problemDetailsFactory,
        ILogger<GlobalExceptionHandler> logger)
    {
        _problemDetailsService = problemDetailsService;
        _problemDetailsFactory = problemDetailsFactory;
        _logger = logger;
    }

    // ASP.NET llama a este método cada vez que ocurre una excepción.
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        // "switch" por tipo de error: revisa de qué tipo es la excepción y
        // elige la respuesta. "e" es la excepción ya convertida a ese tipo.
        var problem = exception switch
        {
            RequestValidationException e => CrearProblemaValidacion(httpContext, e),

            NotFoundException e => _problemDetailsFactory.CreateProblemDetails(
                httpContext, StatusCodes.Status404NotFound, "No encontrado", detail: e.Message),

            ConflictException e => _problemDetailsFactory.CreateProblemDetails(
                httpContext, StatusCodes.Status409Conflict, "Conflicto", detail: e.Message),

            _ => null // "_" = cualquier otro tipo: no lo conocemos
        };

        // Error desconocido = un bug o una falla (ej. la base de datos se cayó).
        if (problem is null)
        {
            // el error completo solo va al log, al cliente le mando un mensaje general
            _logger.LogError(exception, "Error no controlado en {Method} {Path}",
                httpContext.Request.Method, httpContext.Request.Path);

            problem = _problemDetailsFactory.CreateProblemDetails(
                httpContext,
                StatusCodes.Status500InternalServerError,
                "Error interno",
                detail: "Ocurrió un error, intenta más tarde.");
        }

        // Datos finales de la respuesta: la URL que falló y el código HTTP.
        problem.Instance = httpContext.Request.Path;
        httpContext.Response.StatusCode = problem.Status!.Value;

        // Escribe el JSON de error en la respuesta. Regresa true = "ya lo manejé".
        return await _problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception
        });
    }

    // Convierte la lista de errores de validación al formato estándar
    // ValidationProblemDetails, que tiene la sección "errors" por campo.
    private ValidationProblemDetails CrearProblemaValidacion(HttpContext httpContext, RequestValidationException exception)
    {
        var modelState = new ModelStateDictionary();
        // Dos ciclos anidados: por cada campo, por cada mensaje de ese campo.
        foreach (var (campo, mensajes) in exception.Errors)
        foreach (var mensaje in mensajes)
            modelState.AddModelError(campo, mensaje);

        return _problemDetailsFactory.CreateValidationProblemDetails(
            httpContext,
            modelState,
            StatusCodes.Status400BadRequest,
            title: exception.Message);
    }
}
