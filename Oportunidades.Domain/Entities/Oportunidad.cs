// =====================================================================
// CAPA DE DOMINIO: la "Oportunidad" y sus reglas de negocio
// =====================================================================
// El proyecto está dividido en 4 capas (como pisos de un edificio):
//   - Api            -> recibe las peticiones HTTP y responde (la "recepción").
//   - Application    -> valida datos y coordina los pasos (el "gerente").
//   - Domain (ESTE)  -> las reglas del negocio puras (el "reglamento").
//   - Infrastructure -> habla con SQL Server (el "archivo / bodega").
//
// Domain es el centro: no sabe nada de HTTP ni de SQL Server, solo de
// las reglas. Por eso es fácil de probar (ver OportunidadTransicionesTests).
//
// Una "clase" es como un molde: describe qué datos tiene una oportunidad
// (Id, Nombre, ...) y qué se puede hacer con ella (CambiarEstado).
// =====================================================================

using Oportunidades.Domain.Enums;
using Oportunidades.Domain.Exceptions;

namespace Oportunidades.Domain.Entities;

public class Oportunidad
{
    // Propiedades = los datos de cada oportunidad (las columnas de la tabla).
    // "{ get; }" = se pueden LEER desde fuera, pero no cambiar. Una vez
    // creada la oportunidad, su nombre, cliente, etc. ya no se modifican.
    public int Id { get; }
    public string Nombre { get; }
    public string Cliente { get; }
    public decimal MontoEstimado { get; }

    // "private set" = el estado SÍ puede cambiar, pero solo desde dentro
    // de esta clase (con el método CambiarEstado de abajo). Así nadie puede
    // saltarse las reglas haciendo "oportunidad.Estado = Ganada" directo.
    public EstadoOportunidad Estado { get; private set; }
    public DateTime FechaCreacionUtc { get; }

    // Constructor: es el "formulario" que se llena para crear un objeto
    // Oportunidad. Recibe todos los datos y los guarda en las propiedades.
    // Se usa cuando el repositorio lee una fila de la base de datos.
    public Oportunidad(
        int id,
        string nombre,
        string cliente,
        decimal montoEstimado,
        EstadoOportunidad estado,
        DateTime fechaCreacionUtc)
    {
        Id = id;
        Nombre = nombre;
        Cliente = cliente;
        MontoEstimado = montoEstimado;
        Estado = estado;
        FechaCreacionUtc = fechaCreacionUtc;
    }

    // ---------------------------------------------------------------
    // CambiarEstado: intenta mover la oportunidad a un estado nuevo.
    // ---------------------------------------------------------------
    // Tres resultados posibles:
    //   1) Pide el MISMO estado que ya tiene  -> no hace nada, regresa false.
    //      (La prueba dice: "Repetir el estado actual devuelve la
    //       oportunidad sin modificarla".)
    //   2) Pide un cambio NO permitido        -> lanza un error (excepción).
    //      Más adelante ese error se convierte en un 409 Conflict.
    //   3) Pide un cambio permitido           -> cambia el estado, regresa true.
    //
    // "bool" = el método regresa verdadero (true) o falso (false).
    // Regresa false si es el mismo estado (no cambia nada) y true si sí cambió.
    // Si la transición no se permite lanza TransicionEstadoInvalidaException.
    public bool CambiarEstado(EstadoOportunidad nuevoEstado)
    {
        // Caso 1: es el mismo estado. "return" termina el método aquí.
        if (nuevoEstado == Estado)
            return false;

        // Caso 2: el "!" significa "NO". Se lee: "si NO es transición
        // permitida, lanza (throw) el error". El throw también termina el método.
        if (!EsTransicionPermitida(Estado, nuevoEstado))
            throw new TransicionEstadoInvalidaException(Estado, nuevoEstado);

        // Caso 3: si llegamos hasta aquí, el cambio sí es válido.
        Estado = nuevoEstado;
        return true;
    }

    // ---------------------------------------------------------------
    // EsTransicionPermitida: la tabla de reglas de cambio de estado.
    // ---------------------------------------------------------------
    // Diagrama de lo que permite la prueba:
    //
    //     Nueva ──► EnSeguimiento ──► Ganada   (final)
    //                         └─────► Perdida  (final)
    //
    // El "switch" compara la pareja (estado actual, estado nuevo) contra
    // cada renglón. Si coincide con uno de los 3 permitidos regresa true.
    // El "_" significa "cualquier otra combinación" -> false (no permitida).
    // Por eso Ganada y Perdida son finales: no hay ningún renglón que
    // empiece con ellas.
    // Nueva -> EnSeguimiento -> Ganada o Perdida
    public static bool EsTransicionPermitida(EstadoOportunidad actual, EstadoOportunidad nuevo) =>
        (actual, nuevo) switch
        {
            (EstadoOportunidad.Nueva, EstadoOportunidad.EnSeguimiento) => true,
            (EstadoOportunidad.EnSeguimiento, EstadoOportunidad.Ganada) => true,
            (EstadoOportunidad.EnSeguimiento, EstadoOportunidad.Perdida) => true,
            _ => false
        };
}
