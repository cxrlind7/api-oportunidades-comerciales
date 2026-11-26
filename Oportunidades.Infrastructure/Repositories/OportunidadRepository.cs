// =====================================================================
// EL REPOSITORIO: el único lugar que habla con SQL Server
// =====================================================================
// Cumple el contrato IOportunidadRepository. Cada método llama a uno de
// los 4 stored procedures de database/02_storedProcedures.sql, usando
// ADO.NET (la librería básica de .NET para bases de datos).
//
// Todos los métodos siguen la misma receta:
//   1) Crear la conexión.
//   2) Crear el "comando" que dice qué SP ejecutar.
//   3) Agregar los parámetros con su TIPO exacto (texto de 100, decimal 18,2...).
//      La prueba pide "parámetros tipados". Esto además evita inyección SQL,
//      porque los valores nunca se pegan como texto dentro del SQL.
//   4) Abrir la conexión y ejecutar.
//   5) Leer el resultado y convertirlo en objetos Oportunidad.
//
// Sobre "await using var ...": "using" garantiza que la conexión/comando se
// cierre y libere al terminar el método, aunque haya un error. Es como
// cerrar la llave del agua automáticamente al salir del baño.
// =====================================================================

using System.Data;
using Microsoft.Data.SqlClient;
using Oportunidades.Application.Interfaces;
using Oportunidades.Domain.Entities;
using Oportunidades.Domain.Enums;
using Oportunidades.Infrastructure.Persistence;

namespace Oportunidades.Infrastructure.Repositories;

// Todo se hace con stored procedures usando ADO.NET
public sealed class OportunidadRepository : IOportunidadRepository
{
    private readonly SqlConnectionFactory _connectionFactory;

    public OportunidadRepository(SqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    // ---------------- Crear (sp_Oportunidades_Crear) ----------------
    public async Task<Oportunidad> CrearAsync(string nombre, string cliente, decimal montoEstimado, CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory.Create();
        await using var command = CrearComando(connection, "dbo.sp_Oportunidades_Crear");

        // Cada parámetro: nombre (igual que en el SP), tipo SQL y tamaño, y el valor.
        command.Parameters.Add(new SqlParameter("@Nombre", SqlDbType.NVarChar, 100) { Value = nombre });
        command.Parameters.Add(new SqlParameter("@Cliente", SqlDbType.NVarChar, 120) { Value = cliente });
        command.Parameters.Add(new SqlParameter("@MontoEstimado", SqlDbType.Decimal) { Precision = 18, Scale = 2, Value = montoEstimado });

        await connection.OpenAsync(cancellationToken);

        // ExecuteReader = ejecutar y leer las filas que regrese.
        // El SP regresa la fila recién insertada (gracias al OUTPUT INSERTED).
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        // ReadAsync avanza a la siguiente fila; regresa false si no hay.
        // Aquí siempre debería haber una; si no, algo muy raro pasó (-> 500).
        if (!await reader.ReadAsync(cancellationToken))
            throw new InvalidOperationException("El SP de crear no regresó nada.");

        return Mapear(reader);
    }

    // ---------------- Consultar por id (sp_Oportunidades_ObtenerPorId) ----------------
    public async Task<Oportunidad?> ObtenerPorIdAsync(int id, CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory.Create();
        await using var command = CrearComando(connection, "dbo.sp_Oportunidades_ObtenerPorId");
        command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        // Operador ternario:  condición ? siVerdadero : siFalso
        // Si hay una fila la convierte en Oportunidad; si no, regresa null
        // (y el servicio lo convierte en 404).
        return await reader.ReadAsync(cancellationToken) ? Mapear(reader) : null;
    }

    // ---------------- Listar (sp_Oportunidades_Listar) ----------------
    public async Task<IReadOnlyList<Oportunidad>> ListarAsync(EstadoOportunidad? estado, CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory.Create();
        await using var command = CrearComando(connection, "dbo.sp_Oportunidades_Listar");
        command.Parameters.Add(ParametroEstado("@Estado", estado)); // null = sin filtro

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        // "while" = repetir mientras haya filas: lee una, la convierte,
        // la agrega a la lista, y vuelve a intentar con la siguiente.
        // Si no hubo ninguna, la lista queda vacía (lo que pide la prueba).
        var lista = new List<Oportunidad>();
        while (await reader.ReadAsync(cancellationToken))
            lista.Add(Mapear(reader));

        return lista;
    }

    // ---------------- Cambiar estado (sp_Oportunidades_ActualizarEstado) ----------------
    // Regresa true si se actualizó, false si otra petición se adelantó.
    public async Task<bool> ActualizarEstadoAsync(int id, EstadoOportunidad estadoEsperado, EstadoOportunidad nuevoEstado, CancellationToken cancellationToken)
    {
        await using var connection = _connectionFactory.Create();
        await using var command = CrearComando(connection, "dbo.sp_Oportunidades_ActualizarEstado");
        command.Parameters.Add(new SqlParameter("@Id", SqlDbType.Int) { Value = id });
        command.Parameters.Add(ParametroEstado("@EstadoEsperado", estadoEsperado));
        command.Parameters.Add(ParametroEstado("@NuevoEstado", nuevoEstado));

        await connection.OpenAsync(cancellationToken);

        // ExecuteScalar = ejecutar y leer UN solo valor (la primera columna
        // de la primera fila). Aquí es "FilasAfectadas" (0 o 1).
        var filasAfectadas = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));

        // 0 filas = alguien más cambió el estado antes
        return filasAfectadas == 1;
    }

    // ---------------- Ayudantes privados ----------------

    // Crea un comando que ejecuta un stored procedure (y no SQL suelto).
    private static SqlCommand CrearComando(SqlConnection connection, string procedimiento) =>
        new(procedimiento, connection) { CommandType = CommandType.StoredProcedure };

    // Crea el parámetro de estado como texto VARCHAR(20).
    // Si el estado es null, SQL no entiende el null de C#; hay que mandar
    // DBNull.Value, que es el "NULL" de la base de datos.
    // estado?.ToString() = convierte EstadoOportunidad.Ganada en "Ganada".
    private static SqlParameter ParametroEstado(string nombre, EstadoOportunidad? estado) =>
        new(nombre, SqlDbType.VarChar, 20) { Value = estado?.ToString() ?? (object)DBNull.Value };

    // "Mapear" = convertir una fila de la base (columnas) en un objeto
    // Oportunidad de C#. GetOrdinal("Nombre") busca en qué posición está
    // esa columna, y GetString / GetInt32 / ... leen el valor con su tipo.
    private static Oportunidad Mapear(SqlDataReader reader)
    {
        // SQL Server devuelve la fecha "sin zona horaria". Aquí le decimos
        // a C# "esta fecha es UTC", para que en el JSON salga con una "Z"
        // al final (ej. 2026-11-26T18:00:00Z), que indica hora universal.
        // la BD guarda la fecha en UTC, la marco así para que el JSON salga con Z
        var fecha = DateTime.SpecifyKind(reader.GetDateTime(reader.GetOrdinal("FechaCreacionUtc")), DateTimeKind.Utc);

        return new Oportunidad(
            reader.GetInt32(reader.GetOrdinal("Id")),
            reader.GetString(reader.GetOrdinal("Nombre")),
            reader.GetString(reader.GetOrdinal("Cliente")),
            reader.GetDecimal(reader.GetOrdinal("MontoEstimado")),
            // En la base el estado es texto ("Ganada"); Enum.Parse lo
            // convierte de vuelta a EstadoOportunidad.Ganada.
            Enum.Parse<EstadoOportunidad>(reader.GetString(reader.GetOrdinal("Estado"))),
            fecha);
    }
}
