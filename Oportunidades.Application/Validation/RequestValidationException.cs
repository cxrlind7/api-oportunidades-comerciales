namespace Oportunidades.Application.Validation;

// El error que se lanza cuando los datos de entrada están mal.
// GlobalExceptionHandler lo atrapa y responde 400 Bad Request.
//
// "Errors" es un diccionario: a cada nombre de campo le corresponde una
// lista de mensajes. Ejemplo de lo que termina viendo el cliente:
//   "errors": {
//     "nombre":        ["El nombre es obligatorio."],
//     "montoEstimado": ["El monto debe ser mayor a 0."]
//   }
// Así se cumple lo que pide la prueba: "identifica los campos que deben corregirse".
// Se regresa como 400. Errors tiene los mensajes por campo.
public class RequestValidationException : Exception
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("Hay datos inválidos en la petición.")
    {
        Errors = errors;
    }
}
