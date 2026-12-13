# Gabarito — Correção Inteligente

<p align="center">
  <img src="./CorrigindoSimuladoWebApp/wwwroot/img/logoTopo_navbar.png" alt="Gabarito - Correção Inteligente" width="640">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white" alt=".NET 10">
  <img src="https://img.shields.io/badge/ASP.NET%20Core-MVC-512BD4?logo=dotnet&logoColor=white" alt="ASP.NET Core MVC">
  <img src="https://img.shields.io/badge/EF%20Core-10.0-512BD4" alt="EF Core 10">
  <img src="https://img.shields.io/badge/SQL%20Server-Azure%20SQL-CC2927?logo=microsoftsqlserver&logoColor=white" alt="SQL Server">
  <img src="https://img.shields.io/badge/OpenCvSharp-4-5C3EE8?logo=opencv&logoColor=white" alt="OpenCvSharp">
  <img src="https://img.shields.io/badge/Bootstrap-5.3-7952B3?logo=bootstrap&logoColor=white" alt="Bootstrap 5">
  <img src="https://img.shields.io/badge/CI%2FCD-GitHub%20Actions-2088FF?logo=githubactions&logoColor=white" alt="GitHub Actions">
  <img src="https://img.shields.io/badge/Azure-App%20Service-0078D4?logo=microsoftazure&logoColor=white" alt="Azure App Service">
</p>

<p align="center">
  <a href="https://correcao-gabaritos-inteligente-web-hga9hce2dncqb8db.canadaeast-01.azurewebsites.net">
    <img src="https://img.shields.io/badge/Acessar%20o%20sistema-online-2ea44f?style=for-the-badge&logo=googlechrome&logoColor=white" alt="Acessar o sistema">
  </a>
</p>

---

## Sobre o Projeto

O **Gabarito — Correção Inteligente** é uma aplicação web para gestão escolar e correção de simulados. O professor cadastra turmas, alunos e provas, e o sistema corrige os gabaritos — digitando as respostas ou **fotografando a folha de respostas**, que é lida automaticamente por visão computacional (OMR).

O objetivo é eliminar a correção manual repetitiva de dezenas de cartões-resposta e reduzir erros de digitação, mantendo histórico por aluno e por prova.

**Problemas que resolve:**

- Correção manual lenta de simulados com muitos alunos.
- Erros na contagem de acertos e no lançamento de notas.
- Falta de histórico organizado por turma, aluno e avaliação.
- Dificuldade em consolidar resultados (exportação em CSV/Excel).
- Perda de dados por armazenamento local — hoje tudo é persistido em banco SQL.

---

## 🌐 Demonstração

O sistema está publicado no Azure App Service:

**https://correcao-gabaritos-inteligente-web-hga9hce2dncqb8db.canadaeast-01.azurewebsites.net**

> O plano atual é o **F1 (Free)**: a primeira visita após um período de inatividade pode levar de 10 a 30 segundos (cold start).

---

## Funcionalidades

### Turmas
- Cadastro, edição, listagem e exclusão de turmas (nome, curso e ano letivo).
- Visualização dos alunos vinculados à turma.
- Exclusão bloqueada com mensagem amigável quando há alunos ou provas vinculados.

### Alunos
- Cadastro, edição, listagem e exclusão (nome, número de matrícula e turma).
- Numeração de matrícula única dentro da turma.
- Exclusão bloqueada quando existem correções vinculadas.

### Provas
- Cadastro, edição, listagem e exclusão (nome, quantidade de questões, gabarito oficial e turma).
- Gabarito oficial usado como referência para todas as correções da prova.

### Correção
- **Correção manual**: digitação do gabarito do aluno com validação (somente A–E e quantidade exata de questões).
- **Leitura por foto (OMR)**: envio de imagem da folha de respostas; o sistema identifica a matrícula e as 50 respostas usando OpenCV.
- **Correção em lote**: até **50 fotos** por envio (10 MB por imagem, 200 MB por requisição), com tela de revisão antes de salvar e relatório linha a linha (importadas, rejeitadas e motivo).
- **Regra de unicidade**: um aluno só pode ter **uma correção por prova** — duplicidades são bloqueadas no cadastro e no lote.
- **Resultado detalhado**: acertos totais e conferência questão a questão (gabarito × resposta × situação).
- **Exportações**: CSV geral da prova (nota + respostas por questão) e planilha individual compatível com Excel.

### Infraestrutura
- Persistência em **SQL Server / Azure SQL** com EF Core.
- Migrations aplicadas automaticamente no boot (com retry para cold start).
- Importador idempotente dos dados do aplicativo legado (`dados.json`).
- Interface responsiva com Bootstrap 5 (menu lateral, cards e modais).

---

## Capturas de Tela

| Tela principal | Cadastro de aluno |
|---|---|
| <img src="./CorrigindoSimuladoWebApp/docs/screenshots/tela%20principal.png" alt="Tela principal" width="420"> | <img src="./CorrigindoSimuladoWebApp/docs/screenshots/tela%20cadastro%20aluno.png" alt="Cadastro de aluno" width="420"> |
| Dashboard inicial com menu lateral e atalho **Nova Correção**. | Formulário de aluno com nome, matrícula e vínculo com a turma. |

| Listagem de provas | Detalhes da correção |
|---|---|
| <img src="./CorrigindoSimuladoWebApp/docs/screenshots/tela%20lista%20de%20provas.png" alt="Listagem de provas" width="420"> | <img src="./CorrigindoSimuladoWebApp/docs/screenshots/tela%20correcao%20detalhada.png" alt="Detalhes da correção" width="420"> |
| Provas cadastradas em cards, com ações de editar e excluir. | Desempenho do aluno questão a questão, total de acertos e exportação. |

> **Sugestão:** salve novos prints em `CorrigindoSimuladoWebApp/docs/screenshots/` seguindo o padrão `tela-<nome>.png` e adicione aqui.

---

## Tecnologias Utilizadas

| Categoria | Tecnologia |
|---|---|
| Linguagem | C# 14 (.NET 10) |
| Framework web | ASP.NET Core MVC com Razor Views |
| ORM | Entity Framework Core 10.0.16 (SQL Server + Migrations) |
| Banco de dados | SQL Server (LocalDB em dev) / Azure SQL Database |
| Visão computacional | OpenCvSharp4 4.0.0.20181225 (leitura OMR) |
| Front-end | Bootstrap 5.3.8, Bootstrap Icons 1.13.1, HTML/CSS/JS |
| Deploy | GitHub Actions + Azure App Service (Windows) |
| Utilitários | PowerShell 7 (importação), Docker (SQL Server local) |

---

## Como Executar o Projeto

### Pré-requisitos

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- Um SQL Server acessível:
  - **LocalDB** (padrão em desenvolvimento), ou
  - SQL Server Express, ou
  - SQL Server em Docker, ou
  - Azure SQL Database
- (Opcional) Docker, para subir um SQL Server local rapidamente.

### 1. Clonar o repositório

```bash
git clone https://github.com/fnm0303/CorrigindoSimuladoWebApp.git
cd CorrigindoSimuladoWebApp
```

### 2. Configurar o banco de dados

Por padrão, o ambiente de desenvolvimento usa LocalDB (`appsettings.Development.json`):

```
Server=(localdb)\mssqllocaldb;Database=CorrigindoSimulado;Trusted_Connection=True;TrustServerCertificate=True
```

Para usar outro servidor, defina a variável de ambiente:

```powershell
$env:ConnectionStrings__DefaultConnection = "Server=localhost,1433;Database=CorrigindoSimulado;User ID=sa;Password=SuaSenhaForte;TrustServerCertificate=True;Encrypt=True;"
```

SQL Server em Docker (opcional):

```bash
docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=SuaSenhaForte!" \
  -p 1433:1433 --name corrigindo-sql -d mcr.microsoft.com/mssql/server:2022-latest
```

> As migrations são aplicadas automaticamente na inicialização (`InicializadorBanco`). Não é necessário rodar `database update` manualmente.

### 3. Restaurar e executar

```bash
dotnet restore
dotnet run --project CorrigindoSimuladoWebApp
```

Acesse:

- HTTP: <http://localhost:5201>
- HTTPS: <https://localhost:7040>

### 4. (Opcional) Importar os dados do aplicativo antigo

O importador é **idempotente** (pode rodar várias vezes sem duplicar):

```powershell
dotnet run --project CorrigindoSimuladoWebApp -- --importar-json "C:\caminho\dados.json"
```

Sem caminho, ele usa `%LOCALAPPDATA%\CorrigindoSimulado-WebApp\dados.json`.

### 5. (Opcional) Criar uma nova migration

```bash
dotnet ef migrations add NomeDaMigration \
  --project CorrigindoSimuladoWebApp \
  --output-dir Compartilhado/Infraestrutura/Banco/Migrations
```

---

## Estrutura do Projeto

```
CorrigindoSimuladoWebApp/
├── Compartilhado/
│   ├── Apresentacao/          # Home, layout e configuração MVC
│   ├── Dominio/               # EntidadeBase
│   └── Infraestrutura/
│       ├── Banco/             # DbContext, repositórios, migrations, importador
│       └── Arquivos/          # Leitor do dados.json legado
├── Modulos/
│   ├── Turmas/                # Domínio, repositório, controller e views
│   ├── Alunos/
│   ├── Provas/
│   └── Correcoes/             # Correção manual, OMR e lote
├── wwwroot/                   # CSS e imagens (logo)
├── docs/screenshots/          # Capturas de tela
├── Properties/launchSettings.json
├── appsettings.json
└── appsettings.Development.json

docs/Deploy-Azure-SQL.md       # Roteiro de deploy no Azure
scripts/importar-dados-azure.ps1
Gabarito.html                  # Modelo imprimível da folha de respostas (A4)
```

### Arquitetura

Monólito **modular**, com módulos independentes (`Turmas`, `Alunos`, `Provas`, `Correcoes`) compartilhando uma camada `Compartilhado`. A separação segue o padrão **Domínio → Infraestrutura → Apresentação** dentro de cada módulo, com repositórios injetados via DI e regras de negócio no domínio.

---

## Deploy

O deploy é automático: todo push na branch `main` dispara o GitHub Actions, que compila, publica e envia para o **Azure App Service** `correcao-gabaritos-inteligente-web`.

**Site em produção:**
https://correcao-gabaritos-inteligente-web-hga9hce2dncqb8db.canadaeast-01.azurewebsites.net

A connection string fica nas **App settings** do App Service:

```
ConnectionStrings__DefaultConnection = Server=tcp:<servidor>.database.windows.net,1433;Database=<banco>;User ID=<usuario>;Password=<senha>;Encrypt=True;TrustServerCertificate=False;
```

O roteiro completo (criação do Azure SQL, firewall, importação e validação de persistência) está em [`docs/Deploy-Azure-SQL.md`](./docs/Deploy-Azure-SQL.md).

---

## Observações

- O projeto não possui licença definida até o momento.
- Os arquivos `debug_gabarito.jpg` e `debug_gabarito_desenhado.jpg` são artefatos de depuração do leitor OMR e **contêm dados pessoais de um aluno**; recomenda-se removê-los do repositório ou substituí-los por uma versão anonimizada.
- A tela de correção foi calibrada para o modelo de folha com marcadores fiducionais de 10 mm (veja `Gabarito.html`).
