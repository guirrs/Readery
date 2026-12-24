using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using ReaderyMVC.Data;
using ReaderyMVC.Models;
using ReaderyMVC.Services;

namespace ReaderyMVC.Controllers
{
    public class LoginController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IPasswordHasher<Usuario> _passwordHasher;

        public LoginController(AppDbContext context, IPasswordHasher<Usuario> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        [EnableRateLimiting("login")]
        public async Task<IActionResult> Entrar(string email, string senha)
        {
            if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(senha))
            {
                ViewBag.Erro = "Preencha todos os campos.";
                return View("Index");
            }

            var usuario = await _context.Usuarios
                .FirstOrDefaultAsync(usuario => usuario.Email == email);

            if (usuario == null)
            {
                ViewBag.Erro = "E-mail ou senha incorretos.";
                return View("Index");
            }

            bool senhaValida = false;

            if (!string.IsNullOrEmpty(usuario.SenhaHash))
            {
                var resultado = _passwordHasher.VerifyHashedPassword(
                    usuario,
                    usuario.SenhaHash,
                    senha);

                senhaValida =
                    resultado != PasswordVerificationResult.Failed;
            }
            else if (usuario.SenhaHashLegado is not null)
            {
                // Compatibilidade temporária com contas antigas
                var hashAntigo = HashService.GerarHashBytes(senha);
                senhaValida = usuario.SenhaHashLegado is not null &&
                              usuario.SenhaHashLegado.SequenceEqual(hashAntigo);

                if (senhaValida)
                {
                    usuario.SenhaHash = _passwordHasher.HashPassword(usuario, senha);
                    usuario.SenhaHashLegado = null;
                    await _context.SaveChangesAsync();
                }
            }

            if (!senhaValida)
            {
                ViewBag.Erro = "E-mail ou senha incorretos.";
                return View("Index");
            }

            HttpContext.Session.SetString("UsuarioNome", usuario.Nome);
            HttpContext.Session.SetInt32("UsuarioId", usuario.IdUsuario);

            return RedirectToAction("Index", "Livro");
        }

        public IActionResult Sair()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Index");
        }
    }
}