using FluentAssertions;
using Oportunidades.Domain.Entities;
using Oportunidades.Domain.Enums;
using Oportunidades.Domain.Exceptions;

namespace Oportunidades.Tests.Unit;

// Pruebas UNITARIAS de las reglas de cambio de estado (lo pide la prueba
// técnica en el punto 6: "transiciones permitidas y rechazadas").
// No usan base de datos ni HTTP: solo la clase Oportunidad del dominio.
public class OportunidadTransicionesTests
{
    // Ayudante: crea una oportunidad de prueba en el estado que se pida.
    private static Oportunidad CrearEn(EstadoOportunidad estado) =>
        new(1, "Proyecto", "Cliente", 100m, estado, DateTime.UtcNow);

    // [Theory] + [InlineData] = la misma prueba se corre una vez por cada
    // [InlineData]. Cada renglón es (estado actual, estado nuevo).
    // Aquí van las 3 transiciones PERMITIDAS.
    [Theory]
    [InlineData(EstadoOportunidad.Nueva, EstadoOportunidad.EnSeguimiento)]
    [InlineData(EstadoOportunidad.EnSeguimiento, EstadoOportunidad.Ganada)]
    [InlineData(EstadoOportunidad.EnSeguimiento, EstadoOportunidad.Perdida)]
    public void TransicionPermitida_CambiaElEstado(EstadoOportunidad actual, EstadoOportunidad nuevo)
    {
        var oportunidad = CrearEn(actual);

        var cambio = oportunidad.CambiarEstado(nuevo);

        // Debe indicar que sí cambió, y el estado debe ser el nuevo.
        cambio.Should().BeTrue();
        oportunidad.Estado.Should().Be(nuevo);
    }

    // Transiciones NO permitidas (saltarse pasos, regresar, o salir de un estado final).
    [Theory]
    [InlineData(EstadoOportunidad.Nueva, EstadoOportunidad.Ganada)]            // se salta EnSeguimiento
    [InlineData(EstadoOportunidad.Nueva, EstadoOportunidad.Perdida)]           // se salta EnSeguimiento
    [InlineData(EstadoOportunidad.EnSeguimiento, EstadoOportunidad.Nueva)]     // no se puede regresar
    [InlineData(EstadoOportunidad.Ganada, EstadoOportunidad.EnSeguimiento)]    // Ganada es final
    [InlineData(EstadoOportunidad.Ganada, EstadoOportunidad.Perdida)]          // Ganada es final
    [InlineData(EstadoOportunidad.Perdida, EstadoOportunidad.Nueva)]           // Perdida es final
    public void TransicionNoPermitida_LanzaExcepcion(EstadoOportunidad actual, EstadoOportunidad nuevo)
    {
        var oportunidad = CrearEn(actual);

        // "() => ..." guarda la acción sin ejecutarla, para que la prueba
        // pueda comprobar que lanza un error.
        var accion = () => oportunidad.CambiarEstado(nuevo);

        // Debe lanzar el error, y el estado debe quedar como estaba.
        accion.Should().Throw<TransicionEstadoInvalidaException>();
        oportunidad.Estado.Should().Be(actual);
    }

    // Pedir el mismo estado que ya tiene no es error: simplemente no cambia nada.
    [Fact]
    public void MismoEstado_NoCambiaNada()
    {
        var oportunidad = CrearEn(EstadoOportunidad.Ganada);

        var cambio = oportunidad.CambiarEstado(EstadoOportunidad.Ganada);

        cambio.Should().BeFalse();
        oportunidad.Estado.Should().Be(EstadoOportunidad.Ganada);
    }
}
