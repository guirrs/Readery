using Microsoft.AspNetCore.Http;
using SixLabors.ImageSharp;

namespace ReaderyMVC.Services;

public static class ValidadorImagem
{
    public static async Task<bool> EhImagemValida(
        IFormFile? arquivo,
        long tamanhoMaximoBytes)
    {
        if (arquivo is null ||
            arquivo.Length == 0 ||
            arquivo.Length > tamanhoMaximoBytes)
        {
            return false;
        }

        try
        {
            await using var stream = arquivo.OpenReadStream();

            var formato = await Image.DetectFormatAsync(stream);

            if (formato is null ||
                (formato.Name != "JPEG" && formato.Name != "PNG"))
            {
                return false;
            }

            stream.Position = 0;

            using var imagem = await Image.LoadAsync(stream);

            return imagem.Width > 0 &&
                   imagem.Height > 0 &&
                   imagem.Width <= 4000 &&
                   imagem.Height <= 4000;
        }
        catch
        {
            // Arquivo que não pôde ser reconhecido/decodificado.
            return false;
        }
    }
}