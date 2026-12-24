using System.Security.Claims;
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

        public CadastroController(AppDbContext context, IPasswordHasher<Usuario> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        //* Dados do usuario
        public async Task<IActionResult> Criar(string nome, string email, string senha)
        {
            if (string.IsNullOrWhiteSpace(senha) || string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(nome))
            {
                ViewBag.Erro = "Preencha todos os campos";
                return View("Index");
            }

            if (senha.Length < 8)
            {
                ViewBag.Erro = "A senha deve conter pelo menos 8 caracteres";
                return View("Index");
            }

            //* Mudando a senha para string por conta do login da Google
            byte[] senhaBytes = HashService.GerarHashBytes(senha);

            //? -3 por conta do local da nuvem
            var data = DateTime.Now;
            data.AddHours(-3);

            Usuario usuario = new Usuario
            {
                Nome = nome,
                Email = email,
                FotoURL = null,
                DataCadastro = data
            };


            usuario.SenhaHash = _passwordHasher.HashPassword(usuario, senha);

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();

            //* Envio do email

            EmailService emailService = new EmailService(email);

            var user = await _context.Usuarios.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                return View("Index");
            }

            emailService.EnviarEmail();

            return RedirectToAction("Index", "Home");
        }
    }
}