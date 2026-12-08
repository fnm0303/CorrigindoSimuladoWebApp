using CorrigindoSimuladoWebApp.Compartilhado.Apresentacao;
using CorrigindoSimuladoWebApp.Compartilhado.Infraestrutura;
using CorrigindoSimuladoWebApp.Modulos.Correcoes.Dominio;
using CorrigindoSimuladoWebApp.Modulos.Correcoes.Infraestrutura;
using Microsoft.AspNetCore.Http.Features;

var builder = WebApplication.CreateBuilder(args);
//Configurar a INFRAESTRUTURA (arquivos, banco de dados, logs, cachês, etc..)
builder.Services.AdicionarCamadaInfraEstrutura();

//Configura MVC / APRESENTAÇÃO
builder.Services.AdicionarCamadaApresentacao();

builder.Services.AddScoped<ILeitorDeGabarito, LeitorDeGabaritoOmr>();

// Envio em lote de gabaritos: aceita até 50 imagens por requisição.
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = LimitesCorrecao.TamanhoMaximoLoteBytes;
});

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = LimitesCorrecao.TamanhoMaximoLoteBytes;
});

var app = builder.Build();

//Middleware
app.UseRouting();
app.MapDefaultControllerRoute();

app.UseStaticFiles();

app.Run();
