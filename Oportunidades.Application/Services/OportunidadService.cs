// =====================================================================
// EL SERVICIO: el "gerente" que coordina cada operación
// =====================================================================
// Cada método sigue los mismos pasos:
//   1) Validar lo que mandó el cliente (OportunidadValidator).
//      Si algo está mal, el validador lanza un error -> 400 Bad Request.
//   2) Pedirle al repositorio que lea/escriba en la base de datos.
//   3) Convertir el resultado al formato de respuesta (OportunidadResponse).
//
// El servicio NO sabe de HTTP (no conoce 200, 404...) ni de SQL. Solo
// lanza errores con nombre (NotFoundException, ConflictException...) y
// GlobalExceptionHandler los traduce a códigos HTTP.
//
// "async / await": las operaciones con la base tardan. "await" significa
// "espera a que termine esto y luego sigue con la siguiente línea",
// sin bloquear el servidor mientras tanto.
// =====================================================================

using Oportunidades.Application.DTOs;
using Oportunidades.Application.Interfaces;
using Oportunidades.Application.Validation;
using Oportunidades.Domain.Exceptions;

namespace Oportunidades.Application.Services;

// ": IOportunidadService" = esta clase cumple el contrato IOportunidadService.
public sealed class OportunidadService : IOportunidadService
{
    // Texto que se usa en el mensaje de "no encontrado".
    // "const" = valor fijo que nunca cambia.
    private const string Recurso = "la oportunidad";

    // El repositorio con el que se habla con la base de datos.
    // "readonly" = se asigna una vez (en el constructor) y no cambia.
    private readonly IOportunidadRepository _repository;

    // Inyección de dependencias: el servicio no crea su propio repositorio,
    // se lo "entregan" ya hecho al construirlo. ASP.NET lo hace solo,
    // según lo registrado en ServiceCollectionExtensions.cs.
    // En las pruebas se le entrega un repositorio falso.
    public OportunidadService(IOportunidadRepository repository)
    {
        _repository = repository;
    }

    // ---------------- POST: crear ----------------
    public async Task<OportunidadResponse> CrearAsync(CrearOportunidadRequest request, CancellationToken cancellationToken)
    {
        // Valida y, si todo está bien, regresa los 3 valores ya limpios
        // (sin espacios al inicio/final). Si algo está mal, lanza error aquí
        // y las siguientes líneas ya no se ejecutan.
        // La sintaxis (a, b, c) = ... separa los 3 valores en 3 variables.
        var (nombre, cliente, monto) = OportunidadValidator.ValidarCreacion(request);

        var creada = await _repository.CrearAsync(nombre, cliente, monto, cancellationToken);
        return OportunidadResponse.FromEntity(creada);
    }

    // ---------------- GET por id ----------------
    public async Task<OportunidadResponse> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        // El id debe ser mayor a 0; si no -> 400.
        OportunidadValidator.ValidarId(id);

        // El operador "??" se lee "y si eso es null, entonces...".
        // Si el repositorio no encontró nada (null), lanzamos NotFound -> 404.
        var oportunidad = await _repository.ObtenerPorIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(Recurso, id);

        return OportunidadResponse.FromEntity(oportunidad);
    }

    // ---------------- GET listado ----------------
    public async Task<IReadOnlyList<OportunidadResponse>> ListarAsync(string? estado, CancellationToken cancellationToken)
    {
        // Convierte el texto del filtro (ej. "Ganada") al enum.
        // Si no hay filtro regresa null (= todas). Si el texto no es un
        // estado válido lanza error -> 400.
        var filtro = OportunidadValidator.ValidarFiltroEstado(estado);

        var oportunidades = await _repository.ListarAsync(filtro, cancellationToken);

        // .Select(...) = "a cada elemento de la lista aplícale esta función".
        // Aquí convierte cada Oportunidad en OportunidadResponse.
        // .ToList() = junta los resultados en una lista nueva.
        return oportunidades.Select(OportunidadResponse.FromEntity).ToList();
    }

    // ---------------- PATCH: cambiar estado ----------------
    // Es la operación más delicada. Pasos:
    //   1) Validar id y estado nuevo                        (400 si mal)
    //   2) Leer la oportunidad de la base                   (404 si no existe)
    //   3) Aplicar la regla de negocio en el dominio        (409 si no se permite)
    //   4) Guardar SOLO si nadie la cambió mientras tanto   (409 si sí la cambiaron)
    public async Task<OportunidadResponse> ActualizarEstadoAsync(int id, ActualizarEstadoRequest request, CancellationToken cancellationToken)
    {
        // Paso 1
        var nuevoEstado = OportunidadValidator.ValidarCambioEstado(id, request);

        // Paso 2
        var oportunidad = await _repository.ObtenerPorIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(Recurso, id);

        // Anotamos el estado tal como estaba en la base al leerla.
        // Lo necesitamos en el paso 4 para la protección de concurrencia.
        // guardo el estado que leí para mandarlo al SP
        var estadoPersistido = oportunidad.Estado;

        // Paso 3: CambiarEstado aplica las reglas (Nueva -> EnSeguimiento, etc.).
        //   - Si la transición no se permite, lanza error -> 409.
        //   - Si es el mismo estado, regresa false: respondemos tal cual,
        //     sin tocar la base (lo pide la prueba).
        // si es el mismo estado no hago nada en la BD
        if (!oportunidad.CambiarEstado(nuevoEstado))
            return OportunidadResponse.FromEntity(oportunidad);

        // Paso 4: le decimos al SP "cambia a nuevoEstado SOLO si en la base
        // sigue estando en estadoPersistido". Si entre el paso 2 y este paso
        // otra persona la cambió, el SP no actualiza nada (regresa false).
        // si alguien lo cambió mientras tanto, el SP no actualiza nada y regreso 409
        var actualizado = await _repository.ActualizarEstadoAsync(id, estadoPersistido, nuevoEstado, cancellationToken);
        if (!actualizado)
            throw new ConcurrencyConflictException("La oportunidad", id);

        return OportunidadResponse.FromEntity(oportunidad);
    }
}
