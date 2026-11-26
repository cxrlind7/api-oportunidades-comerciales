using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace Oportunidades.Tests.Helpers;

// Crea una base de datos SOLO para pruebas, con otro nombre
// ("OportunidadesComerciales_Tests"), para no tocar la base real.
// Usa LocalDB, una versión ligera de SQL Server que viene con Visual Studio.
//
// La gracia: usa los MISMOS scripts de la carpeta database/ que se usan
// para la base real. Así, si las pruebas pasan, también se comprueba que
// los scripts funcionan desde una base vacía (lo pide la prueba técnica).
// Crea una base solo para las pruebas usando los scripts de database/ y la borra al final
public sealed class TestDatabase
{
    private const string Nombre = "OportunidadesComerciales_Tests";
    // La "@" antes del texto permite escribir "\" sin que C# lo tome como carácter especial.
    private const string Servidor = @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";

    public string ConnectionString => $"{Servidor};Database={Nombre}";

    // "master" es la base de sistema de SQL Server; desde ahí se pueden
    // crear y borrar otras bases.
    private string ConexionMaster => $"{Servidor};Database=master";

    public async Task CrearAsync()
    {
        // Por si quedó una de una corrida anterior, primero se borra.
        await EliminarAsync();

        // Lee los .sql en orden (01_..., 02_...) y cambia el nombre de la
        // base real por el de pruebas antes de ejecutarlos.
        // uso los mismos scripts pero cambiando el nombre de la base
        var carpeta = Path.Combine(AppContext.BaseDirectory, "database");
        foreach (var script in Directory.GetFiles(carpeta, "*.sql").Order())
        {
            var sql = (await File.ReadAllTextAsync(script)).Replace("OportunidadesComerciales", Nombre);
            await EjecutarAsync(sql);
        }
    }

    public async Task EliminarAsync()
    {
        // Cierra las conexiones que .NET tenga guardadas, porque SQL Server
        // no deja borrar una base que alguien tiene abierta.
        SqlConnection.ClearAllPools();
        // SINGLE_USER WITH ROLLBACK IMMEDIATE = "saca a todos de la base ya"
        // y luego DROP DATABASE la borra.
        await EjecutarAsync($"""
            IF DB_ID('{Nombre}') IS NOT NULL
            BEGIN
                ALTER DATABASE [{Nombre}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
                DROP DATABASE [{Nombre}];
            END
            """);
    }

    // "GO" solo lo entiende SQL Server Management Studio, no .NET. Por eso
    // se corta el script en pedazos donde haya una línea con GO, y se
    // ejecuta cada pedazo por separado. Regex = búsqueda por patrón de texto.
    // ADO.NET no entiende GO, entonces separo el script y ejecuto cada parte
    private async Task EjecutarAsync(string sql)
    {
        await using var connection = new SqlConnection(ConexionMaster);
        await connection.OpenAsync();

        var partes = Regex.Split(sql, @"^\s*GO\s*$", RegexOptions.Multiline | RegexOptions.IgnoreCase);
        foreach (var parte in partes.Where(p => !string.IsNullOrWhiteSpace(p)))
        {
            await using var command = new SqlCommand(parte, connection);
            await command.ExecuteNonQueryAsync();
        }
    }
}
