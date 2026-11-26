using System.Globalization;
using FluentAssertions;
using Oportunidades.Application.DTOs;
using Oportunidades.Application.Validation;

namespace Oportunidades.Tests.Unit;

// Pruebas UNITARIAS del validador (sin base de datos ni HTTP).
public class OportunidadValidatorTests
{
    // Los espacios al inicio y al final se deben quitar.
    [Fact]
    public void Crear_QuitaEspaciosDeNombreYCliente()
    {
        var resultado = OportunidadValidator.ValidarCreacion(new CrearOportunidadRequest("  ERP  ", " ACME ", 1500.50m));

        resultado.Should().Be(("ERP", "ACME", 1500.50m));
    }

    // Montos inválidos: cero, negativo y con 3 decimales.
    // Van como texto y se convierten con decimal.Parse porque los atributos
    // [InlineData] de C# no aceptan valores decimal directamente.
    // CultureInfo.InvariantCulture = usar el punto "." como separador decimal
    // sin importar la configuración regional de la computadora.
    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("10.123")]
    public void Crear_MontoInvalido_Falla(string monto)
    {
        var request = new CrearOportunidadRequest("ERP", "ACME", decimal.Parse(monto, CultureInfo.InvariantCulture));

        var accion = () => OportunidadValidator.ValidarCreacion(request);

        // Debe lanzar el error de validación y señalar el campo montoEstimado.
        accion.Should().Throw<RequestValidationException>()
            .Which.Errors.Should().ContainKey("montoEstimado");
    }
}
