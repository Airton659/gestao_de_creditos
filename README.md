# 🎓 Gestão de Créditos

![.NET](https://img.shields.io/badge/.NET%209-0f172a?style=for-the-badge&logo=dotnet&logoColor=a78bfa)
![JavaScript](https://img.shields.io/badge/JavaScript-0f172a?style=for-the-badge&logo=javascript&logoColor=facc15)
![SignalR](https://img.shields.io/badge/SignalR-0f172a?style=for-the-badge&logo=dotnet&logoColor=f472b6)
![Docker](https://img.shields.io/badge/Docker-0f172a?style=for-the-badge&logo=docker&logoColor=38bdf8)
![xUnit](https://img.shields.io/badge/xUnit-0f172a?style=for-the-badge&logo=dotnet&logoColor=4ade80)
![Playwright](https://img.shields.io/badge/Playwright-0f172a?style=for-the-badge&logo=playwright&logoColor=4ade80)

> Plataforma web para gestão e distribuição proporcional do Valor Por Crédito (VPC) em matrizes curriculares, com integração a sistemas ERP educacionais via WebService SOAP.

> ⚠️ Este é o repositório público do projeto. A versão em produção roda em ambiente privado com integração ao ERP TOTVS e SQL Server institucionais.

---

## Visão Geral

A plataforma permite que equipes de secretaria acadêmica:

- Selecionem o período letivo e a matriz curricular de cada curso
- Visualizem todas as disciplinas por período, com créditos e situação de oferta
- Calculem automaticamente o VPC de cada disciplina usando um motor de distribuição proporcional com ajuste exato de centavos (algoritmo Knapsack/DP)
- Gerenciem empréstimos de crédito entre períodos (disciplinas convidadas)
- Enviem os valores calculados diretamente ao ERP via integração batch

---

## Stack

| Camada | Tecnologia |
|---|---|
| Backend | .NET 9 · ASP.NET Core · Dapper · ODBC |
| Frontend | HTML/CSS/JS puro (SPA embutida no `wwwroot`) |
| Autenticação | JWT Bearer · validação contra WebService SOAP |
| Real-time | SignalR (estado de edição compartilhado entre sessões) |
| Infraestrutura | Docker · GitHub Container Registry |
| Testes Backend | xUnit · Moq · FluentAssertions |
| Testes Frontend | Playwright (E2E) |

---

## Estrutura do Projeto

```
gestao_de_creditos/
├── Controllers/          # Endpoints REST (auth, cursos, créditos, estado)
├── Services/             # Lógica de negócio (TotvsService, AuthService, CursosService...)
├── Models/               # Requests, Responses, Entities
├── Data/                 # SqlConnectionFactory (ODBC) + dados de exemplo JSON
├── Hubs/                 # EstadoHub (SignalR)
├── wwwroot/              # SPA — index.html com o motor de cálculo de VPC
├── Secretaria.Tests/
│   ├── Auth/             # AuthServiceTests — validação e geração de JWT
│   ├── Totvs/            # TotvsServiceTests — construção do payload SOAP
│   └── Cursos/           # CursosServiceTests — mapeamento da matriz curricular
├── tests/frontend/
│   ├── e2e.spec.js       # Playwright — motor de cálculo, auth e alertas
│   └── playwright.config.js
└── .github/workflows/
    ├── tests.yml         # CI: dotnet test + playwright test (PRs)
    └── deploy.yml        # CI: build e push da imagem Docker (main)
```

---

## Como Executar

### Pré-requisitos

- [.NET 9 SDK](https://dotnet.microsoft.com/download)
- Docker (para executar com compose)
- Acesso a um servidor ERP com WebService SOAP compatível

### Configuração

```bash
cp .env.example .env
```

| Variável | Descrição |
|---|---|
| `JWT_SECRET` | Chave secreta para assinar tokens JWT (mínimo 32 chars) |
| `TOTVS_ENDPOINT` | URL do WebService SOAP do ERP |
| `DB_HOST` | Hostname do servidor SQL Server |
| `DB_INSTANCE` | Nome da instância SQL Server |
| `DB_PORT` | Porta (padrão: 1433) |
| `DB_NAME` | Nome do banco de dados |
| `DB_USER` | Usuário do banco |
| `DB_PASS` | Senha do banco |

### Desenvolvimento local

```bash
# Com Docker Compose (hot reload)
docker compose -f docker-compose.dev.yml up

# Sem Docker (requer banco acessível via ODBC)
dotnet run --project Secretaria.Api.csproj
```

Disponível em `http://localhost:3001` (compose) ou `http://localhost:5000` (dotnet run).

---

## Testes

### Backend (xUnit)

```bash
dotnet test
```

| Suite | O que testa |
|---|---|
| `TotvsServiceTests` | Construção do payload SOAP, tratamento de erros HTTP |
| `AuthServiceTests` | Validação de credenciais, geração e formato do token JWT |
| `CursosServiceTests` | Mapeamento `DisciplinaRow → CursoResponse`, agrupamento por período, período 0 de optativas |

### Frontend (Playwright E2E)

```bash
cd tests/frontend
npm install
npx playwright install --with-deps
npx playwright test
```

| Teste | O que valida |
|---|---|
| Motor de Cálculo #1 | `calcularPeriodo` está no escopo global |
| Motor de Cálculo #2 | VPC = mensalidade / créditos (caso simples) |
| Motor de Cálculo #3 | Ajuste de centavos via Knapsack/DP garante `totalCalc` exato |
| Motor de Cálculo #4 | Disciplinas travadas preservam `lockedVpc` e repartem saldo restante |
| Auth #5 | Credenciais inválidas → mensagem de erro visível |
| Auth #6 | Login com sucesso → tela de autenticação oculta |
| Auth #7 | Sessão em `sessionStorage` mantém usuário logado após reload |
| Alerta #8 | `modalRepeatWarning` visível quando integração já foi registrada |
| Alerta #9 | `modalRepeatWarning` oculto para cursos ainda não integrados |

> Os testes de frontend usam intercepção de requisições (`page.route`) — não é necessário um backend real em execução.

---

## Arquitetura do Motor de Cálculo

O VPC é calculado em `calcularPeriodo(periodoNum, mensalidade)` dentro de `wwwroot/index.html`:

1. Separa disciplinas **ofertadas** em **travadas** (com VPC fixado por empréstimo) e **livres**
2. Calcula `saldoLivre = mensalidade − soma(lockedVpc × créditos das travadas)`
3. Divide o saldo proporcionalmente aos créditos das livres: `baseVpc = ceil(saldoLivre / credLivres, 2 casas)`
4. O arredondamento para cima gera um excesso de centavos — o algoritmo **Knapsack/DP** encontra o conjunto mínimo de disciplinas que deve receber −R$0,01 para zerar o excesso
5. Resultado: `totalCalc` é sempre exatamente igual à `mensalidade` (delta < R$0,001)

---

## Deploy

```bash
docker compose up -d
```

O workflow `deploy.yml` constrói e envia a imagem Docker para o GitHub Container Registry a cada push na `main`.

---

## Licença

MIT
