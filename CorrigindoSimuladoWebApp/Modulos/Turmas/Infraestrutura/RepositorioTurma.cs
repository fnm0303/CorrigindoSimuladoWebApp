using CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;
using CorrigindoSimuladoWebApp.Modulos.Alunos.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Provas.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Turmas.Dominio;

namespace CorrigindoSimuladoWebApp.Modulos.Turmas.Infraestrutura;

public sealed class RepositorioTurma : RepositorioBaseEmBanco<Turma>
{
    public RepositorioTurma(ContextoBanco contexto) : base(contexto)
    {
    }

    protected override IQueryable<Turma> Consulta()
    {
        return registros;
    }

    protected override bool PossuiVinculos(Guid idSelecionado)
    {
        return contexto.Alunos.Any(aluno => aluno.Turma.Id == idSelecionado)
            || contexto.Provas.Any(prova => prova.Turma.Id == idSelecionado);
    }
}
