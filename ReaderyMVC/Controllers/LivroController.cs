using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReaderyMVC.Data;
using ReaderyMVC.Models;
using ReaderyMVC.Services;

namespace ReaderyMVC.Controllers
{
    public class LivroController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<Usuario> _passwordHasher;

        public LivroController(AppDbContext context, IPasswordHasher<Usuario> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public async Task<IActionResult> Index(string? busca = null, string? buscacard = null)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == usuarioId);

            if (usuario == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var todosOsLivrinhos = _context.Livros.AsQueryable();
            var avaliacaousuario = _context.Avaliacaos.AsQueryable();
            var estanteCompleta = _context.Estantes
                .Include(a => a.Status)
                .Include(e => e.Livro)
                .ThenInclude(l => l.Generos)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(busca))
            {
                string termoBuscaLower = busca.ToLower();
                todosOsLivrinhos = todosOsLivrinhos
                    .Where(livro => livro.Titulo.ToLower().Contains(termoBuscaLower));
            }

            LivroEstanteViewModel viewModel = new LivroEstanteViewModel
            {
                Livros = await todosOsLivrinhos
                    .Where(liv => liv.UsuarioId == null || liv.UsuarioId == usuarioId)
                    .OrderBy(l => l.Titulo)
                    .ToListAsync(),
                Estantes = await estanteCompleta
                    .Where(e => e.UsuarioId == usuarioId)
                    .ToListAsync(),
                Avaliacaos = await avaliacaousuario
                    .Where(a => a.UsuarioId == usuarioId)
                    .ToListAsync(),
                GenerosDisponiveis = await _context.Generos
                    .OrderBy(g => g.NomeGenero)
                    .ToListAsync(),
                EstadosDisponiveis = await _context.EstadoLeituras
                    .OrderBy(e => e.IdStatus)
                    .ToListAsync(),
                BuscaCard = buscacard,
                Busca = busca
            };

            return View(viewModel);
        }

        [HttpPost]
        [RequestSizeLimit(7 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 7 * 1024 * 1024)]
        public async Task<IActionResult> Criar(string titulo, string autor, int generoId, string sinopse, int numpaginas, IFormFile capaurl)
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            if (usuarioId is null)
                return RedirectToAction("Index", "Login");

            if (string.IsNullOrWhiteSpace(titulo) ||
                string.IsNullOrWhiteSpace(autor) ||
                generoId <= 0 ||
                string.IsNullOrWhiteSpace(sinopse))
            {
                TempData["Erro"] = "Preencha todos os campos.";
                return RedirectToAction(nameof(Index));
            }

            if (numpaginas <= 0)
            {
                TempData["Erro"] = "O número de páginas deve ser maior que zero.";
                return RedirectToAction(nameof(Index));
            }

            var usuario = await _context.Usuarios.FindAsync(usuarioId.Value);
            if (usuario is null)
                return RedirectToAction("Index", "Login");

            var autorRegistro = await _context.Autors
                .FirstOrDefaultAsync(a => a.NomeAutor == autor);

            if (autorRegistro is null)
            {
                autorRegistro = new Autor { NomeAutor = autor.Trim() };
                _context.Autors.Add(autorRegistro);
            }

            var generoRegistro = await _context.Generos
                .FirstOrDefaultAsync(g => g.IdGenero == generoId);

            if (generoRegistro is null)
            {
                TempData["Erro"] = "Gênero não encontrado.";
                return RedirectToAction(nameof(Index));
            }

            byte[]? capaBytes = null;

            if (capaurl is { Length: > 0 })
            {
                capaBytes = await ValidadorImagem.ValidarEConverterAsync(
                    capaurl,
                    5 * 1024 * 1024);

                if (capaBytes is null)
                {
                    TempData["Erro"] = "Envie uma imagem PNG ou JPEG válida, de até 5 MB.";
                    return RedirectToAction(nameof(Index));
                }
            }

            

            var livro = new Livro
            {
                Titulo = titulo.Trim(),
                Sinopse = sinopse.Trim(),
                NumPaginas = numpaginas,
                UsuarioId = usuario.IdUsuario,
                EditoraId = 1,
                CapaURL = capaBytes
            };

            livro.Generos.Add(generoRegistro);
            livro.Autors.Add(autorRegistro);

            _context.Livros.Add(livro);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> CriarCard(int livroid)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == usuarioId);

            var idlivro = await _context.Livros
                .FirstOrDefaultAsync(l => l.IdLivro == livroid &&
                    (l.UsuarioId == null || l.UsuarioId == usuarioId));

            if (usuario == null || idlivro == null)
            {
                return NotFound();
            }

            var jaEstaNaEstante = await _context.Estantes
                .AnyAsync(e => e.UsuarioId == usuarioId && e.LivroId == livroid);
            if (jaEstaNaEstante)
            {
                return RedirectToAction(nameof(Index));
            }

            Estante estante = new Estante
            {
                LivroId = idlivro.IdLivro,
                PaginaAtual = null,
                StatusId = 1,
                UsuarioId = usuario.IdUsuario
            };

            Avaliacao avaliacao = new Avaliacao
            {
                Nota = 0,
                UsuarioId = usuario.IdUsuario,
                LivroId = idlivro.IdLivro
            };

            _context.Estantes.Add(estante);
            var avaliacaoExistente = await _context.Avaliacaos
                .AnyAsync(a => a.UsuarioId == usuarioId && a.LivroId == livroid);
            if (!avaliacaoExistente)
            {
                _context.Avaliacaos.Add(avaliacao);
            }
            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public async Task<IActionResult> Excluir(int id)
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            if (usuarioId is null)
                return RedirectToAction("Index", "Login");

            var estante = await _context.Estantes
                .FirstOrDefaultAsync(e => e.IdEstante == id && e.UsuarioId == usuarioId);

            if (estante == null)
            {
                return NotFound();
            }

            _context.Estantes.Remove(estante);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index", "Livro");
        }

        [HttpPost]
        public async Task<IActionResult> ExcluirLivro(int livroId)
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            if (usuarioId is null)
                return RedirectToAction("Index", "Login");

            var livroParaExcluir = await _context.Livros
                .Include(l => l.Autors)
                .Include(g => g.Generos)
                .FirstOrDefaultAsync(l => l.IdLivro == livroId && l.UsuarioId == usuarioId);

            if (livroParaExcluir == null)
            {
                return NotFound();
            }

            var possuiDadosDeOutroUsuario =
                await _context.Estantes.AnyAsync(e =>
                    e.LivroId == livroId && e.UsuarioId != usuarioId) ||
                await _context.Avaliacaos.AnyAsync(a =>
                    a.LivroId == livroId && a.UsuarioId != usuarioId);

            if (possuiDadosDeOutroUsuario)
            {
                TempData["Erro"] = "Não é possível excluir este livro enquanto houver dados de outros usuários associados.";
                return RedirectToAction(nameof(Index));
            }

            livroParaExcluir.Autors.Clear();
            livroParaExcluir.Generos.Clear();

            var avaliacoes = await _context.Avaliacaos
                .Where(a => a.LivroId == livroId && a.UsuarioId == usuarioId)
                .ToListAsync();
            _context.Avaliacaos.RemoveRange(avaliacoes);

            var estantes = await _context.Estantes
                .Where(e => e.LivroId == livroId && e.UsuarioId == usuarioId)
                .ToListAsync();
            _context.Estantes.RemoveRange(estantes);

            _context.Livros.Remove(livroParaExcluir);
            await _context.SaveChangesAsync();

            return RedirectToAction("Index", "Livro");
        }

        [HttpGet]
        public async Task<IActionResult> Editar(int id)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var livrosEstante = await _context.Estantes
                .Include(l => l.Livro)
                .Include(e => e.Status)
                .FirstOrDefaultAsync(l => l.IdEstante == id && l.UsuarioId == usuarioId);

            if (livrosEstante == null)
            {
                return NotFound();
            }

            var avaliacao = await _context.Avaliacaos
                .FirstOrDefaultAsync(a => a.LivroId == livrosEstante.LivroId && a.UsuarioId == usuarioId);

            EditarEstanteViewModel vm = new EditarEstanteViewModel
            {
                IdEstante = livrosEstante.IdEstante,
                IdLivro = livrosEstante.LivroId,
                PaginaAtual = livrosEstante.PaginaAtual,
                IdStatus = livrosEstante.StatusId,
                IdAvaliacao = avaliacao?.IdAvaliacao ?? 0,
                Nota = avaliacao?.Nota ?? 0,
                DataAvaliacao = avaliacao?.DataAvaliacao ?? DateTime.UtcNow,
                UsuarioId = livrosEstante.UsuarioId,
                Comentario = avaliacao?.Comentario,
                Titulo = livrosEstante.Livro.Titulo,
                CapaURL = livrosEstante.Livro.CapaURL,

                Estados = await _context.EstadoLeituras.ToListAsync(),
                Avaliars = await _context.Avaliacaos.ToListAsync(),
                Estantes = await _context.Estantes.ToListAsync()
            };

            return View("Editar", vm);
        }

        [HttpPost]
        public async Task<IActionResult> Editar(EditarEstanteViewModel vm)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var livrosEstante = await _context.Estantes
                .Include(l => l.Livro)
                .FirstOrDefaultAsync(e => e.IdEstante == vm.IdEstante && usuarioId == e.UsuarioId);

            if (livrosEstante == null)
            {
                return NotFound();
            }

            var avaliacao = await _context.Avaliacaos
                .FirstOrDefaultAsync(a =>
                    a.LivroId == livrosEstante.LivroId &&
                    a.UsuarioId == usuarioId);

            var statusValido = await _context.EstadoLeituras
                .AnyAsync(s => s.IdStatus == vm.IdStatus);

            if (!statusValido)
                ModelState.AddModelError(nameof(vm.IdStatus), "Estado inválido.");

            if (vm.Comentario?.Length > 3000)
                ModelState.AddModelError(nameof(vm.Comentario), "Comentário muito longo.");

            if (vm.PaginaAtual is < 0)
                ModelState.AddModelError(nameof(vm.PaginaAtual), "Página inválida.");

            if (vm.Nota is < 0 or > 5)
                ModelState.AddModelError(nameof(vm.Nota), "A nota deve estar entre 0 e 5.");

            if (livrosEstante.Livro.NumPaginas is int totalPaginas &&
                vm.PaginaAtual is int pagina && pagina > totalPaginas)
            {
                ModelState.AddModelError(nameof(vm.PaginaAtual),
                    "A página atual não pode ultrapassar o total do livro.");
            }

            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            livrosEstante.PaginaAtual = vm.PaginaAtual;
            livrosEstante.StatusId = vm.IdStatus;

            if (avaliacao != null)
            {
                avaliacao.Nota = vm.Nota;
                avaliacao.Comentario = vm.Comentario;
                avaliacao.DataAvaliacao = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            return RedirectToAction("Index");
        }

        [HttpPost]
        [RequestSizeLimit(7 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 7 * 1024 * 1024)]
        public async Task<IActionResult> EditarFoto(IFormFile capafile, int IdLivro)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var livro = await _context.Livros
                .FirstOrDefaultAsync(e => e.IdLivro == IdLivro && e.UsuarioId == usuarioId);

            if (livro == null)
            {
                return NotFound();
            }

            var estante = await _context.Estantes
                .FirstOrDefaultAsync(e => e.LivroId == IdLivro && e.UsuarioId == usuarioId);

            var capaBytes = await ValidadorImagem.ValidarEConverterAsync(
                capafile,
                5 * 1024 * 1024);

            if (capaBytes is null)
            {
                TempData["Erro"] = "Envie uma imagem PNG ou JPEG válida, de até 5 MB.";

                if (estante != null)
                {
                    return RedirectToAction("Editar", new { id = estante.IdEstante });
                }

                return RedirectToAction("Index");
            }

            livro.CapaURL = capaBytes;

            await _context.SaveChangesAsync();

            if (estante != null)
            {
                return RedirectToAction("Editar", new { id = estante.IdEstante });
            }

            return RedirectToAction("Index");
        }

        [HttpGet]
        public async Task<IActionResult> BuscarPerfil()
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return Json(null);
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == usuarioId);

            if (usuario == null)
            {
                return Json(null);
            }

            var viewModel = new PerfilViewModel
            {
                Nome = usuario.Nome,
                Genero = usuario.Genero,
                Descricao = usuario.Descricao,
                FotoURL = usuario.FotoURL
            };

            return Json(viewModel);
        }

        [HttpPost]
        [RequestSizeLimit(3 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 3 * 1024 * 1024)]
        public async Task<IActionResult> AtualizarPerfil(PerfilViewModel model)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(u => u.IdUsuario == usuarioId);

            if (usuario == null)
            {
                return RedirectToAction("Index", "Login");
            }

            usuario.Nome = model.Nome;
            usuario.Genero = model.Genero;
            usuario.Descricao = model.Descricao;

            const long limiteFoto = 2 * 1024 * 1024; // 2 MB

            if (model.Foto is not null && model.Foto.Length > 0)
            {
                var fotoBytes = await ValidadorImagem.ValidarEConverterAsync(
                    model.Foto,
                    limiteFoto);

                if (fotoBytes is null)
                {
                    ModelState.AddModelError(
                        "Foto",
                        "Envie uma imagem PNG ou JPEG válida, de até 2 MB.");

                    return BadRequest(ModelState);
                }

                usuario.FotoURL = $"data:image/png;base64,{Convert.ToBase64String(fotoBytes)}";
            }

            await _context.SaveChangesAsync();

            TempData["Sucesso"] = "Perfil atualizado com sucesso!";
            return RedirectToAction("Index");
        }
    }
}
