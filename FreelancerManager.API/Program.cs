using FreelancerManager.Infrastructure.Persistence;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using FreelancerManager.Application.Interfaces.Repositories;
using FreelancerManager.Infrastructure.Persistence.Repositories;
using FreelancerManager.API.Middlewares;
using FreelancerManager.Application.Services;

var builder = WebApplication.CreateBuilder(args);
//  Serviços
builder.Services.AddControllers();
builder.Services.AddCors(options =>
{
    // Apenas origens locais (localhost / 127.0.0.1, qualquer porta).
    // A API não tem autenticação, então AllowAnyOrigin exporia clientes,
    // contratos e recibos a qualquer site. Autenticação completa
    // (ex: JWT) continua como próximo passo e não entra neste PR.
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
builder.Services.AddSwaggerGen();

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
}


// Pipeline HTTP

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();
