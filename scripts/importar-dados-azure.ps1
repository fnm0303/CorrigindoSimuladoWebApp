<#
.SYNOPSIS
    Importa o dados.json do aplicativo antigo para o banco configurado
    em ConnectionStrings:DefaultConnection (por exemplo, Azure SQL).

.DESCRIPTION
    Executa o modo CLI do próprio aplicativo (--importar-json), que:
      - aplica as migrations pendentes;
      - importa turmas, alunos, provas e correções;
      - é idempotente (rodar de novo não duplica nada).

    A connection string NÃO fica salva em arquivo: passe por parâmetro ou use
    a variável de ambiente ConnectionStrings__DefaultConnection.

.EXAMPLE
    .\scripts\importar-dados-azure.ps1 -ConnectionString "Server=tcp:...;Database=...;User ID=...;Password=...;Encrypt=True;"

.EXAMPLE
    $env:ConnectionStrings__DefaultConnection = "Server=tcp:...;..."
    .\scripts\importar-dados-azure.ps1
#>
[CmdletBinding()]
param(
    [string] $ConnectionString = $env:ConnectionStrings__DefaultConnection,

    [string] $Arquivo = (Join-Path $env:LOCALAPPDATA 'CorrigindoSimulado-WebApp\dados.json')
)

$ErrorActionPreference = 'Stop'

if ([string]::IsNullOrWhiteSpace($ConnectionString)) {
    throw 'Informe -ConnectionString ou defina a variável de ambiente ConnectionStrings__DefaultConnection.'
}

if (-not (Test-Path -LiteralPath $Arquivo)) {
    throw "Arquivo não encontrado: $Arquivo"
}

$raizRepositorio = Split-Path -Parent $PSScriptRoot
$projeto = Join-Path $raizRepositorio 'CorrigindoSimuladoWebApp'

if (-not (Test-Path -LiteralPath (Join-Path $projeto 'CorrigindoSimuladoWebApp.csproj'))) {
    throw "Projeto não encontrado em: $projeto"
}

$env:ConnectionStrings__DefaultConnection = $ConnectionString
$env:ASPNETCORE_ENVIRONMENT = 'Production'

# Reduz o ruído do log do EF durante a importação.
# (O nome da categoria usa pontos; por isso é definido via API do .NET.)
[Environment]::SetEnvironmentVariable(
    'Logging__LogLevel__Microsoft.EntityFrameworkCore',
    'Warning',
    'Process')

Write-Host "Importando '$Arquivo'..." -ForegroundColor Cyan
Write-Host ''

dotnet run --project $projeto --no-launch-profile -- --importar-json $Arquivo

$codigoSaida = $LASTEXITCODE

Write-Host ''
if ($codigoSaida -eq 0) {
    Write-Host 'Importação concluída com sucesso.' -ForegroundColor Green
}
else {
    Write-Host "A importação terminou com código $codigoSaida." -ForegroundColor Red
}

exit $codigoSaida
