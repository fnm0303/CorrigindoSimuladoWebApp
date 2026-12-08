namespace CorrigindoSimuladoWebApp.Modulos.Correcoes.Dominio;

public static class LimitesCorrecao
{
    // Quantidade máxima de gabaritos aceita em um único envio em lote.
    public const int MaximoGabaritosPorLote = 50;

    // Tamanho máximo aceito para cada imagem enviada (10 MB).
    public const long TamanhoMaximoPorImagemBytes = 10L * 1024 * 1024;

    // Tamanho máximo do corpo de uma requisição de lote (50 imagens).
    public const long TamanhoMaximoLoteBytes = 200L * 1024 * 1024;
}
