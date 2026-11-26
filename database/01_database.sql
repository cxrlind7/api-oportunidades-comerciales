-- =====================================================================
-- PASO 1 DE LA BASE DE DATOS: crear la base y la tabla
-- =====================================================================
-- Este es el primer script que se corre. Crea:
--   1) La base de datos "OportunidadesComerciales" (como una carpeta grande).
--   2) La tabla "Oportunidades" (como una hoja de Excel con columnas fijas).
--   3) Un índice para que buscar por estado sea más rápido.
--
-- Se puede correr varias veces sin problema: cada parte pregunta primero
-- "¿esto ya existe?" y si ya existe no hace nada. A eso se le llama
-- que el script sea "idempotente".
--
-- "GO" no es SQL, es una señal para SQL Server Management Studio que dice
-- "ejecuta todo lo de arriba antes de seguir". Por eso aparece entre bloques.
-- =====================================================================

-- Crea la base de datos y la tabla Oportunidades
-- Se puede correr varias veces, si ya existe no hace nada

-- DB_ID('nombre') regresa NULL si no existe una base con ese nombre.
-- Si es NULL (no existe), entonces la creamos.
IF DB_ID('OportunidadesComerciales') IS NULL
    CREATE DATABASE OportunidadesComerciales;
GO

-- "USE" le dice a SQL Server: todo lo que siga, hazlo dentro de esta base.
USE OportunidadesComerciales;
GO

-- OBJECT_ID regresa NULL si la tabla no existe; solo entonces se crea.
IF OBJECT_ID('dbo.Oportunidades') IS NULL
    CREATE TABLE dbo.Oportunidades
    (
        -- Cada columna es: Nombre, tipo de dato, y si acepta vacío (NULL) o no.

        -- Id: número entero. IDENTITY(1,1) = la base lo genera sola,
        -- empezando en 1 y sumando 1 cada vez (1, 2, 3...).
        -- La prueba pide: "Entero positivo generado por la base de datos".
        Id               INT IDENTITY(1,1) NOT NULL,

        -- NVARCHAR(100) = texto de hasta 100 caracteres (acepta acentos y ñ).
        -- La prueba pide: nombre máximo 100 caracteres.
        Nombre           NVARCHAR(100)     NOT NULL,

        -- Igual que nombre pero hasta 120 caracteres (lo pide la prueba).
        Cliente          NVARCHAR(120)     NOT NULL,

        -- DECIMAL(18,2) = número con 18 dígitos en total, de los cuales 2
        -- son decimales. 18 - 2 = 16 dígitos enteros, justo lo que pide la prueba.
        MontoEstimado    DECIMAL(18,2)     NOT NULL,

        -- Estado como texto. DEFAULT 'Nueva' = si al insertar no se manda
        -- estado, la base pone 'Nueva' sola. Así "toda oportunidad inicia
        -- en estado Nueva" como pide la prueba.
        Estado           VARCHAR(20)       NOT NULL CONSTRAINT DF_Oportunidades_Estado DEFAULT 'Nueva',

        -- Fecha y hora. DEFAULT SYSUTCDATETIME() = la base pone la hora
        -- actual en UTC (hora universal, sin zona horaria) al momento de insertar.
        -- La prueba pide: "Fecha y hora asignadas por el sistema".
        FechaCreacionUtc DATETIME2         NOT NULL CONSTRAINT DF_Oportunidades_FechaCreacionUtc DEFAULT SYSUTCDATETIME(),

        -- Reglas (CONSTRAINT) que la base hace cumplir siempre, aunque
        -- alguien intente meter datos sin pasar por la API:

        -- PRIMARY KEY = el Id identifica a cada fila; no se puede repetir.
        CONSTRAINT PK_Oportunidades PRIMARY KEY (Id),

        -- CHECK = la base rechaza el dato si no cumple la condición.
        -- Aquí: el monto tiene que ser mayor que cero.
        CONSTRAINT CK_Oportunidades_MontoEstimado CHECK (MontoEstimado > 0),

        -- Solo se aceptan estos 4 estados. Cualquier otro texto es rechazado.
        CONSTRAINT CK_Oportunidades_Estado CHECK (Estado IN ('Nueva', 'EnSeguimiento', 'Ganada', 'Perdida'))
    );
GO

-- índice para el filtro por estado del listado
-- Un índice es como el índice de un libro: en lugar de leer todas las
-- filas para encontrar las que tienen Estado = 'Ganada', la base va
-- directo a ellas. Ayuda al endpoint GET /api/oportunidades?estado=...
-- sys.indexes es una tabla interna donde SQL Server guarda los índices
-- que existen; si ya hay uno con ese nombre, no se vuelve a crear.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Oportunidades_Estado')
    CREATE INDEX IX_Oportunidades_Estado ON dbo.Oportunidades (Estado);
GO
