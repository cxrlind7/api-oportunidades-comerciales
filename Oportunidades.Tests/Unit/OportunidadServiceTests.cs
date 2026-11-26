using FluentAssertions;
using Moq;
using Oportunidades.Application.DTOs;
using Oportunidades.Application.Interfaces;
using Oportunidades.Application.Services;
using Oportunidades.Domain.Entities;
using Oportunidades.Domain.Enums;
using Oportunidades.Domain.Exceptions;

namespace Oportunidades.Tests.Unit;

// Prueba UNITARIA del servicio: se prueba el servicio solo, sin base de datos.
//
// ¿Cómo, si el servicio necesita un repositorio? Se usa un "Mock" (con la
// librería Moq): un repositorio FALSO al que se le dice exactamente qué
// responder. Así se puede simular una situación difícil de provocar de
// verdad, como dos personas cambiando el estado al mismo tiempo.
public class OportunidadServiceTests
{
    [Fact]
    public async Task CambiarEstado_SiOtraPeticionLoCambioAntes_LanzaConflicto()
    {
        var repository = new Mock<IOportunidadRepository>();

        // "Cuando pidan la oportunidad 1, regresa una que está EnSeguimiento".
        repository.Setup(r => r.ObtenerPorIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Oportunidad(1, "ERP", "ACME", 100m, EstadoOportunidad.EnSeguimiento, DateTime.UtcNow));

        // "Cuando intenten guardarla como Ganada, responde false" = simula que
        // otra petición ya la había cambiado (el SP actualizó 0 filas).
        // el SP no actualiza nada porque el estado ya cambió en la BD
        repository.Setup(r => r.ActualizarEstadoAsync(1, EstadoOportunidad.EnSeguimiento, EstadoOportunidad.Ganada, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        // Se crea el servicio REAL, pero con el repositorio falso.
        var service = new OportunidadService(repository.Object);

        // Se guarda la acción en una variable (sin ejecutarla todavía)...
        var accion = () => service.ActualizarEstadoAsync(1, new ActualizarEstadoRequest("Ganada"), default);

        // ...y se comprueba que al ejecutarla lance el error de concurrencia (-> 409).
        await accion.Should().ThrowAsync<ConcurrencyConflictException>();
    }
}
