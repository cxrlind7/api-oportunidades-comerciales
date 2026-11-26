namespace Oportunidades.Api.Auth;

// Lo que manda el cliente al hacer login:  { "usuario": "editor", "password": "..." }
public sealed record LoginRequest(string? Usuario, string? Password);

// Lo que responde la API si el login es correcto. Lo importante es
// AccessToken: ese es el texto que hay que mandar como "Bearer <token>".
// ExpiresIn va en segundos
public sealed record LoginResponse(
    string AccessToken,     // el token JWT
    string TokenType,       // siempre "Bearer"
    int ExpiresIn,          // segundos que le quedan de vida
    DateTime ExpiresAtUtc,  // fecha/hora exacta en que caduca
    string Usuario,
    string Rol);
