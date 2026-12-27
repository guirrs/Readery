using System.ComponentModel.DataAnnotations;
using Microsoft.Data.SqlClient;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ReaderyMVC.Models;
using ReaderyMVC.Services;
using ReaderyMVC.Data;
using Readery.Services;
using Microsoft.AspNetCore.Identity;

namespace ReaderyMVC.Controllers
{
    public class CadastroController : Controller
    {
        private readonly IPasswordHasher<Usuario> _passwordHasher;
        private readonly AppDbContext _context;
        private readonly ILogger<CadastroController> _logger;

        public CadastroController(
            AppDbContext context,
            IPasswordHasher<Usuario> passwordHasher,
            ILogger<CadastroController> logger)
        {
            _context = context;
            _passwordHasher = passwordHasher;
            _logger = logger;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        //* Dados do usuario
        public async Task<IActionResult> Criar(string nome, string email, string senha)
        {
            if (string.IsNullOrWhiteSpace(senha) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(nome))
            {
                ViewBag.Erro = "Preencha todos os campos";
                return View("Index");
            }

            nome = nome.Trim();
            email = email.Trim().ToLowerInvariant();

            if (!new EmailAddressAttribute().IsValid(email) || await _context.Usuarios.AnyAsync(u => u.Email == email))
            {
                ViewBag.Erro = "E-mail inválido ou já cadastrado.";
                return View("Index");
            }


            if (senha.Length < 8)
            {
                ViewBag.Erro = "A senha deve conter pelo menos 8 caracteres";
                return View("Index");
            }

            var data = DateTime.UtcNow;

            Usuario usuario = new Usuario
            {
                Nome = nome,
                Email = email,
                FotoURL = null,
                DataCadastro = data
            };


            usuario.SenhaHash = _passwordHasher.HashPassword(usuario, senha);

            _context.Usuarios.Add(usuario);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException ex) when (
                ex.GetBaseException() is SqlException sqlException &&
                (sqlException.Number == 2601 || sqlException.Number == 2627))
            {
                ViewBag.Erro = "E-mail inválido ou já cadastrado.";
                return View("Index");
            }

            //* Envio do email

            EmailService emailService = new EmailService(email);

            try
            {
                await emailService.EnviarEmail();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Falha ao enviar o e-mail de boas-vindas.");
            }

            return RedirectToAction("Index", "Home");
        }
    }
}
