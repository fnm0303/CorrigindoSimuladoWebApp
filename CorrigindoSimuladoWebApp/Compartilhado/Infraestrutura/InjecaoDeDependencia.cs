using CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;
using CorrigindoSimuladoWebApp.Modulos.Alunos.Infraestrutura;
using CorrigindoSimuladoWebApp.Modulos.Correcoes.Infraestrutura;
using CorrigindoSimuladoWebApp.Modulos.Provas.Infraestrutura;
using CorrigindoSimuladoWebApp.Modulos.Turmas.Infraestrutura;
using Microsoft.EntityFrameworkCore;

namespace CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura;

public static class InjecaoDeDependencia
{
    public static void AdicionarCamadaInfraEstrutura(this IServiceCollection services, IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "A connection string 'ConnectionStrings:DefaultConnection' não foi configurada. " +
                "Defina-a em appsettings.Development.json (local) ou nas Connection strings do App Service (Azure).");
        }

        services.AddDbContext<ContextoBanco>(options =>
        {
            options.UseSqlServer(connectionString, sqlServer =>
            {
                // Reexecuta operações que falharem por indisponibilidade momentânea
                // do servidor (comum no cold start do Azure SQL serverless).
                sqlServer.EnableRetryOnFailure(
                    maxRetryCount: 5,
                    maxRetryDelay: TimeSpan.FromSeconds(10),
                    errorNumbersToAdd: null);
            });
        });

        services.AddScoped<RepositorioTurma>();
        services.AddScoped<RepositorioAluno>();
        services.AddScoped<RepositorioProva>();
        services.AddScoped<RepositorioCorrecao>();
    }
}
