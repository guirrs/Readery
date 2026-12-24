/*
  Readery - esquema inicial para SQL Server
  Baseado em ReaderyMVC/Models e Data/AppDbContext.cs.
  Revise as observações de compatibilidade antes de executar em produção.
*/
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;
GO

CREATE TABLE dbo.Usuario (
    IdUsuario INT IDENTITY(1,1) NOT NULL,
    Nome NVARCHAR(100) NOT NULL,
    Email NVARCHAR(150) NOT NULL,
    SenhaHashLegado VARBINARY(32) NULL,
    SenhaHash NVARCHAR(500) NULL,
    FotoURL NVARCHAR(MAX) NULL,
    Genero NVARCHAR(20) NULL,
    Descricao NVARCHAR(1000) NULL,
    DataCadastro DATETIME2(0) NOT NULL,
    CONSTRAINT PK_Usuario PRIMARY KEY (IdUsuario),
    CONSTRAINT UQ_Usuario_Email UNIQUE (Email)
);
GO

CREATE TABLE dbo.Autor (
    IdAutor INT IDENTITY(1,1) NOT NULL,
    NomeAutor VARCHAR(100) NOT NULL,
    CONSTRAINT PK_Autor PRIMARY KEY (IdAutor),
    CONSTRAINT UQ_Autor_NomeAutor UNIQUE (NomeAutor)
);
GO

CREATE TABLE dbo.Editora (
    IdEditora INT IDENTITY(1,1) NOT NULL,
    NomeEditora NVARCHAR(100) NOT NULL,
    CONSTRAINT PK_Editora PRIMARY KEY (IdEditora),
    CONSTRAINT UQ_Editora_NomeEditora UNIQUE (NomeEditora)
);
GO

CREATE TABLE dbo.EstadoLeitura (
    IdStatus INT IDENTITY(1,1) NOT NULL,
    Estado NVARCHAR(20) NOT NULL,
    CONSTRAINT PK_EstadoLeitura PRIMARY KEY (IdStatus),
    CONSTRAINT UQ_EstadoLeitura_Estado UNIQUE (Estado)
);
GO

CREATE TABLE dbo.Genero (
    IdGenero INT IDENTITY(1,1) NOT NULL,
    NomeGenero VARCHAR(50) NOT NULL,
    CONSTRAINT PK_Genero PRIMARY KEY (IdGenero),
    CONSTRAINT UQ_Genero_NomeGenero UNIQUE (NomeGenero)
);
GO

CREATE TABLE dbo.Livro (
    IdLivro INT IDENTITY(1,1) NOT NULL,
    Titulo NVARCHAR(150) NOT NULL,
    Sinopse NVARCHAR(MAX) NULL,
    NumPaginas INT NULL,
    CapaURL VARBINARY(500) NULL,
    EditoraId INT NOT NULL,
    UsuarioId INT NULL,
    CONSTRAINT PK_Livro PRIMARY KEY (IdLivro),
    CONSTRAINT FK_Livro_Editora FOREIGN KEY (EditoraId)
        REFERENCES dbo.Editora(IdEditora),
    CONSTRAINT FK_Criado_Por_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES dbo.Usuario(IdUsuario) ON DELETE SET NULL
);
GO

CREATE TABLE dbo.Avaliacao (
    IdAvaliacao INT IDENTITY(1,1) NOT NULL,
    Nota TINYINT NOT NULL,
    DataAvaliacao DATETIME2(0) NOT NULL,
    Comentario NVARCHAR(3000) NULL,
    UsuarioId INT NOT NULL,
    LivroId INT NOT NULL,
    CONSTRAINT PK_Avaliacao PRIMARY KEY (IdAvaliacao),
    CONSTRAINT FK_Livro_Avaliado FOREIGN KEY (LivroId)
        REFERENCES dbo.Livro(IdLivro),
    CONSTRAINT FK_Usuario_Avaliador FOREIGN KEY (UsuarioId)
        REFERENCES dbo.Usuario(IdUsuario)
);
GO

CREATE TABLE dbo.Estante (
    IdEstante INT IDENTITY(1,1) NOT NULL,
    PaginaAtual INT NULL,
    UsuarioId INT NOT NULL,
    LivroId INT NOT NULL,
    StatusId INT NOT NULL,
    CONSTRAINT PK_Estante PRIMARY KEY (IdEstante),
    CONSTRAINT FK_Livro_Estante FOREIGN KEY (LivroId)
        REFERENCES dbo.Livro(IdLivro),
    CONSTRAINT FK_Status_Estante FOREIGN KEY (StatusId)
        REFERENCES dbo.EstadoLeitura(IdStatus),
    CONSTRAINT FK_Usuario_Estante FOREIGN KEY (UsuarioId)
        REFERENCES dbo.Usuario(IdUsuario)
);
GO

CREATE TABLE dbo.LogUsuario (
    LogId INT IDENTITY(1,1) NOT NULL,
    UsuarioId INT NULL,
    Nome NVARCHAR(100) NULL,
    DataCadastro DATETIME2(0) NULL
        CONSTRAINT DF_LogUsuario_DataCadastro DEFAULT (DATEADD(HOUR, -3, SYSUTCDATETIME())),
    CONSTRAINT PK_LogUsuario PRIMARY KEY (LogId),
    CONSTRAINT FK_LogUsuario_Usuario FOREIGN KEY (UsuarioId)
        REFERENCES dbo.Usuario(IdUsuario)
);
GO

CREATE TABLE dbo.LivroAutor (
    LivroId INT NOT NULL,
    AutorId INT NOT NULL,
    CONSTRAINT PK_LivroAutor PRIMARY KEY (LivroId, AutorId),
    CONSTRAINT FK_Livro_Autor FOREIGN KEY (LivroId)
        REFERENCES dbo.Livro(IdLivro),
    CONSTRAINT FK_Autor_Livro FOREIGN KEY (AutorId)
        REFERENCES dbo.Autor(IdAutor)
);
GO

CREATE TABLE dbo.LivroGenero (
    GeneroId INT NOT NULL,
    LivroId INT NOT NULL,
    CONSTRAINT PK_Genero_Livro PRIMARY KEY (GeneroId, LivroId),
    CONSTRAINT FK_Genero_Livro FOREIGN KEY (GeneroId)
        REFERENCES dbo.Genero(IdGenero),
    CONSTRAINT FK_Livro_Genero FOREIGN KEY (LivroId)
        REFERENCES dbo.Livro(IdLivro)
);
GO

CREATE TABLE dbo.TokenRedefinicaoSenha
(
    Id INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
    UsuarioId INT NOT NULL,
    TokenHash CHAR(64) NOT NULL,
    ExpiraEmUtc DATETIME2(0) NOT NULL,
    UsadoEmUtc DATETIME2(0) NULL,

    CONSTRAINT FK_TokenRedefinicaoSenha_Usuario
        FOREIGN KEY (UsuarioId)
        REFERENCES dbo.Usuario(IdUsuario)
);

CREATE UNIQUE INDEX UX_TokenRedefinicaoSenha_TokenHash
    ON dbo.TokenRedefinicaoSenha(TokenHash);

/*
  O AppDbContext declara que Usuario possui o trigger trg_LogUsuario.
  Este exemplo registra INSERTs. Se houver um trigger existente com outra
  finalidade, compare antes de substituir/criar.
*/
CREATE TRIGGER dbo.trg_LogUsuario
ON dbo.Usuario
AFTER INSERT
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.LogUsuario (UsuarioId, Nome, DataCadastro)
    SELECT i.IdUsuario, i.Nome, SYSUTCDATETIME()
    FROM inserted AS i;
END;
GO

COMMIT TRANSACTION;
GO
