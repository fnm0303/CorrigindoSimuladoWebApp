using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;

/// <summary>
/// Usada somente pelas ferramentas do EF Core (dotnet ef), para criar as
/// migrations sem precisar subir a aplicação ou conectar a um banco real.
/// </summary>
public sealed class ContextoBancoFactory : IDesignTimeDbContextFactory<ContextoBanco>
{
    public ContextoBanco CreateDbContext(string[] args)
    {
        DbContextOptionsBuilder<ContextoBanco> optionsBuilder = new();

        optionsBuilder.UseSqlServer(
            "Server=(localdb)\\mssqllocaldb;Database=CorrigindoSimuladoDesignTime;Trusted_Connection=True;TrustServerCertificate=True");

        return new ContextoBanco(optionsBuilder.Options);
    }
}
