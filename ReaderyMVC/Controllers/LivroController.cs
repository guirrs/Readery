
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Identity.Client;
using NuGet.Protocol.Plugins;
using ReaderyMVC.Data;
using ReaderyMVC.Models;

namespace ReaderyMVC.Controllers
{
    public class LivroController : Controller
    {
        private readonly AppDbContext _context;

        public LivroController(AppDbContext context)
        {
            _context = context;
        }

        public IActionResult Index(string? busca = null, string? buscacard = null)
        {

            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var usuario = _context.Usuarios.FirstOrDefault(u => u.IdUsuario == usuarioId);

            var todosOsLivrinhos = _context.Livros.AsQueryable();
            var avaliacaousuario = _context.Avaliacaos.AsQueryable();
            var estanteCompleta = _context.Estantes.Include(a => a.Status).Include(e => e.Livro).ThenInclude(l => l.Generos).AsQueryable();



            if (!string.IsNullOrWhiteSpace(busca))
            {
                string termoBuscaLower = busca.ToLower();
                todosOsLivrinhos = todosOsLivrinhos.Where(livro => livro.Titulo.ToLower().Contains(termoBuscaLower));
            }

            // if(!string.IsNullOrWhiteSpace(buscacard))
            // {
            //     string termoBuscaCardLower = buscacard.ToLower();
            //     estanteCompleta = estanteCompleta.Where(e => e.Titulo.ToLower().Contains(estanteCompleta));
            // }

            LivroEstanteViewModel viewModel = new LivroEstanteViewModel
            {
                Livros = todosOsLivrinhos.Where(liv => liv.UsuarioId == null || liv.UsuarioId == usuarioId).OrderBy(l => l.Titulo).ToList(),
                Estantes = estanteCompleta.Where(e => e.UsuarioId == usuarioId).ToList(),
                Avaliacaos = avaliacaousuario.ToList(),
                Generos = _context.Generos
                    .Where(g => g.Livros.Any())
                    .OrderBy(g => g.NomeGenero)
                    .ToList(),
                BuscaCard = buscacard,
                Busca = busca
            };

            return View(viewModel);
        }

        [HttpPost]
        public IActionResult Criar(string titulo, string autor, int generoId, string sinopse, int numpaginas, IFormFile? capaurl)
        {

            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            if (string.IsNullOrWhiteSpace(titulo) || string.IsNullOrWhiteSpace(sinopse) ||
                string.IsNullOrWhiteSpace(autor) || generoId <= 0 || numpaginas <= 0)
            {
                TempData["Erro"] = "Preencha os campos corretamente e selecione um gênero.";
                return RedirectToAction(nameof(Index));
            }

            var usuario = _context.Usuarios.FirstOrDefault(u => u.IdUsuario == usuarioId);
            if (usuario == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var autores = _context.Autors.FirstOrDefault(a => a.NomeAutor.ToLower() == autor.ToLower());
            var generoliterario = _context.Generos
                .Where(g => g.Livros.Any())
                .FirstOrDefault(g => g.IdGenero == generoId);

            if (generoliterario == null)
            {
                TempData["Erro"] = "O gênero selecionado não está mais disponível.";
                return RedirectToAction(nameof(Index));
            }

            if (autores == null)
            {
                autores = new Autor
                {
                    NomeAutor = autor
                };
            }

            Livro livro = new Livro
            {
                Titulo = titulo,
                Sinopse = sinopse,
                NumPaginas = numpaginas,
                UsuarioId = usuario.IdUsuario,
                EditoraId = 1

            };

            if(capaurl != null)
            {
            using (var ms = new MemoryStream())
            {
                capaurl.CopyTo(ms);
                livro.CapaURL = ms.ToArray();
            }
            }

            livro.Generos.Add(generoliterario);
            livro.Autors.Add(autores);



            _context.Livros.Add(livro);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult CriarCard(int livroid)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var usuario = _context.Usuarios.FirstOrDefault(u => u.IdUsuario == usuarioId);

            var idlivro = _context.Livros.FirstOrDefault(u => u.IdLivro == livroid);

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
            _context.Avaliacaos.Add(avaliacao);
            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult Excluir(int id)
        {
            var estante = _context.Estantes.FirstOrDefault(e => e.IdEstante == id);

            if (estante == null)
            {
                return NotFound();
            }

            _context.Estantes.Remove(estante);
            _context.SaveChanges();

            return RedirectToAction("Index", "Livro");
        }

        [HttpPost]
        public IActionResult ExcluirLivro(int livroId)
        {
            var livroParaExcluir = _context.Livros.Include(l => l.Autors).Include(g => g.Generos).FirstOrDefault(l => l.IdLivro == livroId);

            if (livroParaExcluir == null)
            {
                return NotFound();
            }

            livroParaExcluir.Autors.Clear();
            livroParaExcluir.Generos.Clear();

            var avaliacoes = _context.Avaliacaos.Where(a => a.LivroId == livroId).ToList();
            _context.Avaliacaos.RemoveRange(avaliacoes);

            var estantes = _context.Estantes.Where(e => e.LivroId == livroId).ToList();
            _context.Estantes.RemoveRange(estantes);

            _context.Livros.Remove(livroParaExcluir);
            _context.SaveChanges();

            return RedirectToAction("Index", "Livro");
        }


        [HttpGet]
        public IActionResult Editar(int id)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var livrosEstante = _context.Estantes.Include(l => l.Livro).Include(e => e.Status).FirstOrDefault(l => l.IdEstante == id);
            var Avaliacao = _context.Avaliacaos.FirstOrDefault(a => a.LivroId == livrosEstante.LivroId);

            if (livrosEstante == null)
            {
                return NotFound();
            }

            EditarEstanteViewModel vm = new EditarEstanteViewModel
            {
                IdEstante = livrosEstante.IdEstante,
                IdLivro = livrosEstante.LivroId,
                PaginaAtual = livrosEstante.PaginaAtual,
                IdStatus = livrosEstante.StatusId,
                IdAvaliacao = Avaliacao.IdAvaliacao,
                Nota = Avaliacao.Nota,
                DataAvaliacao = Avaliacao.DataAvaliacao,
                UsuarioId = livrosEstante.UsuarioId,
                Comentario = Avaliacao.Comentario,
                Titulo = livrosEstante.Livro.Titulo,
                CapaURL = livrosEstante.Livro.CapaURL,

                Estados = _context.EstadoLeituras.ToList(),
                Avaliars = _context.Avaliacaos.ToList(),
                Estantes = _context.Estantes.ToList()
            };

            return View("Editar", vm);
        }

        [HttpPost]
        public IActionResult Editar(EditarEstanteViewModel vm)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var livrosEstante = _context.Estantes.Include(l => l.Livro).FirstOrDefault(e => e.IdEstante == vm.IdEstante);
            var Avaliacao = _context.Avaliacaos.FirstOrDefault(a => a.LivroId == livrosEstante.LivroId);

            if (livrosEstante == null)
            {
                return NotFound();
            }

            livrosEstante.PaginaAtual = vm.PaginaAtual;
            livrosEstante.StatusId = vm.IdStatus;
            Avaliacao.Nota = vm.Nota;
            Avaliacao.Comentario = vm.Comentario;
            Avaliacao.DataAvaliacao = vm.DataAvaliacao;

            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult EditarFoto(IFormFile capafile, int IdLivro)
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");


            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var livro = _context.Livros.FirstOrDefault(e => e.IdLivro == IdLivro);

            using (var ms = new MemoryStream())
            {
                capafile.CopyTo(ms);
                livro.CapaURL = ms.ToArray();
                _context.SaveChanges();
            }

            var estante = _context.Estantes.FirstOrDefault(e => e.LivroId == IdLivro && e.UsuarioId == usuarioId);

            if (estante != null)
            {
                return RedirectToAction("Editar", new { id = estante.IdEstante });
            }

            _context.SaveChanges();

            return RedirectToAction("Index");
        }

        [HttpGet]
        public IActionResult BuscarPerfil()
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            // Se nao estiver logado, retorna nulo (depende da sessao real)
            if (usuarioId == null)
            {
                return Json(null);
            }

            var usuario = _context.Usuarios.FirstOrDefault
                (u => u.IdUsuario == usuarioId);

            if (usuario == null)
            {
                return Json(null);
            }

            var viewModel = new PerfilViewModel
            {
                Nome = usuario.Nome,
                Genero = usuario.Genero, // OK: Sincronizado com DB
                Descricao = usuario.Descricao, // OK: Sincronizado com DB
                FotoURL = usuario.FotoURL
            };

            return Json(viewModel);
        }

        //* POST – MODAL
        [HttpPost]
        public IActionResult AtualizarPerfil(PerfilViewModel model)
        {
            // Pega o ID da sessao
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            // Se nao tiver ID (sem mock), manda pra tela de login
            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            var usuario = _context.Usuarios.FirstOrDefault
                (u => u.IdUsuario == usuarioId);

            if (usuario == null)
            {
                return RedirectToAction("Index", "Login");
            }

            // --- APLICACAO DAS ALTERACOES ---
            usuario.Nome = model.Nome;
            usuario.Genero = model.Genero; // OK: Sincronizado com DB
            usuario.Descricao = model.Descricao; // OK: Sincronizado com DB

            // Logica de foto
            if (model.Foto != null && model.Foto.Length > 0)
            {
                using (var ms = new MemoryStream())
                {
                    model.Foto.CopyTo(ms);
                    usuario.FotoURL = Convert.ToBase64String(ms.ToArray());
                }
            }

            // --- SAVE LIMPO ---
            _context.SaveChanges();

            TempData["Sucesso"] = "Perfil atualizado com sucesso!";
            return RedirectToAction("Index");
        }

    }
}