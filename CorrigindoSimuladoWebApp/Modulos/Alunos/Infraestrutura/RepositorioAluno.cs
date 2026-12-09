using CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;
using CorrigindoSimuladoWebApp.Modulos.Alunos.Dominio;
using Microsoft.EntityFrameworkCore;

namespace CorrigindoSimuladoWebApp.Modulos.Alunos.Infraestrutura;

public sealed class RepositorioAluno : RepositorioBaseEmBanco<Aluno>
{
    public RepositorioAluno(ContextoBanco contexto) : base(contexto)
    {
    }

    protected override IQueryable<Aluno> Consulta()
    {
        return registros.Include(aluno => aluno.Turma);
    }

    protected override bool PossuiVinculos(Guid idSelecionado)
    {
        return contexto.Correcoes.Any(correcao => correcao.Aluno.Id == idSelecionado);
    }
}
