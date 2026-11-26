namespace Oportunidades.Domain.Exceptions;

// Clase "padre" de todos los errores que deben responder 409 Conflict.
// Hoy tiene dos "hijas":
//   - TransicionEstadoInvalidaException (ej. querer pasar de Nueva a Ganada)
//   - ConcurrencyConflictException      (alguien más la cambió primero)
//
// Ventaja: GlobalExceptionHandler solo pregunta "¿es un ConflictException?"
// y con eso cubre a las dos (y a cualquier otra que se agregue después).
//
// "abstract" = no se puede crear directamente; solo sirve como base.
// "protected" = solo las clases hijas pueden usar este constructor.
// Base para los errores que se regresan como 409
public abstract class ConflictException : Exception
{
    protected ConflictException(string message) : base(message)
    {
    }
}
