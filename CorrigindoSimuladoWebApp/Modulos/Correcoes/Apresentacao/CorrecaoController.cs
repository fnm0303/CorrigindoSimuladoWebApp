using CorrigindoSimuladoWebApp.Modulos.Alunos.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Alunos.Infraestrutura;
using CorrigindoSimuladoWebApp.Modulos.Correcoes.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Correcoes.Infraestrutura;
using CorrigindoSimuladoWebApp.Modulos.Provas.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Provas.Infraestrutura;
using Microsoft.AspNetCore.Mvc;

namespace CorrigindoSimuladoWebApp.Modulos.Correcoes.Apresentacao;

public sealed class CorrecaoController : Controller
{
    private readonly RepositorioCorrecaoEmArquivo repositorioCorrecao;
    private readonly RepositorioProvaEmArquivo repositorioProva;
    private readonly RepositorioAlunoEmArquivo repositorioAluno;

    public CorrecaoController(
        RepositorioCorrecaoEmArquivo repositorioCorrecao,
        RepositorioProvaEmArquivo repositorioProva,
        RepositorioAlunoEmArquivo repositorioAluno)
    {
        this.repositorioCorrecao = repositorioCorrecao;
        this.repositorioProva = repositorioProva;
        this.repositorioAluno = repositorioAluno;
    }

    [HttpGet]
    public ActionResult IndexCorrecoes()
    {
        return View("/Modulos/Correcoes/Apresentacao/Views/IndexCorrecoes.cshtml");
    }

    [HttpGet]
    public ActionResult Listar(Guid provaId)
    {
        Prova? provaSelecionada = repositorioProva.SelecionarPorId(provaId);

        if (provaSelecionada == null)
            return RedirectToAction("ListarProvasCorrigidas");

        // Filtra as correções APENAS para a prova selecionada
        // (Ajuste o "ListarCorrecaoViewModel" de acordo com o nome que você usa na sua listagem atual)
        var correcoes = repositorioCorrecao.SelecionarTodos()
            .Where(c => c.Prova.Id == provaId)
            .Select(c => new ListarCorrecaoViewModel(
                c.Id,
                c.Aluno.Nome,
                c.Prova.Nome,
                c.NumeroAcertos
            )).ToList();

        // Guardamos o nome e o ID da prova para mostrar no título da tela de listagem
        ViewBag.NomeProva = provaSelecionada.Nome;
        ViewBag.ProvaId = provaSelecionada.Id;

        return View("/Modulos/Correcoes/Apresentacao/Views/Listar.cshtml", correcoes);
    }

    [HttpGet]
    public ActionResult ListarProvasCorrigidas()
    {
        // 1. Pega todas as correções cadastradas
        var todasCorrecoes = repositorioCorrecao.SelecionarTodos();

        // 2. Filtra as provas, pegando apenas aquelas cujo ID aparece na lista de correções
        List<ListarProvasCorrigidasViewModel> provas = repositorioProva.SelecionarTodos()
            .Where(prova => todasCorrecoes.Any(correcao => correcao.Prova.Id == prova.Id)) // <-- O FILTRO MÁGICO AQUI
            .Select(p => new ListarProvasCorrigidasViewModel(p.Id, p.Nome, p.Turma.Nome))
            .ToList();

        return View("/Modulos/Correcoes/Apresentacao/Views/ListarProvasCorrigidas.cshtml", provas);
    }

    [HttpGet]
    public ActionResult Cadastrar(Guid provaId)
    {
        // 1. Busca a Prova selecionada
        Prova? prova = repositorioProva.SelecionarPorId(provaId);

        if (prova == null)
            return RedirectToAction("SelecionarProva");

        // 2. Filtra os alunos que pertencem SOMENTE à turma vinculada a esta prova
        List<SelecionarItemViewModel> alunosDaTurma = ObterAlunosDaTurma(prova);

        // 3. Monta a ViewModel
        CadastrarCorrecaoViewModel viewModel = new(
            prova.Id,
            prova.Nome,
            prova.QuantidadeQuestoes,
            null,
            null,
            alunosDaTurma
        );

        return View("/Modulos/Correcoes/Apresentacao/Views/Cadastrar.cshtml", viewModel);
    }

    [HttpPost]
    public ActionResult Cadastrar(CadastrarCorrecaoViewModel viewModel)
    {
        Prova? provaSelecionada =
            repositorioProva.SelecionarPorId(viewModel.ProvaId);

        Aluno? alunoSelecionado =
            viewModel.AlunoId.HasValue
                ? repositorioAluno.SelecionarPorId(viewModel.AlunoId.Value)
                : null;

        if (provaSelecionada == null || alunoSelecionado == null)
            return NotFound();


        // ============================================================
        // VALIDAÇÃO 1
        // Impede duas correções para o mesmo aluno na mesma prova
        // ============================================================

        if (AlunoJaCorrigido(provaSelecionada.Id, alunoSelecionado.Id))
        {
            ModelState.AddModelError(
                nameof(viewModel.AlunoId),
                "Este aluno já possui uma correção registrada para esta prova."
            );
        }


        // ============================================================
        // VALIDAÇÕES 2 e 3
        // Quantidade de respostas e marcações ambíguas do OMR
        // ============================================================

        if (!TentarValidarGabarito(
                provaSelecionada,
                viewModel.GabaritoAluno,
                out _,
                out string? erroGabarito))
        {
            ModelState.AddModelError(
                nameof(viewModel.GabaritoAluno),
                erroGabarito!
            );
        }


        // ============================================================
        // SE HOUVER ERRO
        // ============================================================

        if (!ModelState.IsValid)
        {
            viewModel = viewModel with
            {
                AlunosDisponiveis = ObterAlunosDaTurma(provaSelecionada)
            };

            // IMPORTANTE:
            // retorna o ViewModel completo.
            // NÃO use "new { provaId = ... }".

            return View(
                "/Modulos/Correcoes/Apresentacao/Views/Cadastrar.cshtml",
                viewModel
            );
        }


        // ============================================================
        // SALVAR
        // ============================================================

        Correcao novaCorrecao =
            new Correcao(
                provaSelecionada,
                alunoSelecionado,
                viewModel.GabaritoAluno!
            );

        repositorioCorrecao.Cadastrar(novaCorrecao);


        // ============================================================
        // REDIRECIONAR PARA A LISTAGEM DA PROVA
        // ============================================================

        return RedirectToAction(
            nameof(Listar),
            new
            {
                provaId = provaSelecionada.Id
            }
        );
    }

    [HttpGet]
    public ActionResult Excluir(Guid id)
    {
        Correcao? correcaoSelecionada = repositorioCorrecao.SelecionarPorId(id);

        if (correcaoSelecionada == null)
            return NotFound();

        ExcluirAlunoViewModel viewModel = new(
            correcaoSelecionada.Id,
            correcaoSelecionada.Aluno.Nome
        );

        return View(viewModel);
    }

    [HttpPost]
    public ActionResult Excluir(ExcluirCorrecaoViewModel viewModel)
    {
        bool conseguiuExcluir = repositorioCorrecao.Excluir(viewModel.Id);

        if (!conseguiuExcluir)
            return NotFound();

        return RedirectToAction(nameof(Listar));
    }

    [HttpGet]
    public ActionResult SelecionarProva()
    {
        // 1. Busca todas as provas do arquivo JSON
        var provasCadastradas = repositorioProva.SelecionarTodos();

        // 2. Cria a lista de ViewModels apenas com os dados necessários para a tela (Id e Nome)
        List<SelecionarItemViewModel> provasDisponiveis = new List<SelecionarItemViewModel>();

        foreach (var p in provasCadastradas)
        {
            provasDisponiveis.Add(new SelecionarItemViewModel(p.Id, p.Nome));
        }

        // 3. Envia a lista para a View através da ViewBag
        ViewBag.Provas = provasDisponiveis;

        // Retorna o arquivo SelecionarProva.cshtml
        return View("/Modulos/Correcoes/Apresentacao/Views/SelecionarProva.cshtml");
    }

    [HttpGet]
    public ActionResult DetalharCorrecao(Guid id)
    {
        // 1. Busca a correção no banco/arquivo
        Correcao? correcao = repositorioCorrecao.SelecionarPorId(id);

        if (correcao == null)
            return NotFound();

        // 2. Removemos os espaços em branco para garantir que as posições batam perfeitamente
        string gabaritoAluno = correcao.GabaritoAluno.Replace(" ", "").ToUpper();
        string gabaritoProva = correcao.Prova.GabaritoCorreto.Replace(" ", "").ToUpper();

        List<DetalheQuestaoViewModel> questoes = new List<DetalheQuestaoViewModel>();

        // 3. Montamos a lista comparando questão por questão
        for (int i = 0; i < correcao.Prova.QuantidadeQuestoes; i++)
        {
            char respostaAluno = gabaritoAluno[i];
            char respostaCorreta = gabaritoProva[i];
            bool acertou = respostaAluno == respostaCorreta;

            questoes.Add(new DetalheQuestaoViewModel(
                NumeroQuestao: i + 1,
                RespostaAluno: respostaAluno,
                RespostaCorreta: respostaCorreta,
                Acertou: acertou
            ));
        }

        // 4. Construímos a ViewModel principal
        DetalhesCorrecaoViewModel viewModel = new DetalhesCorrecaoViewModel(
            correcao.Id,
            correcao.Prova.Nome,
            correcao.Aluno.Nome,
            correcao.NumeroAcertos,
            correcao.Prova.QuantidadeQuestoes,
            questoes
        );

        return View("/Modulos/Correcoes/Apresentacao/Views/DetalharCorrecao.cshtml", viewModel);
    }

    [HttpPost]
    public async Task<ActionResult> ProcessarGabaritoOmr(Guid provaId, IFormFile imagemGabarito,
        [FromServices] ILeitorDeGabarito leitorOmr)
    {
        // 1. Busca a prova para não quebrar a View (NomeProva e QuantidadeQuestoes)
        Prova? provaSelecionada = repositorioProva.SelecionarPorId(provaId);
        if (provaSelecionada == null)
            return NotFound();

        if (imagemGabarito == null || imagemGabarito.Length == 0)
        {
            TempData["Erro"] = "Por favor, envie a foto do gabarito.";
            return RedirectToAction("Cadastrar", new { provaId = provaId });
        }

        // 2. Manda a imagem para a implementação OMR ler as bolinhas
        using var stream = imagemGabarito.OpenReadStream();
        ResultadoLeituraGabarito resultado = await leitorOmr.LerImagemAsync(stream);

        if (!resultado.Sucesso)
        {
            TempData["Erro"] = $"Falha ao ler o gabarito: {resultado.MensagemErro}";
            return RedirectToAction("Cadastrar", new { provaId = provaId });
        }

        // 3. Busca o Aluno pela matrícula que o OMR leu (somente na turma da prova)
        Aluno? alunoEncontrado = null;

        // Tenta converter a string (ex: "1234567") para int de forma segura
        if (int.TryParse(resultado.NumeroMatricula, out int matriculaLida))
        {
            // Agora compara int com int, restringindo à turma da prova
            alunoEncontrado = repositorioAluno.SelecionarTodos()
                .FirstOrDefault(a =>
                    a.NumeroDeMatricula == matriculaLida &&
                    a.Turma.Id == provaSelecionada.Turma.Id);
        }

        // 4. Recarrega os alunos da turma para preencher o <select>
        List<SelecionarItemViewModel> alunosDaTurma = ObterAlunosDaTurma(provaSelecionada);

        // 5. Monta a ViewModel com os dados REAIS lidos do gabarito
        var viewModel = new CadastrarCorrecaoViewModel(
            provaSelecionada.Id,
            provaSelecionada.Nome,
            provaSelecionada.QuantidadeQuestoes,
            alunoEncontrado?.Id, // ID do aluno encontrado preencherá o <select> automaticamente!
            resultado.LetrasGabarito, // As letras lidas preencherão o <input> automaticamente!
            alunosDaTurma
        );

        // Devolve a mesma View de cadastro, mas agora com os campos preenchidos
        return View("/Modulos/Correcoes/Apresentacao/Views/Cadastrar.cshtml", viewModel);
    }

    // ============================================================
    // ENVIO EM LOTE
    // ============================================================

    [HttpGet]
    public ActionResult LancarEmLote(Guid provaId)
    {
        Prova? prova = repositorioProva.SelecionarPorId(provaId);

        if (prova == null)
            return RedirectToAction(nameof(SelecionarProva));

        LancarLoteCorrecaoViewModel viewModel = new()
        {
            ProvaId = prova.Id,
            NomeProva = prova.Nome,
            QuantidadeQuestoes = prova.QuantidadeQuestoes,
            LimiteArquivos = LimitesCorrecao.MaximoGabaritosPorLote
        };

        return View("/Modulos/Correcoes/Apresentacao/Views/LancarEmLote.cshtml", viewModel);
    }

    [HttpPost]
    [RequestSizeLimit(LimitesCorrecao.TamanhoMaximoLoteBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = LimitesCorrecao.TamanhoMaximoLoteBytes)]
    public async Task<ActionResult> ProcessarLoteOmr(
        Guid provaId,
        List<IFormFile>? imagens,
        [FromServices] ILeitorDeGabarito leitorOmr)
    {
        Prova? prova = repositorioProva.SelecionarPorId(provaId);

        if (prova == null)
            return NotFound();

        if (imagens == null || imagens.Count == 0)
        {
            TempData["Erro"] = "Selecione ao menos uma imagem de gabarito.";
            return RedirectToAction(nameof(LancarEmLote), new { provaId = prova.Id });
        }

        if (imagens.Count > LimitesCorrecao.MaximoGabaritosPorLote)
        {
            TempData["Erro"] =
                $"Envie no máximo {LimitesCorrecao.MaximoGabaritosPorLote} imagens por vez. " +
                $"Você selecionou {imagens.Count}.";

            return RedirectToAction(nameof(LancarEmLote), new { provaId = prova.Id });
        }

        List<SelecionarItemViewModel> alunosDaTurma = ObterAlunosDaTurma(prova);

        // A leitura dos IFormFile é serializada (eles compartilham o mesmo
        // buffer da requisição), mas o processamento OMR roda em paralelo.
        object travaLeitura = new();
        LinhaLoteCorrecaoViewModel[] linhas = new LinhaLoteCorrecaoViewModel[imagens.Count];

        await Parallel.ForEachAsync(
            Enumerable.Range(0, imagens.Count),
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4)
            },
            async (indice, _) =>
            {
                linhas[indice] = await ProcessarImagemDoLoteAsync(
                    imagens[indice],
                    prova,
                    leitorOmr,
                    travaLeitura);
            });

        // Duplicidades dentro do próprio lote e correções já existentes.
        HashSet<Guid> alunosVistos = new();

        foreach (LinhaLoteCorrecaoViewModel linha in linhas)
        {
            if (linha.AlunoId is not Guid alunoId)
                continue;

            if (!alunosVistos.Add(alunoId))
            {
                AdicionarErro(linha, "Este aluno aparece mais de uma vez no lote.");
                continue;
            }

            if (AlunoJaCorrigido(prova.Id, alunoId))
            {
                AdicionarErro(linha, "Este aluno já possui uma correção registrada para esta prova.");
            }
        }

        RevisarLoteCorrecaoViewModel viewModel = new()
        {
            ProvaId = prova.Id,
            NomeProva = prova.Nome,
            QuantidadeQuestoes = prova.QuantidadeQuestoes,
            TotalEnviado = linhas.Length,
            AlunosDisponiveis = alunosDaTurma,
            Linhas = linhas.ToList()
        };

        return View("/Modulos/Correcoes/Apresentacao/Views/RevisarLote.cshtml", viewModel);
    }

    [HttpPost]
    public ActionResult SalvarLote(RevisarLoteCorrecaoViewModel viewModel)
    {
        Prova? prova = repositorioProva.SelecionarPorId(viewModel.ProvaId);

        if (prova == null)
            return NotFound();

        List<LinhaLoteCorrecaoViewModel> linhas = viewModel.Linhas ?? new();

        if (linhas.Count == 0)
        {
            TempData["Erro"] = "Nenhuma linha foi enviada para salvamento.";
            return RedirectToAction(nameof(LancarEmLote), new { provaId = prova.Id });
        }

        ResultadoLoteCorrecaoViewModel resultado = new()
        {
            ProvaId = prova.Id,
            NomeProva = prova.Nome,
            TotalEnviado = linhas.Count
        };

        HashSet<Guid> alunosVistos = new();
        List<Correcao> correcoes = new();

        foreach (LinhaLoteCorrecaoViewModel linha in linhas)
        {
            if (linha.Ignorar)
                continue;

            // Revalida tudo no servidor: a tela de revisão pode ter sido alterada.
            linha.MensagemErro = null;
            linha.Salva = false;

            Aluno? aluno = linha.AlunoId.HasValue
                ? repositorioAluno.SelecionarPorId(linha.AlunoId.Value)
                : null;

            if (aluno == null)
            {
                Rejeitar(linha, "Selecione o aluno.");
                continue;
            }

            linha.NomeAluno = aluno.Nome;

            if (aluno.Turma.Id != prova.Turma.Id)
            {
                Rejeitar(linha, "O aluno não pertence à turma desta prova.");
                continue;
            }

            if (!alunosVistos.Add(aluno.Id))
            {
                Rejeitar(linha, "Este aluno aparece mais de uma vez no lote.");
                continue;
            }

            if (AlunoJaCorrigido(prova.Id, aluno.Id))
            {
                Rejeitar(linha, "Este aluno já possui uma correção registrada para esta prova.");
                continue;
            }

            if (!TentarValidarGabarito(prova, linha.GabaritoAluno, out string gabarito, out string? erro))
            {
                Rejeitar(linha, erro!);
                continue;
            }

            linha.GabaritoAluno = gabarito;
            linha.Salva = true;

            correcoes.Add(new Correcao(prova, aluno, gabarito));
        }

        repositorioCorrecao.CadastrarVarios(correcoes);

        resultado.TotalSalvo = correcoes.Count;
        resultado.TotalIgnorado = linhas.Count(l => l.Ignorar);
        resultado.Rejeitadas = linhas
            .Where(l => !l.Salva && !l.Ignorar)
            .ToList();

        // Sem redirect: o relatório por linha só existe nesta resposta.
        // Um reenvio acidental é bloqueado pela regra "aluno já corrigido".
        return View("/Modulos/Correcoes/Apresentacao/Views/ResultadoLote.cshtml", resultado);
    }

    private async Task<LinhaLoteCorrecaoViewModel> ProcessarImagemDoLoteAsync(
        IFormFile arquivo,
        Prova prova,
        ILeitorDeGabarito leitorOmr,
        object travaLeitura)
    {
        LinhaLoteCorrecaoViewModel linha = new()
        {
            NomeArquivo = string.IsNullOrWhiteSpace(arquivo.FileName)
                ? "imagem"
                : arquivo.FileName
        };

        if (arquivo.Length <= 0)
        {
            linha.MensagemErro = "O arquivo está vazio.";
            return linha;
        }

        if (arquivo.Length > LimitesCorrecao.TamanhoMaximoPorImagemBytes)
        {
            linha.MensagemErro =
                "A imagem ultrapassa o limite de " +
                $"{LimitesCorrecao.TamanhoMaximoPorImagemBytes / (1024 * 1024)} MB.";

            return linha;
        }

        byte[] conteudo;

        lock (travaLeitura)
        {
            using Stream origem = arquivo.OpenReadStream();
            using MemoryStream memoria = new();
            origem.CopyTo(memoria);
            conteudo = memoria.ToArray();
        }

        if (!PareceImagem(conteudo))
        {
            linha.MensagemErro =
                "O arquivo enviado não parece ser uma imagem (use JPG, PNG, BMP ou WEBP).";

            return linha;
        }

        ResultadoLeituraGabarito resultado;

        using (MemoryStream stream = new(conteudo))
        {
            resultado = await leitorOmr.LerImagemAsync(stream);
        }

        if (!resultado.Sucesso)
        {
            linha.MensagemErro = resultado.MensagemErro;
            return linha;
        }

        linha.GabaritoAluno = resultado.LetrasGabarito;

        if (!int.TryParse(resultado.NumeroMatricula, out int numeroMatricula))
        {
            AdicionarErro(
                linha,
                $"Não foi possível ler a matrícula ({resultado.NumeroMatricula}). " +
                "Selecione o aluno manualmente.");

            return linha;
        }

        Aluno? aluno = repositorioAluno
            .SelecionarTodos()
            .FirstOrDefault(a =>
                a.NumeroDeMatricula == numeroMatricula &&
                a.Turma.Id == prova.Turma.Id);

        if (aluno == null)
        {
            bool existeEmOutraTurma = repositorioAluno
                .SelecionarTodos()
                .Any(a => a.NumeroDeMatricula == numeroMatricula);

            AdicionarErro(
                linha,
                existeEmOutraTurma
                    ? $"A matrícula {numeroMatricula} pertence a um aluno de outra turma."
                    : $"Matrícula {numeroMatricula} não encontrada na turma desta prova.");

            return linha;
        }

        linha.AlunoId = aluno.Id;
        linha.NomeAluno = aluno.Nome;

        if (!TentarValidarGabarito(prova, linha.GabaritoAluno, out _, out string? erroGabarito))
        {
            AdicionarErro(linha, erroGabarito!);
        }

        return linha;
    }

    private static void AdicionarErro(LinhaLoteCorrecaoViewModel linha, string mensagem)
    {
        if (string.IsNullOrWhiteSpace(mensagem))
            return;

        linha.MensagemErro = string.IsNullOrWhiteSpace(linha.MensagemErro)
            ? mensagem
            : $"{linha.MensagemErro} {mensagem}";
    }

    private static void Rejeitar(LinhaLoteCorrecaoViewModel linha, string mensagem)
    {
        linha.MensagemErro = mensagem;
        linha.Salva = false;
    }

    private static bool PareceImagem(byte[] conteudo)
    {
        if (conteudo.Length < 4)
            return false;

        // JPEG
        if (conteudo[0] == 0xFF && conteudo[1] == 0xD8 && conteudo[2] == 0xFF)
            return true;

        // PNG
        if (conteudo[0] == 0x89 && conteudo[1] == 0x50 &&
            conteudo[2] == 0x4E && conteudo[3] == 0x47)
        {
            return true;
        }

        // BMP
        if (conteudo[0] == 0x42 && conteudo[1] == 0x4D)
            return true;

        // WEBP (RIFF....WEBP)
        if (conteudo[0] == 0x52 && conteudo[1] == 0x49 &&
            conteudo[2] == 0x46 && conteudo[3] == 0x46)
        {
            return true;
        }

        // TIFF
        bool tiffLittleEndian = conteudo[0] == 0x49 && conteudo[1] == 0x49;
        bool tiffBigEndian = conteudo[0] == 0x4D && conteudo[1] == 0x4D;

        return tiffLittleEndian || tiffBigEndian;
    }

    // ============================================================
    // HELPERS DE VALIDAÇÃO / CONSULTA
    // ============================================================

    private List<SelecionarItemViewModel> ObterAlunosDaTurma(Prova prova)
    {
        return repositorioAluno
            .SelecionarTodos()
            .Where(a => a.Turma.Id == prova.Turma.Id)
            .Select(a => new SelecionarItemViewModel(a.Id, a.Nome))
            .ToList();
    }

    private bool AlunoJaCorrigido(Guid provaId, Guid alunoId)
    {
        return repositorioCorrecao
            .SelecionarTodos()
            .Any(c => c.Prova.Id == provaId && c.Aluno.Id == alunoId);
    }

    private static bool TentarValidarGabarito(
        Prova prova,
        string? gabarito,
        out string gabaritoLimpo,
        out string? mensagemErro)
    {
        gabaritoLimpo = (gabarito ?? string.Empty)
            .Replace(" ", string.Empty)
            .Trim()
            .ToUpperInvariant();

        if (string.IsNullOrWhiteSpace(gabaritoLimpo))
        {
            mensagemErro = "O gabarito do aluno não foi informado.";
            return false;
        }

        if (gabaritoLimpo.Length != prova.QuantidadeQuestoes)
        {
            mensagemErro =
                $"O gabarito deve conter exatamente " +
                $"{prova.QuantidadeQuestoes} letras. " +
                $"Você digitou {gabaritoLimpo.Length}.";

            return false;
        }

        if (gabaritoLimpo.Contains('?'))
        {
            mensagemErro =
                "O leitor não conseguiu identificar com segurança " +
                "uma ou mais respostas. Revise as questões marcadas com '?'.";

            return false;
        }

        if (gabaritoLimpo.Any(c => c < 'A' || c > 'E'))
        {
            mensagemErro = "O gabarito deve conter apenas as letras A, B, C, D ou E.";
            return false;
        }

        mensagemErro = null;
        return true;
    }

    [HttpGet]
    public ActionResult ExportarGeralCsv(Guid provaId)
    {
        // 1. Busca todas as correções cadastradas para esta prova específica
        var correcoes = repositorioCorrecao.SelecionarTodos()
            .Where(c => c.Prova.Id == provaId)
            .ToList();

        if (!correcoes.Any())
            return RedirectToAction(nameof(Listar));

        var prova = correcoes.First().Prova;
        int totalQuestoes = prova.QuantidadeQuestoes;
        string gabaritoProva = prova.GabaritoCorreto.Replace(" ", "").ToUpper();

        var relatorio = new System.Text.StringBuilder();

        // 2. Monta a linha de cabeçalho dinamicamente
        var cabecalho = new System.Text.StringBuilder();
        cabecalho.Append("Nome do Aluno;Total de Acertos");
        for (int i = 1; i <= totalQuestoes; i++)
        {
            cabecalho.Append($";Q{i}");
        }
        relatorio.AppendLine(cabecalho.ToString());

        // 3. Preenche uma linha para cada aluno
        foreach (var correcao in correcoes)
        {
            string nomeAluno = correcao.Aluno.Nome.Replace(";", " "); // Evita quebra de sintaxe no CSV
            string gabaritoAluno = correcao.GabaritoAluno.Replace(" ", "").ToUpper();

            var linhaAluno = new System.Text.StringBuilder();
            linhaAluno.Append($"{nomeAluno};{correcao.NumeroAcertos}");

            for (int i = 0; i < totalQuestoes; i++)
            {
                char respAluno = i < gabaritoAluno.Length ? gabaritoAluno[i] : ' ';
                char respProva = i < gabaritoProva.Length ? gabaritoProva[i] : ' ';

                // 1 se acertou, 0 se errou ou em branco
                int pontuacao = (respAluno != ' ' && respAluno == respProva) ? 1 : 0;
                linhaAluno.Append($";{pontuacao}");
            }

            relatorio.AppendLine(linhaAluno.ToString());
        }

        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(relatorio.ToString());
        string nomeArquivo = $"Resultado_Turma_{prova.Nome.Replace(" ", "_")}.csv";

        // Retorna o arquivo formatado para download direto no Excel
        return File(bytes, "text/csv", nomeArquivo);
    }

    [HttpGet]
    public ActionResult ExportarExcel(Guid id)
    {
        Correcao? correcao = repositorioCorrecao.SelecionarPorId(id);
        if (correcao == null)
            return NotFound();

        // Cria o conteúdo estruturado em formato CSV/Tabular compatível com Excel (.csv abre direto no Excel)
        var relatorio = new System.Text.StringBuilder();
        relatorio.AppendLine($"Aluno:;{correcao.Aluno.Nome}");
        relatorio.AppendLine($"Prova:;{correcao.Prova.Nome}");
        relatorio.AppendLine($"Acertos:;{correcao.NumeroAcertos} de {correcao.Prova.QuantidadeQuestoes}");
        relatorio.AppendLine();
        relatorio.AppendLine("Questão;Gabarito Prova;Resposta Aluno;Situação");
        relatorio.AppendLine("Questão;Gabarito Correto;Resposta Aluno;Situação;Pontuação");

        string gabaritoAluno = correcao.GabaritoAluno.Replace(" ", "").ToUpper();
        string gabaritoProva = correcao.Prova.GabaritoCorreto.Replace(" ", "").ToUpper();

        for (int i = 0; i < correcao.Prova.QuantidadeQuestoes; i++)
        {
            char respAluno = gabaritoAluno[i];
            char respProva = gabaritoProva[i];
            string status = respAluno == respProva ? "Correta" : "Incorreta";

            int pontuacao = respAluno == respProva ? 1 : 0;

            relatorio.AppendLine($"Questão {i + 1};{respProva};{respAluno};{status};{pontuacao}");
        }

        byte[] bytes = System.Text.Encoding.UTF8.GetBytes(relatorio.ToString());
        string nomeArquivo = $"Resultado_{correcao.Aluno.Nome.Replace(" ", "_")}.csv";

        // Retorna o arquivo para download como planilha
        return File(bytes, "text/csv", nomeArquivo);
    }

    private List<SelecionarItemViewModel>? ObterAlunosDisponiveis()
    {
        List<SelecionarItemViewModel> viewModels = new();

        foreach (Aluno a in repositorioAluno.SelecionarTodos())
        {
            SelecionarItemViewModel viewModel = new(a.Id, a.Nome);

            viewModels.Add(viewModel);
        }

        return viewModels;
    }
}
