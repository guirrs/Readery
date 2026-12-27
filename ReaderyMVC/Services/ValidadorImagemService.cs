using Microsoft.AspNetCore.Http;
using SixLabors.ImageSharp;

namespace ReaderyMVC.Services;

public static class ValidadorImagem
{
    private const int DimensaoMaxima = 4000;
    private const long PixelsMaximos = 16_000_000;

    /// <summary>
    /// Valida o arquivo e devolve uma versão normalizada em PNG.
    /// Retorna null quando o arquivo não é uma imagem permitida.
    /// </summary>
    public static async Task<byte[]?> ValidarEConverterAsync(
        IFormFile? arquivo,
        long tamanhoMaximoBytes)
    {
        if (arquivo is null || arquivo.Length <= 0 || arquivo.Length > tamanhoMaximoBytes)
        {
            return null;
        }

        try
        {
            await using var entrada = arquivo.OpenReadStream();

            // Detecta o formato pelo conteúdo, não pelo nome ou ContentType enviado pelo navegador.
            var formato = await Image.DetectFormatAsync(entrada);
            if (formato is null ||
                (!formato.Name.Equals("JPEG", StringComparison.OrdinalIgnoreCase) &&
                 !formato.Name.Equals("PNG", StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            entrada.Position = 0;

            // Identifica dimensões antes de alocar a imagem decodificada.
            var info = await Image.IdentifyAsync(entrada);
            if (info is null ||
                info.Width <= 0 ||
                info.Height <= 0 ||
                info.Width > DimensaoMaxima ||
                info.Height > DimensaoMaxima ||
                (long)info.Width * info.Height > PixelsMaximos)
            {
                return null;
            }

            entrada.Position = 0;
            using var imagem = await Image.LoadAsync(entrada);

            // Regrava em um formato único para remover dados não necessários do arquivo recebido.
            await using var saida = new MemoryStream();
            await imagem.SaveAsPngAsync(saida);
            return saida.ToArray();
        }
        catch (Exception)
        {
            // Arquivos inválidos, truncados ou que não podem ser decodificados são recusados.
            return null;
        }
    }
}
