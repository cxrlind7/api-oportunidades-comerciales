namespace Oportunidades.Domain.Enums;

// Un "enum" (enumeración) es una lista cerrada de opciones con nombre.
// En lugar de usar textos sueltos como "ganada", "Ganada " o "GANADA"
// (que se prestan a errores de dedo), el código usa
// EstadoOportunidad.Ganada y el compilador avisa si alguien escribe mal.
//
// Son exactamente los 4 estados que pide la prueba técnica.
// Por dentro C# los numera 0, 1, 2, 3, pero en la base de datos y en el
// JSON se guardan/muestran como texto ("Nueva", "EnSeguimiento", ...).
public enum EstadoOportunidad
{
    Nueva,          // estado inicial de toda oportunidad
    EnSeguimiento,  // se está trabajando con el cliente
    Ganada,         // final: se cerró la venta
    Perdida         // final: no se cerró la venta
}
