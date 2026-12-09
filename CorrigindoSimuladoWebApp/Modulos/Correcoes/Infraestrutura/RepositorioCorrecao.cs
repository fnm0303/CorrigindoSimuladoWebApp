using CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;
using CorrigindoSimuladoWebApp.Modulos.Correcoes.Dominio;
using Microsoft.EntityFrameworkCore;

namespace CorrigindoSimuladoWebApp.Modulos.Correcoes.Infraestrutura;

public sealed class RepositorioCorrecao : RepositorioBaseEmBanco<Correcao>
{
    public RepositorioCorrecao(ContextoBanco contexto) : base(contexto)
    {
    }

    protected override IQueryable<Correcao> Consulta()
    {
        // As telas de correção usam tanto os dados da prova quanto os do aluno.
        return registros
            .Include(correcao => correcao.Prova)
            .Include(correcao => correcao.Aluno);
    }
}
