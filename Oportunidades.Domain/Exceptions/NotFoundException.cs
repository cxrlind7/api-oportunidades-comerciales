namespace Oportunidades.Domain.Exceptions;

// Error de "no existe". Se lanza cuando se busca una oportunidad por Id
// y la base de datos no regresa nada. GlobalExceptionHandler lo convierte
// en 404 Not Found (lo pide la prueba para GET /{id} y PATCH /{id}/estado).
//
// Ejemplo de mensaje: "No se encontró la oportunidad con id 15."
// 404
public class NotFoundException : Exception
{
    public NotFoundException(string recurso, object id)
        : base($"No se encontró {recurso} con id {id}.")
    {
    }
}
