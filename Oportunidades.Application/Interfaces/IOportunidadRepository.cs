using Oportunidades.Domain.Entities;
using Oportunidades.Domain.Enums;

namespace Oportunidades.Application.Interfaces;

// Una "interface" es un contrato: dice QUÉ se puede hacer, pero no CÓMO.
// Es como un enchufe: el servicio sabe que puede "conectarse" a algo que
// crea, consulta, lista y actualiza oportunidades, sin saber si detrás
// hay SQL Server, un archivo o datos falsos.
//
// ¿Quién cumple este contrato?
//   - En la vida real: OportunidadRepository (proyecto Infrastructure),
//     que llama a los stored procedures de SQL Server.
//   - En las pruebas unitarias: un "Mock" (un repositorio falso) para
//     probar el servicio sin base de datos (ver OportunidadServiceTests).
//
// Sobre los tipos raros que aparecen:
//   - Task<...>  = la operación es "asíncrona": tarda (va a la base de datos)
//                  y mientras espera, el servidor puede atender a otros.
//   - Oportunidad? = puede regresar una oportunidad o null (no existe).
//   - CancellationToken = permite cancelar la operación si el cliente se
//                  desconecta a medio camino. Se pasa de mano en mano.
public interface IOportunidadRepository
{
    Task<Oportunidad> CrearAsync(string nombre, string cliente, decimal montoEstimado, CancellationToken cancellationToken);

    Task<Oportunidad?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken);

    // estado con "?" = el filtro es opcional; null significa "todas".
    Task<IReadOnlyList<Oportunidad>> ListarAsync(EstadoOportunidad? estado, CancellationToken cancellationToken);

    // Regresa false si no se actualizó nada (el estado en la BD ya no era estadoEsperado)
    Task<bool> ActualizarEstadoAsync(int id, EstadoOportunidad estadoEsperado, EstadoOportunidad nuevoEstado, CancellationToken cancellationToken);
}
