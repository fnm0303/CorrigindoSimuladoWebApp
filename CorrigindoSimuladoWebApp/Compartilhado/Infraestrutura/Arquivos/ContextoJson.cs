using System.Text.Json;
using System.Text.Json.Serialization;
using CorrigindoSimuladoWebApp.Modulos.Alunos.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Correcoes.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Provas.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Turmas.Dominio;

namespace CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Arquivos;

public class ContextoJson
{
    private readonly string caminhoArquivoDados;

    public List<Turma> Turmas { get; set; } = new List<Turma>();
    public List<Aluno> Alunos { get; set; } = new List<Aluno>();
    public List<Prova> Provas { get; set; } = new List<Prova>();
    public List<Correcao> Correcoes { get; set; } = new List<Correcao>();
    public ContextoJson() : this(ObterCaminhoPadrao())
    {
        Directory.CreateDirectory(Path.GetDirectoryName(caminhoArquivoDados)!);
    }

    public ContextoJson(string caminhoArquivoDados)
    {
        this.caminhoArquivoDados = caminhoArquivoDados;
    }

    /// <summary>
    /// Caminho do arquivo usado pelo aplicativo antigo (persistência em JSON).
    /// </summary>
    public static string ObterCaminhoPadrao()
    {
        string caminhoAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        string caminhoDiretorioAplicativo = Path.Join(caminhoAppData, "CorrigindoSimulado-WebApp");

        return Path.Join(caminhoDiretorioAplicativo, "dados.json");
    }

    public void Salvar()
    {
        JsonSerializerOptions options = new JsonSerializerOptions();
        options.WriteIndented = true;
        options.ReferenceHandler = ReferenceHandler.Preserve;

        string jsonString = JsonSerializer.Serialize(this, options);

        File.WriteAllText(caminhoArquivoDados, jsonString);
    }

    public void Carregar()
    {
        if (!File.Exists(caminhoArquivoDados))
            return;

        string jsonString = File.ReadAllText(caminhoArquivoDados);

        JsonSerializerOptions options = new JsonSerializerOptions();
        options.WriteIndented = true;
        options.ReferenceHandler = ReferenceHandler.Preserve;

        ContextoJson? contextoSalvo =
            JsonSerializer.Deserialize<ContextoJson>(jsonString, options);

        if (contextoSalvo == null)
            return;

        Carregar(contextoSalvo);
    }

    private void Carregar(ContextoJson contexto)
    {
        Turmas = contexto.Turmas;
        Alunos = contexto.Alunos;
        Provas = contexto.Provas;
        Correcoes = contexto.Correcoes;
    }
}
