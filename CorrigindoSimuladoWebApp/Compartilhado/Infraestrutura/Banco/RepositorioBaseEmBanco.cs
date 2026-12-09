using CorrigindoSimuladoWebApp.Compartilhado.Dominio;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;

public enum ResultadoExclusao
{
    Excluido,
    NaoEncontrado,
    PossuiVinculos
}

public abstract class RepositorioBaseEmBanco<TEntidade> where TEntidade : EntidadeBase
{
    protected readonly ContextoBanco contexto;
    protected readonly DbSet<TEntidade> registros;

    protected RepositorioBaseEmBanco(ContextoBanco contexto)
    {
        this.contexto = contexto;
        registros = contexto.Set<TEntidade>();
    }

    /// <summary>
    /// Consulta base do repositório, já com os Includes necessários para as telas.
    /// </summary>
    protected abstract IQueryable<TEntidade> Consulta();

    public void Cadastrar(TEntidade novoRegistro)
    {
        CadastrarVarios(new[] { novoRegistro });
    }

    public void CadastrarVarios(IEnumerable<TEntidade> novosRegistros)
    {
        List<TEntidade> lista = novosRegistros.ToList();

        if (lista.Count == 0)
            return;

        foreach (TEntidade novoRegistro in lista)
        {
            if (novoRegistro.Id == Guid.Empty)
            {
                novoRegistro.Id = Guid.CreateVersion7();
            }
        }

        registros.AddRange(lista);

        // Grava tudo em uma única transação, inclusive em lotes grandes.
        contexto.SaveChanges();
    }

    public bool Editar(Guid idSelecionado, TEntidade entidadeAtualizada)
    {
        TEntidade? entidadeSelecionada = SelecionarPorId(idSelecionado);

        if (entidadeSelecionada == null)
            return false;

        entidadeSelecionada.Atualizar(entidadeAtualizada);

        contexto.SaveChanges();

        return true;
    }

    public bool Excluir(Guid idSelecionado)
    {
        return ExcluirComResultado(idSelecionado) == ResultadoExclusao.Excluido;
    }

    public ResultadoExclusao ExcluirComResultado(Guid idSelecionado)
    {
        TEntidade? registro = SelecionarPorId(idSelecionado);

        if (registro == null)
            return ResultadoExclusao.NaoEncontrado;

        if (PossuiVinculos(idSelecionado))
            return ResultadoExclusao.PossuiVinculos;

        registros.Remove(registro);

        try
        {
            contexto.SaveChanges();
            return ResultadoExclusao.Excluido;
        }
        catch (DbUpdateException ex) when (EhViolacaoDeChaveEstrangeira(ex))
        {
            // Proteção extra para o caso de um vínculo ser criado entre a
            // verificação e a exclusão. Desfaz a exclusão para não deixar o
            // contexto em estado inconsistente.
            contexto.Entry(registro).State = EntityState.Unchanged;
            return ResultadoExclusao.PossuiVinculos;
        }
    }

    /// <summary>
    /// Indica se existem registros dependentes que impedem a exclusão.
    /// Sobrescreva nos repositórios que possuem entidades dependentes.
    /// </summary>
    protected virtual bool PossuiVinculos(Guid idSelecionado)
    {
        return false;
    }

    public TEntidade? SelecionarPorId(Guid idSelecionado)
    {
        return Consulta().FirstOrDefault(registro => registro.Id == idSelecionado);
    }

    public List<TEntidade> SelecionarTodos()
    {
        return Consulta().ToList();
    }

    private static bool EhViolacaoDeChaveEstrangeira(DbUpdateException ex)
    {
        return ex.InnerException is SqlException { Number: 547 };
    }
}
