using CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;
using CorrigindoSimuladoWebApp.Modulos.Provas.Dominio;
using Microsoft.EntityFrameworkCore;

namespace CorrigindoSimuladoWebApp.Modulos.Provas.Infraestrutura;

public sealed class RepositorioProva : RepositorioBaseEmBanco<Prova>
{
    public RepositorioProva(ContextoBanco contexto) : base(contexto)
    {
    }

    protected override IQueryable<Prova> Consulta()
    {
        return registros.Include(prova => prova.Turma);
    }

    protected override bool PossuiVinculos(Guid idSelecionado)
    {
        return contexto.Correcoes.Any(correcao => correcao.Prova.Id == idSelecionado);
    }
}
