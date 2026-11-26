namespace Oportunidades.Api.Auth;

// Los dos roles que pide la prueba técnica, como constantes para no
// escribir el texto a mano en varios lugares (y equivocarse de letra).
//   - Consulta: solo puede LEER (los GET).
//   - Editor:   puede leer, crear y cambiar estado.
public static class Roles
{
    public const string Consulta = "Consulta";
    public const string Editor = "Editor";

    // Conjunto con todos los roles válidos. Se usa al arrancar para revisar
    // que cada usuario configurado tenga un rol que exista.
    public static readonly IReadOnlySet<string> Todos = new HashSet<string> { Consulta, Editor };
}

// Una "política" es una regla de permiso con nombre. En vez de escribir en
// cada endpoint "permite Consulta y Editor", se escribe
// [Authorize(Policy = Politicas.Lectura)]. Las reglas reales se definen
// en AuthenticationExtensions.cs (AddPolicy).
public static class Politicas
{
    // GET: Consulta o Editor
    public const string Lectura = "Lectura";

    // POST y PATCH: solo Editor
    public const string Escritura = "Escritura";
}
