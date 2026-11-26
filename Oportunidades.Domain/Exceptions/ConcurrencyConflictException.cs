namespace Oportunidades.Domain.Exceptions;

// Una "excepción" es un error que el programa "lanza" (throw) para decir
// "no puedo continuar". El error viaja hacia arriba hasta que alguien lo
// atrapa; en este proyecto lo atrapa GlobalExceptionHandler y lo convierte
// en una respuesta HTTP.
//
// Esta en particular se lanza cuando dos peticiones intentan cambiar la
// misma oportunidad al mismo tiempo y la nuestra llegó tarde (el SP
// sp_Oportunidades_ActualizarEstado regresó 0 filas afectadas).
//
// ": ConflictException" = "hereda de" ConflictException. Es decir, ES un
// tipo de conflicto, y por eso termina como 409 Conflict automáticamente.
// Cuando otra petición cambió el registro antes que nosotros
public class ConcurrencyConflictException : ConflictException
{
    // ": base(...)" pasa el mensaje de error a la clase padre (ConflictException).
    // El $"..." permite meter variables dentro del texto: {recurso} y {id}.
    public ConcurrencyConflictException(string recurso, object id)
        : base($"{recurso} {id} fue modificada por otra petición, vuelve a intentarlo.")
    {
    }
}
