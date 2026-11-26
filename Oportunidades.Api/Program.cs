// =====================================================================
// PROGRAM.CS: el punto de arranque de la API (aquí empieza todo)
// =====================================================================
// Este archivo hace dos cosas, en orden:
//
//   PARTE 1 (builder.Services...): REGISTRAR las piezas.
//     Es como armar la caja de herramientas: se le dice a ASP.NET qué
//     servicios existen (controllers, JWT, base de datos, Swagger...).
//     Esto es la "inyección de dependencias" que pide la prueba.
//
//   PARTE 2 (app.Use...): ARMAR EL "TUBO" (pipeline / middleware).
//     Cada petición HTTP pasa por estas etapas EN ORDEN, como una línea
//     de producción. El orden importa: primero se atrapan errores, luego
//     se revisa quién eres (autenticación), luego si tienes permiso
//     (autorización), y al final llega al controller.
//
// RECORRIDO DE UNA PETICIÓN (ejemplo: POST /api/oportunidades):
//   Cliente -> [ExceptionHandler] -> [Authentication: ¿token válido?]
//           -> [Authorization: ¿rol Editor?] -> OportunidadesController
//           -> OportunidadService (valida) -> OportunidadRepository (SQL)
//           -> respuesta 201 al cliente.
//   Si algo falla en cualquier punto, el error sube hasta
//   GlobalExceptionHandler, que responde 400/404/409/500.
// =====================================================================

using System.Text.Json.Serialization;
using Oportunidades.Api.Extensions;
using Oportunidades.Api.Middleware;

// Crea el "constructor" de la aplicación. También lee la configuración
// (appsettings.json + appsettings.{Ambiente}.json + variables de entorno).
var builder = WebApplication.CreateBuilder(args);

// ======================= PARTE 1: REGISTRAR SERVICIOS =======================

// Activa los controllers (las clases que reciben las peticiones HTTP).
builder.Services
    .AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter())); // para que el estado salga como texto y no como número

// Personaliza el 400 automático cuando el JSON viene mal escrito
// (ver Extensions/ValidationResponseExtensions.cs).
builder.Services.ConfigureValidationResponses();

// ProblemDetails = formato estándar de errores en JSON que pide la prueba
// (punto 4). Ejemplo: { "status": 404, "title": "No encontrado", "detail": "..." }
builder.Services.AddProblemDetails();

// Registra NUESTRO manejador global de errores (Middleware/GlobalExceptionHandler.cs).
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

// Cada una de estas líneas es un método nuestro (carpeta Extensions/)
// que agrupa varias configuraciones para que Program.cs quede corto:
builder.Services.AddJwtAuthentication(); // seguridad: tokens JWT y roles
builder.Services.AddOportunidades();     // base de datos, repositorio y servicio
builder.Services.AddSwaggerWithJwt();    // documentación OpenAPI / Swagger

// "Construye" la aplicación con todo lo registrado arriba.
var app = builder.Build();

// ======================= PARTE 2: EL PIPELINE (orden importa) =======================

// 1) Atrapa cualquier excepción que ocurra más adelante y la manda a
//    GlobalExceptionHandler. Va primero para poder "envolver" a todo lo demás.
app.UseExceptionHandler();
app.UseStatusCodePages(); // para que 401 y 403 también regresen ProblemDetails

// 2) Swagger (la página web para probar la API) solo en ambiente de desarrollo.
//    Normalmente está en https://localhost:PUERTO/swagger
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// 3) Si alguien entra por http:// lo redirige a https:// (conexión cifrada).
app.UseHttpsRedirection();

// 4) Autenticación = "¿Quién eres?". Lee el token JWT del encabezado
//    Authorization y lo valida. Sin token válido -> 401.
app.UseAuthentication();
// 5) Autorización = "¿Tienes permiso?". Revisa el rol contra la política
//    del endpoint. Rol sin permiso -> 403.
app.UseAuthorization();

// 6) Envía la petición al controller y método que corresponda a la URL.
app.MapControllers();

// Arranca el servidor y se queda escuchando peticiones.
app.Run();

// "partial class Program" vacío: solo existe para que el proyecto de pruebas
// pueda referirse a "Program" y levantar la API completa en memoria.
// lo necesitan las pruebas de integración (WebApplicationFactory<Program>)
public partial class Program { }
