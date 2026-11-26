namespace Oportunidades.Application.DTOs;

// DTO = "Data Transfer Object" (objeto para transportar datos). Es la
// forma del JSON que manda el cliente. Para PATCH /api/oportunidades/{id}/estado
// el cliente manda algo así:   { "estado": "EnSeguimiento" }
//
// "record" es una clase corta que solo guarda datos.
// "string?" = texto que puede venir vacío (null). El "?" significa "opcional".
//
// ¿Por qué string y no EstadoOportunidad? Si fuera el enum y el cliente
// mandara "Cancelada", .NET fallaría antes de llegar a nuestro código con
// un mensaje poco claro. Recibiéndolo como texto, nosotros lo validamos y
// respondemos un 400 con un mensaje que dice cuáles estados son válidos.
// El estado llega como string para poder validar y regresar 400 si no existe
public sealed record ActualizarEstadoRequest(string? Estado);
