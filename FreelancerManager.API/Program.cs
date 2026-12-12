using System.Text;
using FreelancerManager.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Application.Interfaces.Security;
using FreelancerManager.Application.Security;
using FreelancerManager.Infrastructure.Persistence.Repositories;
using FreelancerManager.Infrastructure.Security;
using FreelancerManager.API.Middlewares;
using FreelancerManager.Application.Services;

var builder = WebApplication.CreateBuilder(args);

// Plataformas de deploy (Render etc.) injetam a porta na variável PORT.
// Sem PORT (desenvolvimento local), vale o launchSettings (5148).
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrWhiteSpace(port)
    && int.TryParse(port, out var portNumber)
    && portNumber is > 0 and <= 65535)
{
    builder.WebHost.UseUrls($"http://+:{portNumber}");
}
//  Serviços
builder.Services.AddControllers();

// Autenticação JWT. A chave NUNCA fica no código/appsettings:
// desenvolvimento = user-secrets, produção = variável Jwt__Key.
var jwtOptions = builder.Configuration.GetSection("Jwt").Get<JwtOptions>() ?? new JwtOptions();
if (string.IsNullOrWhiteSpace(jwtOptions.Key) || jwtOptions.Key.Length < 32)
{
    throw new InvalidOperationException(
        "A chave JWT (Jwt:Key) está ausente ou tem menos de 32 caracteres. " +
        "Configure uma chave longa e aleatória com: " +
        "dotnet user-secrets set \"Jwt:Key\" \"<chave-longa-gerada-por-voce>\" " +
        "--project FreelancerManager.API (ou a variável de ambiente Jwt__Key).");
}
if (string.IsNullOrWhiteSpace(jwtOptions.Issuer)) jwtOptions.Issuer = "FreelancerManager.API";
if (string.IsNullOrWhiteSpace(jwtOptions.Audience)) jwtOptions.Audience = "FreelancerManager.Web";
if (jwtOptions.ExpirationHours <= 0) jwtOptions.ExpirationHours = 2;
builder.Services.AddSingleton(jwtOptions);

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Mantém os nomes curtos das claims ("sub", "email", "name").
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.Key)),
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });
builder.Services.AddAuthorization();
builder.Services.AddCors(options =>
{
    // Apenas origens locais (localhost / 127.0.0.1, qualquer porta).
    // Mesmo com JWT, AllowAnyOrigin exporia a API a qualquer site.
    options.AddPolicy("LocalOnly", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
        {
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri))
                return false;
            return uri.IsLoopback;
        })
        .AllowAnyMethod()
        .AllowAnyHeader();
    });
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Cole apenas o token JWT (sem o prefixo Bearer)."
    });
    options.AddSecurityRequirement(document => new OpenApiSecurityRequirement
    {
        [new OpenApiSecuritySchemeReference("Bearer", document)] = []
    });
});

//  DbContext + SQLite (com caminho ABSOLUTO — banco sempre na pasta da API)

var rawConnectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=freelancer.db";

var connectionStringBuilder = new SqliteConnectionStringBuilder(rawConnectionString);
if (!Path.IsPathRooted(connectionStringBuilder.DataSource))
{
    connectionStringBuilder.DataSource = Path.Combine(
        builder.Environment.ContentRootPath,
        connectionStringBuilder.DataSource);
}

builder.Services.AddDbContext<FreelancerManagerDbContext>(options =>
    options.UseSqlite(connectionStringBuilder.ToString()));


// Injeção de Dependência (Repositórios e Serviços)

// Receipt (Recibos)
builder.Services.AddScoped<IReceiptRepository, ReceiptRepository>();
builder.Services.AddScoped<IReceiptService, ReceiptService>();
builder.Services.AddScoped<ITaxCalculationStrategy, StandardTaxCalculationStrategy>();

// Client (Clientes)
builder.Services.AddScoped<IClientRepository, ClientRepository>();
builder.Services.AddScoped<IClientService, ClientService>();

// Contract (Contratos)
builder.Services.AddScoped<IContractRepository, ContractRepository>();
builder.Services.AddScoped<IContractService, ContractService>();


// Auth (usuários, hash de senha e emissão de JWT)
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
builder.Services.AddSingleton<ITokenService, JwtTokenService>();

var app = builder.Build();

// Serve o front-end (pasta FreelancerManagerWeb, irmã da API) quando ela
// existir, em http://localhost:5148/. Sem ela, a API continua normal.
var webRootPath = Path.GetFullPath(Path.Combine(builder.Environment.ContentRootPath, "..", "FreelancerManagerWeb"));
if (Directory.Exists(webRootPath))
{
    var fileProvider = new PhysicalFileProvider(webRootPath);
    app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = fileProvider });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = fileProvider });
}

app.UseCors("LocalOnly");
app.UseMiddleware<ExceptionHandlingMiddleware>();


// Aplica migrations pendentes na inicialização.

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<FreelancerManagerDbContext>();
    await db.Database.MigrateAsync();

    // Seed opcional da conta demo (Demo__Email/Demo__Password). Sem as
    // variáveis, nada é criado. Útil na demo pública, onde o disco é
    // efêmero e o banco pode resetar a cada deploy.
    var passwordHasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
    await DemoDataSeeder.SeedAsync(
        db,
        passwordHasher,
        builder.Configuration["Demo:Email"],
        builder.Configuration["Demo:Password"]);
}


// Pipeline HTTP

// Atrás do proxy da plataforma (Render termina o TLS e fala HTTP com o
// container): confiar nos headers X-Forwarded-* para enxergar o esquema
// e o IP reais, sem redirect HTTPS em loop.
var forwardedHeaders = new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto
};
forwardedHeaders.KnownIPNetworks.Clear();
forwardedHeaders.KnownProxies.Clear();
app.UseForwardedHeaders(forwardedHeaders);

// Swagger em Development sempre; fora dele, só com Swagger__Enabled=true
// (usado na demo pública para recrutadores técnicos explorarem a API).
if (app.Environment.IsDevelopment()
    || builder.Configuration.GetValue<bool>("Swagger:Enabled"))
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Redirect HTTPS só em Development: em produção quem cuida do TLS é o
// proxy da plataforma; redirecionar aqui geraria loop.
if (app.Environment.IsDevelopment())
{
    app.UseHttpsRedirection();
}
app.UseAuthentication();
app.UseAuthorization();
// Health check público para a plataforma de deploy (Render).
app.MapGet("/health", () => Results.Ok(new { status = "ok" }))
    .AllowAnonymous();

app.MapControllers();

app.Run();
