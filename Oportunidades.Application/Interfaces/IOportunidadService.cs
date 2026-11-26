using Oportunidades.Application.DTOs;

namespace Oportunidades.Application.Interfaces;

// Contrato del "servicio": las 4 operaciones que el controller puede pedir.
// Cada una corresponde a un endpoint de la prueba técnica:
//   CrearAsync            -> POST  /api/oportunidades
//   ObtenerPorIdAsync     -> GET   /api/oportunidades/{id}
//   ListarAsync           -> GET   /api/oportunidades?estado=...
//   ActualizarEstadoAsync -> PATCH /api/oportunidades/{id}/estado
//
// El controller depende de esta interface y no de la clase concreta
// (OportunidadService). Program.cs / ServiceCollectionExtensions dice
// cuál clase usar. Eso es la "inyección de dependencias" que pide la prueba.
public interface IOportunidadService
{
    Task<OportunidadResponse> CrearAsync(CrearOportunidadRequest request, CancellationToken cancellationToken);

    Task<OportunidadResponse> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);

    Task<IReadOnlyList<OportunidadResponse>> ListarAsync(string? estado, CancellationToken cancellationToken);

    Task<OportunidadResponse> ActualizarEstadoAsync(int id, ActualizarEstadoRequest request, CancellationToken cancellationToken);
}
