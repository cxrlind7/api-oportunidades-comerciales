using Microsoft.Data.SqlClient;

namespace Oportunidades.Infrastructure.Persistence;

// "Fábrica" de conexiones a SQL Server.
//
// La cadena de conexión (connection string) es un texto que dice a qué
// servidor y a qué base conectarse, y con qué usuario. Ejemplo:
//   "Server=localhost;Database=OportunidadesComerciales;..."
// Viene de la configuración (appsettings.Development.json), no está
// escrita en el código, porque cada ambiente (tu PC, pruebas, producción)
// usa una distinta. La prueba pide "configura por ambiente la conexión".
//
// Cada vez que el repositorio necesita hablar con la base, llama a
// Create() y obtiene una conexión nueva; al terminar la cierra.
public sealed class SqlConnectionFactory
{
    private readonly string _connectionString;

    public SqlConnectionFactory(string connectionString)
    {
        // Si no hay cadena de conexión, falla de inmediato con un mensaje
        // claro, en vez de fallar después con un error confuso.
        if (string.IsNullOrWhiteSpace(connectionString))
            throw new ArgumentException("Falta la cadena de conexión.", nameof(connectionString));

        _connectionString = connectionString;
    }

    // Crea una conexión (todavía cerrada; se abre con OpenAsync).
    public SqlConnection Create() => new(_connectionString);
}
