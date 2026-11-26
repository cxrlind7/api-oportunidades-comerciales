using Oportunidades.Domain.Entities;
using Oportunidades.Domain.Enums;

namespace Oportunidades.Application.DTOs;

// Forma del JSON que la API RESPONDE al cliente. Ejemplo:
//   {
//     "id": 1, "nombre": "ERP", "cliente": "ACME", "montoEstimado": 2500.50,
//     "estado": "Nueva", "fechaCreacionUtc": "2026-11-26T18:00:00Z"
//   }
//
// ¿Por qué no regresar directo la clase Oportunidad del dominio?
// Para separar "lo que guardamos" de "lo que mostramos". Si mañana el
// dominio agrega un dato interno, no se filtra al cliente por accidente.
public sealed record OportunidadResponse(
    int Id,
    string Nombre,
    string Cliente,
    decimal MontoEstimado,
    EstadoOportunidad Estado,
    DateTime FechaCreacionUtc)
{
    // Convierte una Oportunidad (dominio) en una OportunidadResponse (JSON).
    // Es solo copiar dato por dato. "static" = se llama sobre la clase,
    // sin necesidad de tener un objeto: OportunidadResponse.FromEntity(x).
    public static OportunidadResponse FromEntity(Oportunidad oportunidad) => new(
        oportunidad.Id,
        oportunidad.Nombre,
        oportunidad.Cliente,
        oportunidad.MontoEstimado,
        oportunidad.Estado,
        oportunidad.FechaCreacionUtc);
}
