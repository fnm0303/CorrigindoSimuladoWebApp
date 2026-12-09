# Deploy no Azure — persistência com Azure SQL Database

Este roteiro coloca a aplicação para persistir os dados no Azure SQL Database.
A aplicação já está preparada: `DefaultConnection` é lida da configuração e a
migration é aplicada automaticamente no boot (`InicializadorBanco`).

> Nada de senha no repositório. A connection string fica somente no App Service
> (ou em variável de ambiente na sua máquina, para rodar a importação).

---

## Ambiente já provisionado

| Recurso | Nome |
|---|---|
| Resource group | `corrigindo-simulado-webapp` |
| App Service | `correcao-gabaritos-inteligente-web` (Canada East, plano **F1 Free**) |
| Servidor SQL | `corrigindo-simulado-sql.database.windows.net` (Central US) |
| Banco | `corrigindosimulado` (Basic, 2 GB) |
| Configuração | `ConnectionStrings__DefaultConnection` nas App settings |
| Deploy | GitHub Actions → `main` → App Service |

> **Plano F1 (Free)** só permite 1 instância, não tem *always on* e tem cota de
> CPU diária. Para produção, considere subir para **B1** (scale out, sem
> *cold start* por inatividade).

---

## 1. Criar o Azure SQL Database

### Pelo portal

1. Portal do Azure → **Criar recurso** → **SQL Database** → **Criar**.
2. **Assinatura** e **Resource group**: use o mesmo grupo do App Service.
3. **Nome do banco**: `corrigindosimulado`.
4. **Servidor** → *Criar novo*:
   - Nome único no mundo, ex.: `corrigindosimulado-sql`.
   - **Região**: a mesma do App Service (menor latência).
   - **Autenticação**: *Usar autenticação SQL*.
   - **Login do administrador**: `sqladmin` (ou outro).
   - **Senha**: forte, com maiúscula, minúscula, número e símbolo. Guarde-a.
5. **Computação + armazenamento**:
   - **Basic** (~US$ 5/mês) para uso pequeno; ou
   - **Serverless** (pausa automática, menor custo em uso esporádico — o
     primeiro acesso depois da pausa demora alguns segundos; a aplicação já
     tem retry).
6. **Backup**: redundância local (mais barata) é suficiente.
7. **Rede**:
   - Método de conectividade: **Endpoint público**.
   - **Permitir que serviços e recursos do Azure acessem este servidor**: Sim.
   - **Adicionar IP do cliente atual**: Sim (necessário para rodar a importação
     do seu computador).
8. **Revisar + criar**.

### Pela CLI do Azure (alternativa)

Requer `az` instalado e `az login` feito. Troque os valores.

```powershell
$rg       = "NOME-DO-RESOURCE-GROUP"
$location = "brazilsouth"
$server   = "corrigindosimulado-sql"
$db       = "corrigindosimulado"
$admin    = "sqladmin"
$senha    = Read-Host "Senha forte para o usuário $admin"

az sql server create `
  --resource-group $rg --name $server --location $location `
  --admin-user $admin --admin-password $senha

az sql db create `
  --resource-group $rg --server $server --name $db `
  --service-objective Basic

# Permite os serviços do Azure (equivale ao "Allow Azure services")
az sql server firewall-rule create `
  --resource-group $rg --server $server --name PermitirAzure `
  --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0

# Libera o IP da sua máquina (para a importação local)
$meuIp = (Invoke-RestMethod https://api.ipify.org)
az sql server firewall-rule create `
  --resource-group $rg --server $server --name MeuIp `
  --start-ip-address $meuIp --end-ip-address $meuIp
```

---

## 2. Configurar a connection string no App Service

1. App Service → **Configurações** → **Variáveis de ambiente** →
   aba **Cadeias de conexão** (Connection strings).
2. **Adicionar**:
   - **Nome**: `DefaultConnection`
   - **Valor**:
     ```
     Server=tcp:corrigindosimulado-sql.database.windows.net,1433;Database=corrigindosimulado;User ID=sqladmin;Password=SUA_SENHA;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;
     ```
   - **Tipo**: `SQLAzure` (ou `SQLServer`).
3. **Aplicar** / **Salvar** (o App Service reinicia).

> Alternativa equivalente em *Configurações do aplicativo*:
> nome `ConnectionStrings__DefaultConnection`, mesmo valor.
>
> Em ambas as formas a aplicação enxerga `ConnectionStrings:DefaultConnection`,
> que é exatamente o que `InjecaoDeDependencia` procura.

Se `Encrypt=True;TrustServerCertificate=False` reclamar de certificado no seu
ambiente de teste, use `TrustServerCertificate=True` apenas para diagnosticar —
em produção o correto é manter a validação do certificado.

---

## 3. Publicar a aplicação

Publique normalmente (Visual Studio → *Publish*, GitHub Actions ou zip deploy).

No primeiro boot:

- a migration `CriacaoInicial` é aplicada (cria as tabelas e índices);
- o log deve mostrar `Banco de dados atualizado com sucesso (migrations aplicadas)`.

O primeiro boot pode demorar mais por causa do cold start do SQL serverless; o
inicializador tenta novamente até 5 vezes.

Acompanhe em **App Service → Log stream**.

---

## 4. Importar os dados do `dados.json` (uma vez)

O importador é idempotente: pode rodar de novo sem duplicar nada.

1. Confirme que o firewall do SQL libera o IP da sua máquina.
2. No repositório, com o .NET 10 SDK instalado:

```powershell
.\scripts\importar-dados-azure.ps1 `
  -ConnectionString "Server=tcp:corrigindosimulado-sql.database.windows.net,1433;Database=corrigindosimulado;User ID=sqladmin;Password=SUA_SENHA;Encrypt=True;TrustServerCertificate=False;"
```

Ou manualmente:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=tcp:...;Database=...;User ID=...;Password=...;Encrypt=True;"

dotnet run --project CorrigindoSimuladoWebApp -- --importar-json "$env:LOCALAPPDATA\CorrigindoSimulado-WebApp\dados.json"
$LASTEXITCODE   # 0 = sucesso
```

Saída esperada (números variam conforme o arquivo):

```
Importação concluída:
  Turmas        2 importado(s),    0 ignorado(s)
  Alunos       42 importado(s),    0 ignorado(s)
  Provas        6 importado(s),    0 ignorado(s)
  Correções    59 importado(s),    0 ignorado(s)
```

Rode uma segunda vez para confirmar a idempotência: tudo deve aparecer como
`0 importado(s)` e `N ignorado(s)`.

> O importador apenas **lê** o `dados.json`, não altera nem apaga o arquivo.

---

## 5. Validar a persistência de verdade

Reiniciar o App Service **não** é a melhor prova: o disco local do App Service
continua existindo entre reinícios. O cenário que quebrava antes era
**escala horizontal / troca de instância / novo deploy**.

1. Cadastre uma turma, um aluno, uma prova e uma correção pelo site.
2. Faça **uma das opções**:
   - publique novamente (novo deploy); ou
   - escale para 2 instâncias e volte para 1; ou
   - faça um *swap* de slot (se usar deployment slots).
3. Confira que os dados continuam aparecendo em qualquer instância.

```powershell
$rg = "NOME-DO-RESOURCE-GROUP"

az webapp scale --resource-group $rg --name NOME_DO_APP_SERVICE --instance-count 2
az webapp scale --resource-group $rg --name NOME_DO_APP_SERVICE --instance-count 1
```

Com mais de uma instância, ambas precisam mostrar os mesmos dados — isso só é
possível porque agora o armazenamento é o Azure SQL.

---

## 6. Diagnóstico rápido

| Sintoma | Causa provável | Ação |
|---|---|---|
| `Login failed for user 'sqladmin'` | firewall, senha ou servidor errado | confira a connection string e as regras de firewall |
| `Cannot open database "corrigindosimulado"` | nome do banco errado ou banco ainda não criado | confira o nome no portal |
| Primeiro acesso muito lento | SQL serverless retomando | normal; o retry cobre |
| Erro de certificado TLS | `TrustServerCertificate`/proxy | mantenha `Encrypt=True` e valide a cadeia; não desligue em produção |
| `A connection string ... não foi configurada` | App Service sem `DefaultConnection` | adicione a connection string e reinicie |
| Exclusão retorna aviso | registro possui vínculos (proteção por FK) | remova os dependentes antes, ou mantenha o bloqueio |

---

## 7. Custos e limpeza

- Basic: ~US$ 5/mês; serverless tende a custar menos com pouco uso.
- Para remover tudo de teste:

```powershell
az group delete --name $rg --yes --no-wait   # cuidado: apaga o grupo inteiro
```
