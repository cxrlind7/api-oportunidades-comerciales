using Oportunidades.Domain.Enums;

namespace Oportunidades.Domain.Exceptions;

// Se lanza cuando se pide un cambio de estado que las reglas no permiten,
// por ejemplo: Nueva -> Ganada (se saltó EnSeguimiento) o
// Ganada -> Perdida (Ganada es final).
//
// La lanza Oportunidad.CambiarEstado(). Como hereda de ConflictException,
// el cliente recibe un 409 Conflict con el mensaje
// "No se puede cambiar de Nueva a Ganada."
public class TransicionEstadoInvalidaException : ConflictException
{
    // Guarda de dónde a dónde se quiso cambiar, por si alguien necesita
    // saberlo (por ejemplo las pruebas o un log).
    public EstadoOportunidad EstadoActual { get; }
    public EstadoOportunidad EstadoSolicitado { get; }

    public TransicionEstadoInvalidaException(EstadoOportunidad estadoActual, EstadoOportunidad estadoSolicitado)
        : base($"No se puede cambiar de {estadoActual} a {estadoSolicitado}.")
    {
        EstadoActual = estadoActual;
        EstadoSolicitado = estadoSolicitado;
    }
}
