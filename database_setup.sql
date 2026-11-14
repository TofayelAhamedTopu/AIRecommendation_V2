-- =============================================
-- AI Recommendation Agent - Database Setup Script
-- Creates required tables for manual provisioning
-- Includes optional native vector column
-- =============================================

-- Optional:
-- USE embeddingdb;
-- GO

-- =============================================
-- TABLE: dbo.Documents
-- =============================================
IF OBJECT_ID(N'dbo.Documents', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Documents
    (
        DocumentId      NVARCHAR(200)  NOT NULL PRIMARY KEY,
        FileName        NVARCHAR(500)  NOT NULL,
        FileType        NVARCHAR(50)   NULL,
        ImportedAtUtc   DATETIMEOFFSET NOT NULL,
        Url             NVARCHAR(1000) NULL,
        Category        NVARCHAR(200)  NULL,
        SourceDataset   NVARCHAR(100)  NOT NULL,
        ExtractedText   NVARCHAR(MAX)  NULL,
        Language        NVARCHAR(100)  NULL,
        Country         NVARCHAR(100)  NULL,
        Genre           NVARCHAR(100)  NULL,
        Director        NVARCHAR(200)  NULL,
        Year            INT            NULL
    );
END
GO

-- Add missing columns if Documents already exists
IF COL_LENGTH('dbo.Documents', 'Language') IS NULL
BEGIN
    ALTER TABLE dbo.Documents ADD Language NVARCHAR(100) NULL;
END
GO

IF COL_LENGTH('dbo.Documents', 'Country') IS NULL
BEGIN
    ALTER TABLE dbo.Documents ADD Country NVARCHAR(100) NULL;
END
GO

IF COL_LENGTH('dbo.Documents', 'Genre') IS NULL
BEGIN
    ALTER TABLE dbo.Documents ADD Genre NVARCHAR(100) NULL;
END
GO

IF COL_LENGTH('dbo.Documents', 'Director') IS NULL
BEGIN
    ALTER TABLE dbo.Documents ADD Director NVARCHAR(200) NULL;
END
GO

IF COL_LENGTH('dbo.Documents', 'Year') IS NULL
BEGIN
    ALTER TABLE dbo.Documents ADD Year INT NULL;
END
GO

-- =============================================
-- TABLE: dbo.Embeddings
-- =============================================
IF OBJECT_ID(N'dbo.Embeddings', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Embeddings
    (
        EmbeddingId    NVARCHAR(200)  NOT NULL PRIMARY KEY,
        DocumentId     NVARCHAR(200)  NOT NULL,
        Field          NVARCHAR(200)  NULL,
        ChunkIndex     INT            NOT NULL,
        Model          NVARCHAR(100)  NOT NULL,
        VectorBinary   VARBINARY(MAX) NOT NULL,
        VectorJson     NVARCHAR(MAX)  NOT NULL
    );
END
GO

-- Add missing column if Embeddings already exists
IF COL_LENGTH('dbo.Embeddings', 'Field') IS NULL
BEGIN
    ALTER TABLE dbo.Embeddings ADD Field NVARCHAR(200) NULL;
END
GO

-- =============================================
-- OPTIONAL: NATIVE VECTOR COLUMN
-- Add only if SQL Server / Azure SQL supports VECTOR(1536)
-- =============================================
IF COL_LENGTH('dbo.Embeddings', 'VectorNative') IS NULL
BEGIN
    ALTER TABLE dbo.Embeddings
    ADD VectorNative VECTOR(1536) NULL;
END
GO

-- =============================================
-- FOREIGN KEY
-- =============================================
IF NOT EXISTS
(
    SELECT 1
    FROM sys.foreign_keys
    WHERE name = N'FK_Embeddings_Documents'
      AND parent_object_id = OBJECT_ID(N'dbo.Embeddings')
)
BEGIN
    ALTER TABLE dbo.Embeddings
    ADD CONSTRAINT FK_Embeddings_Documents
        FOREIGN KEY (DocumentId)
        REFERENCES dbo.Documents(DocumentId)
        ON DELETE CASCADE;
END
GO

PRINT 'database setup executed successfully.';