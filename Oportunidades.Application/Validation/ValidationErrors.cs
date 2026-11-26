namespace Oportunidades.Application.Validation;

// La "bolsa" donde se van juntando los errores de validación.
// Uso típico (ver OportunidadValidator):
//   var errors = new ValidationErrors();      // bolsa vacía
//   errors.Add("nombre", "Es obligatorio");   // meter un error
//   errors.ThrowIfAny();                      // si hay algo, lanzar todo junto
//
// Junta todos los errores para regresarlos juntos y no uno por uno
public sealed class ValidationErrors
{
    // Diccionario: clave = nombre del campo, valor = lista de mensajes de ese campo.
    // Un mismo campo puede tener varios errores (ej. monto negativo Y con 3 decimales).
    private readonly Dictionary<string, List<string>> _errors = new();

    // true si la bolsa tiene al menos un error.
    public bool HasErrors => _errors.Count > 0;

    public void Add(string field, string message)
    {
        // TryGetValue busca la lista de ese campo. Si todavía no existe
        // (primer error de ese campo), se crea una lista vacía y se guarda.
        if (!_errors.TryGetValue(field, out var messages))
        {
            messages = new List<string>();
            _errors[field] = messages;
        }

        // Agrega el mensaje a la lista del campo.
        messages.Add(message);
    }

    // Si hay errores, lanza RequestValidationException con todos (-> 400).
    // Si no hay, no hace nada y el código sigue normal.
    // El .ToDictionary(...) solo convierte las listas a arreglos (string[]),
    // que es el formato que espera la excepción.
    public void ThrowIfAny()
    {
        if (HasErrors)
            throw new RequestValidationException(_errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
    }
}
