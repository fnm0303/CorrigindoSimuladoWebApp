using CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Arquivos;
using CorrigindoSimuladoWebApp.Modulos.Alunos.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Correcoes.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Provas.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Turmas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;

/// <summary>
/// Importa, uma única vez (de forma idempotente), os dados gravados pelo
/// aplicativo antigo em dados.json para o banco de dados relacional.
/// </summary>
public static class ImportadorDadosJson
{
    private const string Argumento = "--importar-json";

    /// <summary>
    /// Lê a linha de comando procurando por --importar-json [caminho].
    /// Sem caminho, usa o dados.json padrão do aplicativo antigo.
    /// </summary>
    public static bool TentarObterCaminho(string[] args, out string caminhoArquivo)
    {
        caminhoArquivo = ContextoJson.ObterCaminhoPadrao();

        for (int i = 0; i < args.Length; i++)
        {
            string argumento = args[i];

            if (string.Equals(argumento, Argumento, StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
                {
                    caminhoArquivo = args[i + 1];
                }

                return true;
            }

            if (argumento.StartsWith(Argumento + "=", StringComparison.OrdinalIgnoreCase))
            {
                string valor = argumento[(Argumento.Length + 1)..];

                if (!string.IsNullOrWhiteSpace(valor))
                {
                    caminhoArquivo = valor;
                }

                return true;
            }
        }

        return false;
    }

    public static int Importar(IServiceProvider services, string caminhoArquivo)
    {
        using IServiceScope escopo = services.CreateScope();

        ContextoBanco contexto = escopo.ServiceProvider.GetRequiredService<ContextoBanco>();

        ILogger logger = escopo.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("ImportacaoJson");

        if (!File.Exists(caminhoArquivo))
        {
            Console.Error.WriteLine($"Arquivo não encontrado: {caminhoArquivo}");
            return 1;
        }

        Console.WriteLine($"Importando dados de: {caminhoArquivo}");

        try
        {
            ContextoJson origem = new(caminhoArquivo);
            origem.Carregar();

            Contagem turmas = ImportarTurmas(contexto, origem.Turmas);
            contexto.SaveChanges();

            Dictionary<Guid, Turma> turmasPorId = contexto.Turmas.ToDictionary(turma => turma.Id);

            Contagem alunos = ImportarAlunos(contexto, origem.Alunos, turmasPorId, logger);
            Contagem provas = ImportarProvas(contexto, origem.Provas, turmasPorId, logger);
            contexto.SaveChanges();

            Dictionary<Guid, Aluno> alunosPorId = contexto.Alunos.ToDictionary(aluno => aluno.Id);
            Dictionary<Guid, Prova> provasPorId = contexto.Provas.ToDictionary(prova => prova.Id);

            Contagem correcoes = ImportarCorrecoes(contexto, origem.Correcoes, alunosPorId, provasPorId, logger);
            contexto.SaveChanges();

            Console.WriteLine();
            Console.WriteLine("Importação concluída:");
            ImprimirContagem("Turmas", turmas);
            ImprimirContagem("Alunos", alunos);
            ImprimirContagem("Provas", provas);
            ImprimirContagem("Correções", correcoes);

            return 0;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha ao importar os dados do arquivo {Caminho}.", caminhoArquivo);
            Console.Error.WriteLine($"Falha na importação: {ex.Message}");
            return 1;
        }
    }

    private static Contagem ImportarTurmas(ContextoBanco contexto, List<Turma> turmasOrigem)
    {
        Contagem contagem = new();

        HashSet<Guid> idsExistentes = contexto.Turmas
            .Select(turma => turma.Id)
            .ToHashSet();

        foreach (Turma turmaOrigem in turmasOrigem)
        {
            if (!idsExistentes.Add(turmaOrigem.Id))
            {
                contagem.Ignorados++;
                continue;
            }

            Turma novaTurma = new(turmaOrigem.Nome, turmaOrigem.Curso, turmaOrigem.AnoLetivo)
            {
                Id = turmaOrigem.Id
            };

            contexto.Turmas.Add(novaTurma);
            contagem.Importados++;
        }

        return contagem;
    }

    private static Contagem ImportarAlunos(
        ContextoBanco contexto,
        List<Aluno> alunosOrigem,
        Dictionary<Guid, Turma> turmasPorId,
        ILogger logger)
    {
        Contagem contagem = new();

        HashSet<Guid> idsExistentes = contexto.Alunos
            .Select(aluno => aluno.Id)
            .ToHashSet();

        foreach (Aluno alunoOrigem in alunosOrigem)
        {
            if (!idsExistentes.Add(alunoOrigem.Id))
            {
                contagem.Ignorados++;
                continue;
            }

            Guid turmaId = alunoOrigem.Turma?.Id ?? Guid.Empty;

            if (!turmasPorId.TryGetValue(turmaId, out Turma? turma))
            {
                logger.LogWarning(
                    "Aluno '{Nome}' ({Id}) ignorado: a turma {TurmaId} não existe.",
                    alunoOrigem.Nome,
                    alunoOrigem.Id,
                    turmaId);

                contagem.Ignorados++;
                continue;
            }

            Aluno novoAluno = new(alunoOrigem.NumeroDeMatricula, alunoOrigem.Nome, turma)
            {
                Id = alunoOrigem.Id
            };

            contexto.Alunos.Add(novoAluno);
            contagem.Importados++;
        }

        return contagem;
    }

    private static Contagem ImportarProvas(
        ContextoBanco contexto,
        List<Prova> provasOrigem,
        Dictionary<Guid, Turma> turmasPorId,
        ILogger logger)
    {
        Contagem contagem = new();

        HashSet<Guid> idsExistentes = contexto.Provas
            .Select(prova => prova.Id)
            .ToHashSet();

        foreach (Prova provaOrigem in provasOrigem)
        {
            if (!idsExistentes.Add(provaOrigem.Id))
            {
                contagem.Ignorados++;
                continue;
            }

            Guid turmaId = provaOrigem.Turma?.Id ?? Guid.Empty;

            if (!turmasPorId.TryGetValue(turmaId, out Turma? turma))
            {
                logger.LogWarning(
                    "Prova '{Nome}' ({Id}) ignorada: a turma {TurmaId} não existe.",
                    provaOrigem.Nome,
                    provaOrigem.Id,
                    turmaId);

                contagem.Ignorados++;
                continue;
            }

            Prova novaProva = new(
                provaOrigem.Nome,
                provaOrigem.QuantidadeQuestoes,
                provaOrigem.GabaritoCorreto,
                turma)
            {
                Id = provaOrigem.Id
            };

            contexto.Provas.Add(novaProva);
            contagem.Importados++;
        }

        return contagem;
    }

    private static Contagem ImportarCorrecoes(
        ContextoBanco contexto,
        List<Correcao> correcoesOrigem,
        Dictionary<Guid, Aluno> alunosPorId,
        Dictionary<Guid, Prova> provasPorId,
        ILogger logger)
    {
        Contagem contagem = new();

        HashSet<Guid> idsExistentes = contexto.Correcoes
            .Select(correcao => correcao.Id)
            .ToHashSet();

        // O banco tem índice único em (ProvaId, AlunoId): o mesmo par não pode
        // ser importado duas vezes.
        HashSet<(Guid ProvaId, Guid AlunoId)> paresExistentes = contexto.Correcoes
            .Select(correcao => new
            {
                ProvaId = EF.Property<Guid>(correcao, "ProvaId"),
                AlunoId = EF.Property<Guid>(correcao, "AlunoId")
            })
            .AsEnumerable()
            .Select(correcao => (correcao.ProvaId, correcao.AlunoId))
            .ToHashSet();

        foreach (Correcao correcaoOrigem in correcoesOrigem)
        {
            if (!idsExistentes.Add(correcaoOrigem.Id))
            {
                contagem.Ignorados++;
                continue;
            }

            Guid alunoId = correcaoOrigem.Aluno?.Id ?? Guid.Empty;
            Guid provaId = correcaoOrigem.Prova?.Id ?? Guid.Empty;

            if (!alunosPorId.TryGetValue(alunoId, out Aluno? aluno) ||
                !provasPorId.TryGetValue(provaId, out Prova? prova))
            {
                logger.LogWarning(
                    "Correção {Id} ignorada: aluno {AlunoId} ou prova {ProvaId} não encontrados.",
                    correcaoOrigem.Id,
                    alunoId,
                    provaId);

                contagem.Ignorados++;
                continue;
            }

            if (!paresExistentes.Add((prova.Id, aluno.Id)))
            {
                logger.LogWarning(
                    "Correção {Id} ignorada: já existe uma correção do aluno {AlunoId} na prova {ProvaId}.",
                    correcaoOrigem.Id,
                    aluno.Id,
                    prova.Id);

                contagem.Ignorados++;
                continue;
            }

            Correcao novaCorrecao = new(prova, aluno, correcaoOrigem.GabaritoAluno)
            {
                Id = correcaoOrigem.Id,

                // Preserva o resultado histórico gravado no arquivo.
                NumeroAcertos = correcaoOrigem.NumeroAcertos
            };

            contexto.Correcoes.Add(novaCorrecao);
            contagem.Importados++;
        }

        return contagem;
    }

    private static void ImprimirContagem(string nome, Contagem contagem)
    {
        Console.WriteLine(
            $"  {nome,-10} {contagem.Importados,4} importado(s), {contagem.Ignorados,4} ignorado(s)");
    }

    private sealed class Contagem
    {
        public int Importados { get; set; }
        public int Ignorados { get; set; }
    }
}
