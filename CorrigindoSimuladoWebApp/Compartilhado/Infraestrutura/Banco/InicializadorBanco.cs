using Microsoft.EntityFrameworkCore;

namespace CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura.Banco;

public static class InicializadorBanco
{
    /// <summary>
    /// Aplica as migrations pendentes no boot da aplicação, com algumas tentativas
    /// para tolerar o cold start do Azure SQL serverless.
    /// </summary>
    public static void AplicarMigrations(IServiceProvider services)
    {
        const int totalTentativas = 5;

        using IServiceScope escopo = services.CreateScope();

        ContextoBanco contexto = escopo.ServiceProvider.GetRequiredService<ContextoBanco>();
        ILogger logger = escopo.ServiceProvider
            .GetRequiredService<ILoggerFactory>()
            .CreateLogger("BancoDeDados");

        for (int tentativa = 1; ; tentativa++)
        {
            try
            {
                contexto.Database.Migrate();

                logger.LogInformation("Banco de dados atualizado com sucesso (migrations aplicadas).");
                return;
            }
            catch (Exception ex) when (tentativa < totalTentativas)
            {
                logger.LogWarning(
                    ex,
                    "Falha ao aplicar as migrations (tentativa {Tentativa}/{Total}). Tentando novamente...",
                    tentativa,
                    totalTentativas);

                Thread.Sleep(TimeSpan.FromSeconds(5 * tentativa));
            }
        }
    }
}
