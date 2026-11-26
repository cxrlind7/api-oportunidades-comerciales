-- =====================================================================
-- PASO 2 DE LA BASE DE DATOS: los procedimientos almacenados (SP)
-- =====================================================================
-- Un "stored procedure" (procedimiento almacenado) es como una función
-- guardada dentro de la base de datos. La API no escribe SQL suelto;
-- solo dice "ejecuta el procedimiento X con estos valores".
--
-- La prueba técnica (punto 2) pide exactamente 4 operaciones con SP:
--   1) Alta (crear)             -> sp_Oportunidades_Crear
--   2) Consulta por ID          -> sp_Oportunidades_ObtenerPorId
--   3) Listado                  -> sp_Oportunidades_Listar
--   4) Cambio de estado         -> sp_Oportunidades_ActualizarEstado
--
-- Los valores que recibe cada SP empiezan con @ (ej. @Nombre). Se llaman
-- "parámetros" y tienen un tipo fijo (texto, número...). Usar parámetros
-- tipados evita que alguien meta código SQL malicioso (inyección SQL).
--
-- "CREATE OR ALTER" = si el procedimiento no existe lo crea; si ya
-- existe lo reemplaza. Por eso este script también se puede correr varias veces.
--
-- "SET NOCOUNT ON" = no mandar el mensaje "(1 row affected)". Es un detalle
-- técnico que evita ruido extra hacia la API.
-- =====================================================================

-- Stored procedures de Oportunidades
-- Correr después de 01_database.sql

USE OportunidadesComerciales;
GO

-- ---------------------------------------------------------------------
-- 1) CREAR una oportunidad
-- ---------------------------------------------------------------------
-- Recibe solo nombre, cliente y monto. El Id, el Estado ('Nueva') y la
-- fecha los pone la tabla sola (ver los DEFAULT en 01_database.sql).
-- Estado y FechaCreacionUtc los pone la tabla por default
CREATE OR ALTER PROCEDURE dbo.sp_Oportunidades_Crear
    @Nombre        NVARCHAR(100),
    @Cliente       NVARCHAR(120),
    @MontoEstimado DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;

    -- INSERT = agregar una fila nueva a la tabla.
    -- OUTPUT INSERTED.* = "después de insertar, regrésame cómo quedó la
    -- fila", incluyendo lo que generó la base (Id, Estado, Fecha).
    -- Así la API puede responder con la oportunidad completa sin tener
    -- que hacer otra consulta.
    INSERT INTO dbo.Oportunidades (Nombre, Cliente, MontoEstimado)
    OUTPUT INSERTED.Id, INSERTED.Nombre, INSERTED.Cliente, INSERTED.MontoEstimado, INSERTED.Estado, INSERTED.FechaCreacionUtc
    VALUES (@Nombre, @Cliente, @MontoEstimado);
END
GO

-- ---------------------------------------------------------------------
-- 2) CONSULTAR una oportunidad por su Id
-- ---------------------------------------------------------------------
-- Si existe regresa 1 fila; si no existe regresa 0 filas.
-- (La API convierte "0 filas" en un 404 Not Found.)
CREATE OR ALTER PROCEDURE dbo.sp_Oportunidades_ObtenerPorId
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, Nombre, Cliente, MontoEstimado, Estado, FechaCreacionUtc
    FROM dbo.Oportunidades
    WHERE Id = @Id;
END
GO

-- ---------------------------------------------------------------------
-- 3) LISTAR oportunidades, con filtro opcional por estado
-- ---------------------------------------------------------------------
-- "@Estado ... = NULL" significa que el parámetro es opcional: si la API
-- no lo manda, vale NULL (vacío).
--
-- El truco del WHERE:  @Estado IS NULL OR Estado = @Estado
--   - Si NO hay filtro (@Estado es NULL), la primera parte es verdadera
--     para todas las filas -> regresa todas.
--   - Si SÍ hay filtro (ej. 'Ganada'), la primera parte es falsa y solo
--     pasan las filas cuyo Estado sea 'Ganada'.
-- Si ninguna coincide regresa una lista vacía, como pide la prueba.
-- Si @Estado es NULL regresa todas
CREATE OR ALTER PROCEDURE dbo.sp_Oportunidades_Listar
    @Estado VARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT Id, Nombre, Cliente, MontoEstimado, Estado, FechaCreacionUtc
    FROM dbo.Oportunidades
    WHERE @Estado IS NULL OR Estado = @Estado
    ORDER BY Id; -- ordenadas de la más vieja (Id menor) a la más nueva
END
GO

-- ---------------------------------------------------------------------
-- 4) CAMBIAR EL ESTADO (con protección contra cambios simultáneos)
-- ---------------------------------------------------------------------
-- Problema que resuelve (la prueba lo pide en el punto 2):
--   Dos personas abren la misma oportunidad al mismo tiempo, que está en
--   'EnSeguimiento'. La persona A la marca 'Ganada' y la persona B la
--   marca 'Perdida'. Sin protección, la segunda pisaría a la primera.
--
-- Solución ("concurrencia optimista"):
--   La API le dice al SP: "cambia a @NuevoEstado, PERO solo si todavía
--   está en @EstadoEsperado (el estado que yo leí y validé)".
--   El WHERE tiene las dos condiciones: el Id Y el estado esperado.
--   - Si nadie la cambió, se actualiza 1 fila.
--   - Si alguien la cambió antes, el estado ya no coincide, se
--     actualizan 0 filas y la API responde 409 Conflict.
--
-- @@ROWCOUNT es una variable de SQL Server que dice cuántas filas
-- afectó la última instrucción (aquí: el UPDATE). Se regresa a la API.
-- Solo actualiza si el estado sigue siendo @EstadoEsperado (concurrencia optimista)
-- Si regresa 0 es que otra petición lo cambió antes y la API responde 409
CREATE OR ALTER PROCEDURE dbo.sp_Oportunidades_ActualizarEstado
    @Id             INT,
    @EstadoEsperado VARCHAR(20),
    @NuevoEstado    VARCHAR(20)
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE dbo.Oportunidades
    SET Estado = @NuevoEstado
    WHERE Id = @Id AND Estado = @EstadoEsperado;

    SELECT @@ROWCOUNT AS FilasAfectadas;
END
GO
