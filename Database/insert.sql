/*
  Readery - dados iniciais de demonstração (SQL Server)
  Executar depois de ProjetoSegSem_schema.sql.
  Não insere usuários nem hashes de senha de exemplo: usuários devem ser
  criados pelo fluxo de cadastro da aplicação.
*/
SET XACT_ABORT ON;
GO
BEGIN TRANSACTION;
GO

/* Editoras */
IF NOT EXISTS (SELECT 1 FROM dbo.Editora WHERE NomeEditora = N'Companhia das Letras')
    INSERT dbo.Editora (NomeEditora) VALUES (N'Companhia das Letras');
IF NOT EXISTS (SELECT 1 FROM dbo.Editora WHERE NomeEditora = N'Editora Aleph')
    INSERT dbo.Editora (NomeEditora) VALUES (N'Editora Aleph');
IF NOT EXISTS (SELECT 1 FROM dbo.Editora WHERE NomeEditora = N'Intrínseca')
    INSERT dbo.Editora (NomeEditora) VALUES (N'Intrínseca');
GO

/* Estados de leitura. O código da aplicação usa StatusId = 1 ao criar cartão;
   confirme/ajuste essa lógica ou faça a aplicação buscar o status pelo nome. */
IF NOT EXISTS (SELECT 1 FROM dbo.EstadoLeitura WHERE Estado = N'Quero ler')
    INSERT dbo.EstadoLeitura (Estado) VALUES (N'Quero ler');
IF NOT EXISTS (SELECT 1 FROM dbo.EstadoLeitura WHERE Estado = N'Lendo')
    INSERT dbo.EstadoLeitura (Estado) VALUES (N'Lendo');
IF NOT EXISTS (SELECT 1 FROM dbo.EstadoLeitura WHERE Estado = N'Lido')
    INSERT dbo.EstadoLeitura (Estado) VALUES (N'Lido');
GO

/* Gêneros */
IF NOT EXISTS (SELECT 1 FROM dbo.Genero WHERE NomeGenero = 'Fantasia')
    INSERT dbo.Genero (NomeGenero) VALUES ('Fantasia');
IF NOT EXISTS (SELECT 1 FROM dbo.Genero WHERE NomeGenero = 'Ficção científica')
    INSERT dbo.Genero (NomeGenero) VALUES ('Ficção científica');
IF NOT EXISTS (SELECT 1 FROM dbo.Genero WHERE NomeGenero = 'Romance')
    INSERT dbo.Genero (NomeGenero) VALUES ('Romance');
IF NOT EXISTS (SELECT 1 FROM dbo.Genero WHERE NomeGenero = 'Clássico')
    INSERT dbo.Genero (NomeGenero) VALUES ('Clássico');
GO

/* Autores */
IF NOT EXISTS (SELECT 1 FROM dbo.Autor WHERE NomeAutor = 'J. R. R. Tolkien')
    INSERT dbo.Autor (NomeAutor) VALUES ('J. R. R. Tolkien');
IF NOT EXISTS (SELECT 1 FROM dbo.Autor WHERE NomeAutor = 'Frank Herbert')
    INSERT dbo.Autor (NomeAutor) VALUES ('Frank Herbert');
IF NOT EXISTS (SELECT 1 FROM dbo.Autor WHERE NomeAutor = 'Machado de Assis')
    INSERT dbo.Autor (NomeAutor) VALUES ('Machado de Assis');
GO

/* Livros de demonstração. CapaURL fica NULL para não inserir imagem falsa. */
IF NOT EXISTS (SELECT 1 FROM dbo.Livro WHERE Titulo = N'O Hobbit')
    INSERT dbo.Livro (Titulo, Sinopse, NumPaginas, CapaURL, EditoraId, UsuarioId)
    SELECT N'O Hobbit', N'Bilbo Bolseiro parte em uma aventura inesperada.', 310, NULL, e.IdEditora, NULL
    FROM dbo.Editora e WHERE e.NomeEditora = N'Companhia das Letras';

IF NOT EXISTS (SELECT 1 FROM dbo.Livro WHERE Titulo = N'Duna')
    INSERT dbo.Livro (Titulo, Sinopse, NumPaginas, CapaURL, EditoraId, UsuarioId)
    SELECT N'Duna', N'Uma saga de ficção científica ambientada no planeta Arrakis.', 680, NULL, e.IdEditora, NULL
    FROM dbo.Editora e WHERE e.NomeEditora = N'Editora Aleph';

IF NOT EXISTS (SELECT 1 FROM dbo.Livro WHERE Titulo = N'Dom Casmurro')
    INSERT dbo.Livro (Titulo, Sinopse, NumPaginas, CapaURL, EditoraId, UsuarioId)
    SELECT N'Dom Casmurro', N'Romance clássico narrado por Bento Santiago.', 256, NULL, e.IdEditora, NULL
    FROM dbo.Editora e WHERE e.NomeEditora = N'Intrínseca';
GO

/* Ligações livro-autor */
IF NOT EXISTS (
    SELECT 1 FROM dbo.LivroAutor la
    JOIN dbo.Livro l ON l.IdLivro = la.LivroId
    JOIN dbo.Autor a ON a.IdAutor = la.AutorId
    WHERE l.Titulo = N'O Hobbit' AND a.NomeAutor = 'J. R. R. Tolkien')
    INSERT dbo.LivroAutor (LivroId, AutorId)
    SELECT l.IdLivro, a.IdAutor FROM dbo.Livro l CROSS JOIN dbo.Autor a
    WHERE l.Titulo = N'O Hobbit' AND a.NomeAutor = 'J. R. R. Tolkien';

IF NOT EXISTS (
    SELECT 1 FROM dbo.LivroAutor la
    JOIN dbo.Livro l ON l.IdLivro = la.LivroId
    JOIN dbo.Autor a ON a.IdAutor = la.AutorId
    WHERE l.Titulo = N'Duna' AND a.NomeAutor = 'Frank Herbert')
    INSERT dbo.LivroAutor (LivroId, AutorId)
    SELECT l.IdLivro, a.IdAutor FROM dbo.Livro l CROSS JOIN dbo.Autor a
    WHERE l.Titulo = N'Duna' AND a.NomeAutor = 'Frank Herbert';

IF NOT EXISTS (
    SELECT 1 FROM dbo.LivroAutor la
    JOIN dbo.Livro l ON l.IdLivro = la.LivroId
    JOIN dbo.Autor a ON a.IdAutor = la.AutorId
    WHERE l.Titulo = N'Dom Casmurro' AND a.NomeAutor = 'Machado de Assis')
    INSERT dbo.LivroAutor (LivroId, AutorId)
    SELECT l.IdLivro, a.IdAutor FROM dbo.Livro l CROSS JOIN dbo.Autor a
    WHERE l.Titulo = N'Dom Casmurro' AND a.NomeAutor = 'Machado de Assis';
GO

/* Ligações livro-gênero */
IF NOT EXISTS (
    SELECT 1 FROM dbo.LivroGenero lg
    JOIN dbo.Livro l ON l.IdLivro = lg.LivroId
    JOIN dbo.Genero g ON g.IdGenero = lg.GeneroId
    WHERE l.Titulo = N'O Hobbit' AND g.NomeGenero = 'Fantasia')
    INSERT dbo.LivroGenero (GeneroId, LivroId)
    SELECT g.IdGenero, l.IdLivro FROM dbo.Livro l CROSS JOIN dbo.Genero g
    WHERE l.Titulo = N'O Hobbit' AND g.NomeGenero = 'Fantasia';

IF NOT EXISTS (
    SELECT 1 FROM dbo.LivroGenero lg
    JOIN dbo.Livro l ON l.IdLivro = lg.LivroId
    JOIN dbo.Genero g ON g.IdGenero = lg.GeneroId
    WHERE l.Titulo = N'Duna' AND g.NomeGenero = 'Ficção científica')
    INSERT dbo.LivroGenero (GeneroId, LivroId)
    SELECT g.IdGenero, l.IdLivro FROM dbo.Livro l CROSS JOIN dbo.Genero g
    WHERE l.Titulo = N'Duna' AND g.NomeGenero = 'Ficção científica';

IF NOT EXISTS (
    SELECT 1 FROM dbo.LivroGenero lg
    JOIN dbo.Livro l ON l.IdLivro = lg.LivroId
    JOIN dbo.Genero g ON g.IdGenero = lg.GeneroId
    WHERE l.Titulo = N'Dom Casmurro' AND g.NomeGenero = 'Clássico')
    INSERT dbo.LivroGenero (GeneroId, LivroId)
    SELECT g.IdGenero, l.IdLivro FROM dbo.Livro l CROSS JOIN dbo.Genero g
    WHERE l.Titulo = N'Dom Casmurro' AND g.NomeGenero = 'Clássico';
GO

COMMIT TRANSACTION;
GO
