namespace ReaderyMVC.Models;

public class TokenRedefinicaoSenha
{
    public int Id { get; set; }

    public int UsuarioId { get; set; }

    // Guardamos o hash, não o token enviado por e-mail.
    public string TokenHash { get; set; } = null!;

    public DateTime ExpiraEmUtc { get; set; }

    public DateTime? UsadoEmUtc { get; set; }
}