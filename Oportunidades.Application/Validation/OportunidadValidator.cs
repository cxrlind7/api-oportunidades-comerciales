// =====================================================================
// VALIDACIONES: revisar que lo que manda el cliente tenga sentido
// =====================================================================
// La prueba técnica (punto 4) pide responder 400 Bad Request cuando los
// datos de entrada están mal, e indicar QUÉ campos hay que corregir.
//
// Estrategia de este archivo:
//   - Se crea una "bolsa" de errores (ValidationErrors).
//   - Se revisa campo por campo y cada problema se mete a la bolsa.
//   - Al final, si la bolsa tiene algo, se lanza UN solo error con TODOS
//     los problemas juntos (ThrowIfAny). Así el usuario ve de una vez
//     "falta el nombre" y "el monto debe ser mayor a 0", en lugar de
//     corregir uno, reenviar y descubrir el siguiente.
//
// "static class" = no se crean objetos de esta clase; sus métodos se
// llaman directo: OportunidadValidator.ValidarId(5).
// =====================================================================

using Oportunidades.Application.DTOs;
using Oportunidades.Domain.Enums;

namespace Oportunidades.Application.Validation;

// Validaciones de lo que llega a la API. Los nombres de campo van igual que en el JSON.
public static class OportunidadValidator
{
    // Límites que pide la prueba técnica (y que coinciden con la tabla SQL).
    public const int NombreMaxLength = 100;
    public const int ClienteMaxLength = 120;

    // El número más grande que cabe en DECIMAL(18,2):
    // 16 nueves enteros + 2 nueves decimales. Los "_" son solo para leerlo
    // mejor (como las comas en 1,000,000); C# los ignora. La "m" final
    // indica que es tipo decimal.
    // DECIMAL(18,2) = 16 enteros y 2 decimales
    public const decimal MontoMaximo = 9_999_999_999_999_999.99m;

    // Texto "Nueva, EnSeguimiento, Ganada, Perdida", armado a partir del enum.
    // Se usa en el mensaje de error para decirle al usuario qué valores sí sirven.
    private static readonly string EstadosValidos = string.Join(", ", Enum.GetNames<EstadoOportunidad>());

    // ---------------------------------------------------------------
    // Validación para CREAR. Si todo está bien, regresa los 3 datos limpios.
    // ---------------------------------------------------------------
    // Valida y regresa los textos ya con Trim
    public static (string Nombre, string Cliente, decimal MontoEstimado) ValidarCreacion(CrearOportunidadRequest request)
    {
        var errors = new ValidationErrors(); // la bolsa vacía

        // Revisa cada campo; si hay error lo mete a la bolsa.
        var nombre = ValidarTexto(request.Nombre, "nombre", NombreMaxLength, errors);
        var cliente = ValidarTexto(request.Cliente, "cliente", ClienteMaxLength, errors);
        ValidarMonto(request.MontoEstimado, errors);

        // Si la bolsa tiene errores, aquí se lanza la excepción (-> 400)
        // y la línea de abajo nunca se ejecuta.
        errors.ThrowIfAny();

        // Si llegamos aquí todo es válido. Los "!" le dicen al compilador
        // "confía en mí, ya revisé que no son null".
        return (nombre!, cliente!, request.MontoEstimado!.Value);
    }

    // Valida solo el id (para GET /{id}).
    public static void ValidarId(int id)
    {
        var errors = new ValidationErrors();
        ValidarId(id, errors);
        errors.ThrowIfAny();
    }

    // ---------------------------------------------------------------
    // Validación para CAMBIAR ESTADO: revisa el id de la URL y el estado del body.
    // ---------------------------------------------------------------
    // Valida id y estado juntos para regresar los dos errores si vienen mal
    public static EstadoOportunidad ValidarCambioEstado(int id, ActualizarEstadoRequest request)
    {
        var errors = new ValidationErrors();
        ValidarId(id, errors);

        // "default" = valor inicial temporal; se reemplaza si el texto es válido.
        EstadoOportunidad estado = default;

        // IsNullOrWhiteSpace = "no viene, viene vacío o solo trae espacios".
        if (string.IsNullOrWhiteSpace(request.Estado))
            errors.Add("estado", "El estado es obligatorio.");
        // Si sí viene, intentamos convertirlo; "out estado" significa que
        // TryParseEstado escribe el resultado en la variable estado.
        else if (!TryParseEstado(request.Estado, out estado))
            errors.Add("estado", MensajeEstadoInvalido(request.Estado));

        errors.ThrowIfAny();
        return estado;
    }

    // ---------------------------------------------------------------
    // Validación del filtro ?estado= del listado (es opcional).
    // ---------------------------------------------------------------
    // "EstadoOportunidad?" con "?" = puede regresar un estado o null.
    // Si no mandan filtro regresa null (todas)
    public static EstadoOportunidad? ValidarFiltroEstado(string? estado)
    {
        // Sin filtro -> null -> el SP regresa todas.
        if (string.IsNullOrEmpty(estado))
            return null;

        // Filtro válido -> regresa el estado convertido.
        if (TryParseEstado(estado, out var resultado))
            return resultado;

        // Filtro inválido (ej. "Cancelada") -> 400.
        var errors = new ValidationErrors();
        errors.Add("estado", MensajeEstadoInvalido(estado));
        errors.ThrowIfAny();
        return null; // nunca llega aquí (ThrowIfAny lanzó), pero C# exige un return
    }

    // ---------------------------------------------------------------
    // Convierte texto -> enum, sin importar mayúsculas ("ganada" sirve).
    // Regresa true si lo logró y deja el resultado en "estado".
    // ---------------------------------------------------------------
    // .NET ya trae Enum.TryParse, pero ese acepta números: "1" lo convertiría
    // en EnSeguimiento. La prueba pide rechazar estados desconocidos, así
    // que aquí se compara solo contra los NOMBRES de los estados.
    // No uso Enum.TryParse porque acepta números ("1") y eso no debería ser válido
    public static bool TryParseEstado(string? valor, out EstadoOportunidad estado)
    {
        estado = default;
        var nombre = valor?.Trim(); // "?." = si valor es null, no truena, solo da null
        if (string.IsNullOrEmpty(nombre))
            return false;

        // Recorre los 4 estados uno por uno y compara el nombre
        // ignorando mayúsculas/minúsculas (OrdinalIgnoreCase).
        foreach (var candidato in Enum.GetValues<EstadoOportunidad>())
        {
            if (string.Equals(candidato.ToString(), nombre, StringComparison.OrdinalIgnoreCase))
            {
                estado = candidato;
                return true; // lo encontró, termina
            }
        }

        return false; // ninguno coincidió
    }

    // ---------------------------------------------------------------
    // Funciones auxiliares ("private" = solo se usan dentro de este archivo)
    // ---------------------------------------------------------------

    // La prueba pide rechazar "identificadores no positivos" (0 o negativos).
    private static void ValidarId(int id, ValidationErrors errors)
    {
        if (id <= 0)
            errors.Add("id", "El id debe ser mayor a 0.");
    }

    // Sirve para nombre y cliente: quita espacios, revisa que no esté
    // vacío y que no pase del máximo. Regresa el texto ya sin espacios.
    // La prueba dice "máximo N caracteres DESPUÉS de quitar espacios al
    // inicio y al final", por eso primero se hace Trim y luego se mide.
    private static string? ValidarTexto(string? valor, string campo, int maxLength, ValidationErrors errors)
    {
        var texto = valor?.Trim(); // "  ERP  " -> "ERP"

        if (string.IsNullOrEmpty(texto))
            errors.Add(campo, $"El {campo} es obligatorio.");
        else if (texto.Length > maxLength)
            errors.Add(campo, $"El {campo} no puede tener más de {maxLength} caracteres.");

        return texto;
    }

    // Reglas del monto (prueba técnica): mayor que cero, máximo 2 decimales
    // y máximo 16 dígitos enteros.
    private static void ValidarMonto(decimal? monto, ValidationErrors errors)
    {
        if (monto is null)
        {
            errors.Add("montoEstimado", "El monto es obligatorio.");
            return; // sin monto no tiene caso revisar lo demás
        }

        if (monto <= 0)
            errors.Add("montoEstimado", "El monto debe ser mayor a 0.");

        if (monto > MontoMaximo)
            errors.Add("montoEstimado", "El monto no puede tener más de 16 dígitos enteros.");

        // Truco para saber si tiene más de 2 decimales: se redondea a 2
        // decimales y se compara con el original. Si cambió, es que tenía más.
        //   10.12  redondeado = 10.12  -> iguales     -> OK
        //   10.123 redondeado = 10.12  -> diferentes  -> error
        if (decimal.Round(monto.Value, 2) != monto.Value)
            errors.Add("montoEstimado", "El monto solo puede tener 2 decimales.");
    }

    // Ej.: "'Cancelada' no es un estado válido. Usa: Nueva, EnSeguimiento, Ganada, Perdida."
    private static string MensajeEstadoInvalido(string valor) =>
        $"'{valor}' no es un estado válido. Usa: {EstadosValidos}.";
}
