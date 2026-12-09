using CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;
using CorrigindoSimuladoWebApp.Modulos.Alunos.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Alunos.Infraestrutura;
using CorrigindoSimuladoWebApp.Modulos.Turmas.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Turmas.Infraestrutura;
using Microsoft.AspNetCore.Mvc;

namespace CorrigindoSimuladoWebApp.Modulos.Alunos.Apresentacao;

public sealed class AlunoController : Controller
{
    private readonly RepositorioAluno repositorioAluno;
    private readonly RepositorioTurma repositorioTurma;

    public AlunoController(RepositorioAluno repositorioAluno, RepositorioTurma repositorioTurma)
    {
        this.repositorioAluno = repositorioAluno;
        this.repositorioTurma = repositorioTurma;
    }

    [HttpGet]
    public ActionResult IndexAlunos()
    {
        return View();
    }

    [HttpGet]
    public ActionResult Listar()
    {
        var viewModels = repositorioAluno.SelecionarTodos()
        .OrderBy(a => a.Nome) // <--- Ordena os alunos alfabeticamente pelo nome
        .Select(a => new ListarAlunoViewModel(
            a.Id,
            a.NumeroDeMatricula,
            a.Nome,
            a.Turma.Nome
        ))
        .ToList();
        return View(viewModels);
    }

    [HttpGet]
    public ActionResult Cadastrar()
    {
        CadastrarAlunoViewModel viewModel = new(
            null,
            null,
            Guid.Empty,
            ObterTurmasDisponiveis()
        );

        return View(viewModel);
    }

    [HttpPost]
    public ActionResult Cadastrar(CadastrarAlunoViewModel viewModel)
    {
        if (viewModel.NumeroDeMatricula.HasValue)
        {
            bool matriculaExiste = repositorioAluno.SelecionarTodos()
            .Any(a => a.NumeroDeMatricula == viewModel.NumeroDeMatricula.Value);

            if (matriculaExiste)
                ModelState.AddModelError(nameof(viewModel.NumeroDeMatricula), "Esta matrícula já está cadastrada no sistema.");
        }

        Turma? turmaSelecionada = repositorioTurma.SelecionarPorId(viewModel.TurmaId);

        if (turmaSelecionada == null)
            ModelState.AddModelError(nameof(viewModel.TurmaId), "Selecione uma turma válida");

        if (!ModelState.IsValid)
        {
            viewModel = viewModel with
            {
                TurmasDisponiveis = ObterTurmasDisponiveis()
            };
            return View(viewModel);
        }

        Aluno aluno = new(
            viewModel.NumeroDeMatricula!.Value,
            viewModel.Nome ?? string.Empty,
            turmaSelecionada!
        );

        repositorioAluno.Cadastrar(aluno);
        return RedirectToAction(nameof(Listar));
    }

    [HttpGet]
    public ActionResult Editar(Guid id)
    {
        Aluno? alunoSelecionado = repositorioAluno.SelecionarPorId(id);

        if (alunoSelecionado == null)
            return NotFound();

        EditarAlunoViewModel viewModel = new(
            alunoSelecionado.Id,
            alunoSelecionado.NumeroDeMatricula,
            alunoSelecionado.Nome,
            alunoSelecionado.Turma.Id,
            ObterTurmasDisponiveis()
        );

        return View(viewModel);
    }

    [HttpPost]
    public ActionResult Editar(Guid id, EditarAlunoViewModel viewModel)
    {
        if (viewModel.NumeroDeMatricula.HasValue)
        {
            bool matriculaEmUsoPorOutro = repositorioAluno.SelecionarTodos()
                .Any(a => a.NumeroDeMatricula == viewModel.NumeroDeMatricula.Value && a.Id != id);

            if (matriculaEmUsoPorOutro)
            {
                ModelState.AddModelError(
                    nameof(viewModel.NumeroDeMatricula),
                    "Esta matrícula já está cadastrada para outro aluno."
                );
            }
        }
        Turma? turmaSelecionada = repositorioTurma.SelecionarPorId(viewModel.TurmaId);

        if (turmaSelecionada == null)
            ModelState.AddModelError(nameof(viewModel.TurmaId), "Selecione uma turma válida.");

        if (!ModelState.IsValid)
        {
            viewModel = viewModel with
            {
                TurmasDisponiveis = ObterTurmasDisponiveis()
            };

            return View(viewModel);
        }
        Aluno alunoAtualizado = new(
            viewModel.NumeroDeMatricula!.Value,
            viewModel.Nome ?? string.Empty,
            turmaSelecionada!
        );

        bool conseguiuEditar = repositorioAluno.Editar(id, alunoAtualizado);

        if (!conseguiuEditar)
            return NotFound();

        return RedirectToAction(nameof(Listar));
    }

    [HttpGet]
    public ActionResult Excluir(Guid id)
    {
        Aluno? alunoSelecionado = repositorioAluno.SelecionarPorId(id);

        if (alunoSelecionado == null)
            return NotFound();

        ExcluirAlunoViewModel viewModel = new(
            alunoSelecionado.Id,
            alunoSelecionado.Nome
        );

        return View(viewModel);
    }

    [HttpPost]
    public ActionResult Excluir(ExcluirAlunoViewModel viewModel)
    {
        ResultadoExclusao resultado = repositorioAluno.ExcluirComResultado(viewModel.Id);

        if (resultado == ResultadoExclusao.NaoEncontrado)
            return NotFound();

        if (resultado == ResultadoExclusao.PossuiVinculos)
        {
            TempData["Erro"] = "Não é possível excluir este aluno porque existem correções vinculadas a ele.";
        }

        return RedirectToAction(nameof(Listar));
    }
    private List<SelecionarTurmaViewModel> ObterTurmasDisponiveis()
    {
        List<SelecionarTurmaViewModel> viewModels = new();

        foreach (Turma t in repositorioTurma.SelecionarTodos())
        {
            SelecionarTurmaViewModel viewModel = new(t.Id, t.Nome);

            viewModels.Add(viewModel);
        }

        return viewModels;
    }
}
