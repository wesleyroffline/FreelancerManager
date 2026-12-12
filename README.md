FreelancerManager - Sistema de Gestão de Freelancer e Emissão de Recibos

Um sistema Full-Stack desenvolvido para profissionais autônomos (designers, desenvolvedores, etc.) gerenciarem seus clientes, contratos e finanças de forma centralizada, incluindo a emissão automatizada de recibos.

Sobre o Projeto
Este projeto foi construído como a peça central do meu portfólio de desenvolvimento Back-end. O principal objetivo foi aplicar na prática padrões de arquitetura de software utilizados em ambientes corporativos, como Clean Architecture, Domain-Driven Design (DDD) e testes unitários.

O grande diferencial técnico do projeto é o desacoplamento das regras de negócio. O cálculo de impostos, por exemplo, não fica engessado no domínio da aplicação; ele utiliza o Padrão Strategy, permitindo que diferentes regras de dedução (ou até mesmo nenhuma) sejam aplicadas de forma flexível.

Stack de Tecnologias
Back-end:

C# e .NET 10

ASP.NET Core Web API

Entity Framework Core e SQLite (foco em portabilidade zero-config)

Clean Architecture e DDD

xUnit, Moq e FluentAssertions (Testes Unitários)

Front-end:

HTML5 e CSS3

JavaScript Vanilla (Fetch API para consumo dos endpoints e manipulação de DOM)

Arquitetura
A solução está dividida em quatro camadas isoladas:

Domain: O coração do sistema. Contém as entidades (Client, Contract, Receipt), Enums e as Exceções de Domínio. Não possui dependências externas.

Application: Onde ficam os casos de uso, DTOs, Interfaces dos Repositórios e Serviços.

Infrastructure: Implementação do EF Core, mapeamentos Fluent API, configuração do DbContext e os repositórios de dados.

API: Controllers, configuração de Injeção de Dependência, configuração do SQLite e Middlewares globais.

Principais Funcionalidades
Cadastro e listagem de Clientes e Contratos.

Emissão de recibos com cálculo automático do valor líquido (Bruto menos Deduções).

Cálculo de impostos flexível (inserido via porcentagem no ato da emissão do recibo, de 0 a 100%, arredondado para 2 casas decimais).

Integridade referencial: regras que impedem a exclusão de clientes que possuem contratos ativos vinculados (regra aplicada no back-end; a API devolve 409).

Validação de CPF/CNPJ (dígitos verificadores) e de e-mail; e-mail e documento do cliente são únicos.

Ciclo de vida do contrato: concluir ou cancelar um contrato ativo.

Tratamento global de exceções para padronizar os retornos da API (HTTP 400, 404, 409, 500).

Endpoints de contratos
PUT /api/contracts/{id}/complete — conclui um contrato ativo.

PUT /api/contracts/{id}/cancel — cancela um contrato ativo.

Concluir ou cancelar um contrato que não está ativo devolve 400; um id inexistente devolve 404.

Erros da API
404 — o recurso referenciado não existe (ex: criar um contrato para um cliente inexistente, ou um recibo para um contrato inexistente).

409 — conflito com o estado atual (ex: excluir um cliente com contratos ativos, ou cadastrar um e-mail, documento ou número de recibo já utilizado).

Como rodar o projeto
O projeto foi desenhado para ser facilmente testado por qualquer pessoa. O banco de dados SQLite é criado e atualizado automaticamente na primeira execução, sem a necessidade de instalar servidores de banco de dados.

Pré-requisitos:

.NET 10 SDK

Um navegador web moderno

Passo a passo:

1 - Clone o repositório:
git clone https://github.com/wesleyroffline/FreelancerManager.git
cd FreelancerManager
2 - Rode a API (as migrações do banco de dados serão aplicadas automaticamente):
dotnet run --project FreelancerManager.API
3 - A API estará rodando em http://localhost:5148. Você pode acessar a documentação interativa (Swagger) em: http://localhost:5148/swagger.
4 - Para abrir o Front-end, acesse http://localhost:5148/ no navegador. A API serve os arquivos da pasta FreelancerManagerWeb; não é mais necessário abrir o index.html via file://. Para apontar o front para outra API, defina window.FREELANCER_API_BASE_URL antes de carregar o app.js.

Observações
- Os índices únicos de e-mail e documento do cliente exigem uma migration. Gere-a com:
  dotnet ef migrations add AddClientUniqueIndexes --project FreelancerManager.Infrastructure --startup-project FreelancerManager.API
- O CORS aceita apenas origens locais (localhost / 127.0.0.1). A autenticação completa (ex: JWT) ainda é um próximo passo e não está implementada: hoje a API continua aberta para quem tiver acesso local a ela.
- CI: a cada push ou pull request para a main, o GitHub Actions roda dotnet build e dotnet test.

Autor
Wesley R Offline
