namespace Oportunidades.Application.DTOs;

// Forma del JSON que manda el cliente para crear (POST /api/oportunidades):
//   { "nombre": "ERP", "cliente": "ACME", "montoEstimado": 2500.50 }
//
// Solo trae los 3 datos que el usuario captura. El Id, Estado y Fecha
// los pone el sistema, por eso no vienen aquí.
//
// Todos llevan "?" (pueden venir vacíos). ¿Por qué? Si montoEstimado fuera
// "decimal" sin "?", cuando el cliente NO lo manda, C# lo pondría en 0 solo
// y no sabríamos si el cliente mandó 0 o si se le olvidó. Con "decimal?"
// queda en null y podemos responder "El monto es obligatorio".
// Todo es nullable para poder decir qué campo falta en vez de recibir valores por defecto
public sealed record CrearOportunidadRequest(string? Nombre, string? Cliente, decimal? MontoEstimado);
