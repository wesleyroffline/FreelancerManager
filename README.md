# FreelancerManager

[![CI](https://github.com/wesleyroffline/FreelancerManager/actions/workflows/ci.yml/badge.svg)](https://github.com/wesleyroffline/FreelancerManager/actions/workflows/ci.yml)

**[▶ Acessar a demo pública](https://freelancermanager.onrender.com/)**

Sistema full-stack para profissionais autônomos gerenciarem clientes, contratos, recibos e finanças em um só lugar, com autenticação multiusuário e isolamento completo de dados entre freelancers.

Este projeto é a peça central do meu portfólio de desenvolvimento back-end. O objetivo foi aplicar, em um sistema funcional e publicado, padrões usados em ambientes corporativos: Clean Architecture, Domain-Driven Design (DDD), testes automatizados, integração contínua e deploy com Docker.

## Demo

A demo está no ar em **https://freelancermanager.onrender.com/**, hospedada gratuitamente no Render.

- **Conta demo:** e-mail `demo@freelancermanager.dev`, senha `Demo@2026`. Se preferir, você também pode criar sua própria conta em segundos pela tela de cadastro.
- A conta demo é criada automaticamente na inicialização, já com clientes, contratos e recibos fictícios para exploração.
- **Cold start:** no plano gratuito, o serviço dorme após um período de inatividade, então o primeiro acesso pode demorar alguns segundos a mais enquanto ele acorda.
- **Dados temporários:** o disco da demo é efêmero e o banco pode resetar em um novo deploy. Quando isso acontece, a conta demo e seus dados fictícios são recriados automaticamente pelo seed de inicialização. Não use a demo para guardar dados reais.

A documentação interativa da API também está disponível na demo, em [/swagger](https://freelancermanager.onrender.com/swagger).

## Screenshots

![Tela de login do FreelancerManager](docs/images/login.png)

![Tela de clientes com dados fictícios da conta demo](docs/images/clients.png)

![Tela de contratos com status ativo, concluído e cancelado](docs/images/contracts.png)

![Tela de recibos com valores bruto, imposto e líquido](docs/images/receipts.png)

## Funcionalidades

- Cadastro, listagem, consulta e exclusão de clientes.
- Cadastro, listagem e consulta de contratos, com ciclo de vida: concluir ou cancelar um contrato ativo.
- Emissão, listagem, consulta, atualização e exclusão de recibos, com cálculo automático do valor líquido (bruto menos deduções).
- Cálculo de impostos flexível com o padrão **Strategy**: a dedução é informada em porcentagem na emissão do recibo (de 0% a 100%) e arredondada para duas casas decimais, sem engessar a regra no domínio.
- Validação de CPF/CNPJ pelos dígitos verificadores e validação de formato de e-mail.
- E-mail e documento do cliente únicos **por freelancer**: dois usuários diferentes podem cadastrar clientes com o mesmo e-mail/documento sem conflito.
- Regra de integridade no back-end: um cliente com contratos ativos não pode ser excluído; a API responde **409**.
- Referências verificadas: criar contrato para cliente inexistente ou recibo para contrato inexistente responde **404**.
- Erros padronizados por middleware global, com respostas HTTP **400, 401, 404, 409 e 500** em formato consistente.
- Front-end servido pela própria API, sem build: HTML, CSS e JavaScript vanilla consumindo os endpoints via Fetch API.

## Autenticação e isolamento de dados

- Autenticação **JWT multiusuário**: cada freelancer se cadastra, faz login e só enxerga os próprios clientes, contratos e recibos.
- Senhas guardadas apenas como hash **PBKDF2-HMAC-SHA256** com salt aleatório por senha; nunca em texto puro.
- Login com e-mail inexistente e login com senha errada devolvem o mesmo **401 genérico** ("E-mail ou senha inválidos."), sem revelar se o e-mail existe.
- Cadastro com e-mail já utilizado devolve **409**; senha com menos de 8 caracteres é rejeitada.
- Acessar, alterar ou excluir dado de outro usuário devolve **404**, como se ele não existisse — sem confirmar a existência do registro.
- A chave de assinatura do JWT nunca fica no código: em desenvolvimento ela vem de **user-secrets** e, em produção, da variável de ambiente `Jwt__Key`. Sem uma chave válida (mínimo de 32 caracteres), a API se recusa a iniciar e explica o motivo.
- No front-end, o token fica em `sessionStorage` e é descartado ao sair ou ao receber um 401.

## Stack

**Back-end**

- C# e .NET 10
- ASP.NET Core Web API
- Entity Framework Core com SQLite (portabilidade zero-config; migrations aplicadas automaticamente na inicialização)
- Clean Architecture e DDD, com guard clauses no domínio
- Autenticação JWT (Bearer) e hash de senha PBKDF2

**Front-end**

- HTML5 e CSS3
- JavaScript vanilla (Fetch API e manipulação de DOM, sem framework e sem etapa de build)

**Qualidade e entrega**

- xUnit, Moq e FluentAssertions
- GitHub Actions (CI com build e testes a cada push e pull request para a `main`)
- Docker (imagem multi-stage) e deploy no Render

## Arquitetura

A solução é dividida em camadas com dependências apontando para dentro: o domínio não conhece banco, HTTP nem framework.

```mermaid
flowchart LR
    Web["FreelancerManagerWeb<br/>HTML/CSS/JS vanilla"] -->|Fetch API + JWT| API
    subgraph API["FreelancerManager.API"]
        Controllers["Controllers + middlewares<br/>auth, erros, Swagger, /health"]
    end
    API --> Application["FreelancerManager.Application<br/>casos de uso, DTOs, interfaces"]
    Application --> Domain["FreelancerManager.Domain<br/>entidades, enums, exceções"]
    Infrastructure["FreelancerManager.Infrastructure<br/>EF Core, repositórios, hash, JWT, seed demo"] --> Application
    Infrastructure --> Domain
    Infrastructure --> DB[("SQLite")]
    API -.->|injeção de dependência| Infrastructure
```

- **Domain:** entidades (`User`, `Client`, `Contract`, `Receipt`), enums e exceções de domínio. Nenhuma dependência externa.
- **Application:** casos de uso, DTOs, serviços e as interfaces de repositórios e segurança que a infraestrutura implementa.
- **Infrastructure:** EF Core com mapeamentos Fluent API, repositórios, hash de senha, emissão de JWT e o seed da conta demo.
- **API:** controllers, injeção de dependência, autenticação/autorização, middleware global de exceções, Swagger e o front-end estático.
- **FreelancerManagerWeb:** interface do usuário, servida pela própria API na raiz `/`.

## Como rodar localmente

Pré-requisitos: [.NET 10 SDK](https://dotnet.microsoft.com/download) e um navegador moderno. Não é preciso instalar servidor de banco de dados: o SQLite é criado e atualizado automaticamente na primeira execução.

```powershell
# 1. Clone o repositório
git clone https://github.com/wesleyroffline/FreelancerManager.git
cd FreelancerManager

# 2. Configure a chave JWT com user-secrets, usando uma chave longa e
#    aleatória gerada por você (mínimo de 32 caracteres).
#    Sem ela, a API não inicia.
dotnet user-secrets set "Jwt:Key" "<sua-chave-longa-e-aleatoria>" --project FreelancerManager.API

# 3. Rode a API (as migrations são aplicadas automaticamente)
dotnet run --project FreelancerManager.API
```

Depois, acesse:

- **Front-end:** http://localhost:5148/
- **Swagger:** http://localhost:5148/swagger
- **Health check:** http://localhost:5148/health

> **Banco local antigo:** versões anteriores à autenticação multiusuário tinham clientes sem dono, incompatíveis com o isolamento de dados. Se você já rodou uma versão antiga, apague o arquivo `freelancer.db` local de desenvolvimento (na pasta `FreelancerManager.API`) antes de rodar a versão atual, e cadastre seu usuário pela tela inicial.

O CORS aceita apenas origens locais (localhost / 127.0.0.1); em produção, o front-end é servido pela mesma origem da API.

## Como rodar com Docker

```powershell
docker build -t freelancermanager .
docker run -p 8080:8080 -e Jwt__Key="<sua-chave-longa-e-aleatoria>" freelancermanager
```

Depois acesse http://localhost:8080/.

Para subir já com a conta demo e os dados fictícios, acrescente as variáveis opcionais do seed:

```powershell
docker run -p 8080:8080 `
  -e Jwt__Key="<sua-chave-longa-e-aleatoria>" `
  -e Demo__Email="demo@example.com" `
  -e Demo__Password="<senha-da-conta-demo>" `
  freelancermanager
```

## Deploy

A demo pública roda no [Render](https://render.com), no plano gratuito, a partir do `Dockerfile` e do blueprint `render.yaml` da raiz do repositório. A cada push na `main`, o Render reconstrói a imagem e publica a nova versão, com HTTPS automático.

Variáveis de ambiente configuradas no painel do Render (nenhum segredo fica no código):

| Variável | Uso |
| --- | --- |
| `Jwt__Key` | Chave longa e aleatória de assinatura do JWT, gerada só para produção |
| `Demo__Email` / `Demo__Password` | Conta demo criada pelo seed na inicialização, com dados fictícios |
| `Swagger__Enabled` | `true` expõe o `/swagger` também fora do ambiente de desenvolvimento |
| `ASPNETCORE_ENVIRONMENT` | `Production` |

O health check da plataforma aponta para `GET /health`, e a aplicação lê a porta da variável `PORT` injetada pelo Render.

## Testes

```powershell
dotnet test
```

A suíte tem **43 testes** cobrindo regras de domínio e validação (clientes, CPF/CNPJ, cálculo de impostos), autenticação (cadastro duplicado, senha curta, login e erro genérico), isolamento entre usuários, hash de senha e o seed da conta demo. O CI do GitHub Actions roda build e testes a cada push e pull request para a `main`.

## Endpoints principais

Endpoints públicos:

| Método | Rota | Descrição |
| --- | --- | --- |
| `POST` | `/api/auth/register` | Cria a conta (nome, e-mail e senha com pelo menos 8 caracteres) e já devolve o token JWT |
| `POST` | `/api/auth/login` | Devolve o token JWT; credenciais inválidas retornam o mesmo 401 genérico |
| `GET` | `/health` | Health check da plataforma de deploy |

Endpoints protegidos (header `Authorization: Bearer <token>`), sempre restritos aos dados do dono do token:

| Método | Rota | Descrição |
| --- | --- | --- |
| `GET` | `/api/auth/me` | Dados do usuário logado |
| `POST` | `/api/clients` | Cadastra um cliente |
| `GET` | `/api/clients` | Lista os clientes do usuário |
| `GET` | `/api/clients/{id}` | Consulta um cliente |
| `DELETE` | `/api/clients/{id}` | Exclui um cliente (409 se houver contratos ativos) |
| `POST` | `/api/contracts` | Cadastra um contrato para um cliente do usuário |
| `GET` | `/api/contracts` | Lista os contratos do usuário |
| `GET` | `/api/contracts/{id}` | Consulta um contrato |
| `PUT` | `/api/contracts/{id}/complete` | Conclui um contrato ativo |
| `PUT` | `/api/contracts/{id}/cancel` | Cancela um contrato ativo |
| `POST` | `/api/receipts` | Emite um recibo para um contrato do usuário |
| `GET` | `/api/receipts` | Lista os recibos do usuário |
| `GET` | `/api/receipts/{id}` | Consulta um recibo |
| `PUT` | `/api/receipts/{id}` | Atualiza um recibo |
| `DELETE` | `/api/receipts/{id}` | Exclui um recibo |

Concluir ou cancelar um contrato que não está ativo devolve 400; um id inexistente — ou pertencente a outro usuário — devolve 404.

## Roadmap

- [ ] CRUD completo, com edição de clientes e contratos, busca e paginação nas listagens
- [ ] Refresh token e recuperação de senha
- [ ] PostgreSQL gerenciado para persistência real em produção
- [ ] Confirmação de e-mail e rate limiting no login

## Autor

**Wesley R Offline** — [github.com/wesleyroffline](https://github.com/wesleyroffline)
