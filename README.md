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

Domain: O coração do sistema. Contém as entidades (User, Client, Contract, Receipt), Enums e as Exceções de Domínio. Não possui dependências externas.

Application: Onde ficam os casos de uso, DTOs, Interfaces dos Repositórios e Serviços.

Infrastructure: Implementação do EF Core, mapeamentos Fluent API, configuração do DbContext e os repositórios de dados.

API: Controllers, configuração de Injeção de Dependência, configuração do SQLite e Middlewares globais.

Principais Funcionalidades
Cadastro e listagem de Clientes e Contratos.

Emissão de recibos com cálculo automático do valor líquido (Bruto menos Deduções).

Cálculo de impostos flexível (inserido via porcentagem no ato da emissão do recibo, de 0 a 100%, arredondado para 2 casas decimais).

Integridade referencial: regras que impedem a exclusão de clientes que possuem contratos ativos vinculados (regra aplicada no back-end; a API devolve 409).

Validação de CPF/CNPJ (dígitos verificadores) e de e-mail; e-mail e documento do cliente são únicos por freelancer.

Ciclo de vida do contrato: concluir ou cancelar um contrato ativo.

Tratamento global de exceções para padronizar os retornos da API (HTTP 400, 401, 404, 409, 500).

Autenticação JWT multiusuário: cada freelancer se cadastra, faz login e só enxerga os próprios clientes, contratos e recibos. Acessar dado de outro usuário devolve 404, sem revelar que ele existe. Senhas são guardadas apenas como hash PBKDF2-HMAC-SHA256 com salt.

Endpoints de contratos
PUT /api/contracts/{id}/complete — conclui um contrato ativo.

PUT /api/contracts/{id}/cancel — cancela um contrato ativo.

Concluir ou cancelar um contrato que não está ativo devolve 400; um id inexistente devolve 404.

Erros da API
404 — o recurso referenciado não existe (ex: criar um contrato para um cliente inexistente, ou um recibo para um contrato inexistente).

409 — conflito com o estado atual (ex: excluir um cliente com contratos ativos, ou cadastrar um e-mail, documento ou número de recibo já utilizado).


Autenticação
Endpoints públicos:

POST /api/auth/register — cria a conta (nome, e-mail, senha com pelo menos 8 caracteres) e já devolve o token JWT. E-mail já cadastrado devolve 409.

POST /api/auth/login — devolve o token JWT. E-mail inexistente e senha errada devolvem o mesmo 401 genérico ("E-mail ou senha inválidos.").

Endpoints protegidos (header Authorization: Bearer <token>):

GET /api/auth/me — dados do usuário logado.

Todos os endpoints de clientes, contratos e recibos exigem token válido e retornam apenas os dados do dono do token.

A chave de assinatura do JWT nunca fica no código nem no appsettings.json. Em desenvolvimento, configure com user-secrets usando uma chave longa e aleatória gerada por você (pelo menos 32 caracteres; não reutilize exemplos de tutoriais):

dotnet user-secrets set "Jwt:Key" "<sua-chave-longa-e-aleatoria>" --project FreelancerManager.API

Em produção, use a variável de ambiente Jwt__Key. Sem uma chave válida, a API se recusa a iniciar e explica o motivo. No front-end, o token fica em sessionStorage e é descartado ao sair ou ao receber 401.

Como rodar o projeto
O projeto foi desenhado para ser facilmente testado por qualquer pessoa. O banco de dados SQLite é criado e atualizado automaticamente na primeira execução, sem a necessidade de instalar servidores de banco de dados.

Pré-requisitos:

.NET 10 SDK

Um navegador web moderno

Passo a passo:

1 - Clone o repositório:
git clone https://github.com/wesleyroffline/FreelancerManager.git
cd FreelancerManager
2 - Configure a chave JWT com user-secrets (ver seção "Autenticação" acima). Sem ela a API não inicia.
3 - Rode a API (as migrações do banco de dados serão aplicadas automaticamente):
dotnet run --project FreelancerManager.API
4 - A API estará rodando em http://localhost:5148. Você pode acessar a documentação interativa (Swagger) em: http://localhost:5148/swagger.
5 - Para abrir o Front-end, acesse http://localhost:5148/ no navegador. A API serve os arquivos da pasta FreelancerManagerWeb; não é mais necessário abrir o index.html via file://. Para apontar o front para outra API, defina window.FREELANCER_API_BASE_URL antes de carregar o app.js.

Observações
- A migration da autenticação multiusuário (tabela de usuários, dono do cliente e índices únicos por usuário) já está no repositório e é aplicada automaticamente na inicialização.
- Bancos locais antigos têm clientes sem dono e são incompatíveis com o isolamento: apague o arquivo freelancer.db local de desenvolvimento (na pasta FreelancerManager.API) antes de rodar a nova versão, e cadastre seu usuário pelo front-end.
- O CORS aceita apenas origens locais (localhost / 127.0.0.1).
- CI: a cada push ou pull request para a main, o GitHub Actions roda dotnet build e dotnet test.

Deploy (demo pública)
O projeto está preparado para deploy gratuito no Render via Docker, usando o Dockerfile e o blueprint render.yaml da raiz do repositório. A cada push na main, o Render reconstrói a imagem e publica a nova versão, com HTTPS automático.

Variáveis de ambiente necessárias no painel do Render (nenhum segredo fica no código):
- Jwt__Key — chave longa e aleatória de assinatura do JWT (pelo menos 32 caracteres), gerada só para produção.
- Demo__Email e Demo__Password — conta demo da vitrine. Na inicialização, se essas variáveis existirem, a API cria esse usuário com clientes, contratos e recibos fictícios, para qualquer visitante explorar o sistema sem se cadastrar.
- Swagger__Enabled=true — expõe o /swagger também fora do ambiente de desenvolvimento.

Avisos honestos da demo gratuita: o serviço dorme após cerca de 15 minutos sem acesso, então o primeiro carregamento pode levar de 30 a 60 segundos; e o disco é efêmero, ou seja, o banco SQLite pode resetar em um novo deploy — por isso a conta demo é recriada automaticamente a cada inicialização. Para uso real e persistente, o próximo passo seria migrar para um PostgreSQL gerenciado.

Também é possível rodar a imagem localmente:
docker build -t freelancermanager .
docker run -p 8080:8080 -e Jwt__Key="<sua-chave-longa-e-aleatoria>" -e Demo__Email="demo@example.com" -e Demo__Password="<senha-demo>" freelancermanager
Depois acesse http://localhost:8080/.

Autor
Wesley R Offline
