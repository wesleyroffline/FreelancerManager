using FreelancerManager.Application.Interfaces.Security;
using FreelancerManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace FreelancerManager.Infrastructure.Persistence;

/// <summary>
/// Seed opcional da conta demo da vitrine pública.
///
/// Só roda quando Demo:Email e Demo:Password estão configurados
/// (variáveis de ambiente Demo__Email/Demo__Password). Sem elas, é um
/// no-op silencioso. A senha nunca fica hardcoded: chega por configuração
/// e é guardada apenas como hash, igual ao cadastro normal.
///
/// Idempotente: se o usuário demo já existe e já tem clientes, nada é
/// criado de novo. Isso permite rodar a cada inicialização — importante
/// em hospedagem com disco efêmero, onde o SQLite reseta em novo deploy
/// e a conta demo precisa renascer sozinha com os dados fictícios.
/// </summary>
public static class DemoDataSeeder
{
    public static async Task SeedAsync(
        FreelancerManagerDbContext db,
        IPasswordHasher passwordHasher,
        string? demoEmail,
        string? demoPassword,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(demoEmail)
            || string.IsNullOrWhiteSpace(demoPassword))
        {
            return;
        }

        var normalizedEmail = User.NormalizeEmail(demoEmail);

        var demoUser = await db.Users
            .FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

        if (demoUser is null)
        {
            demoUser = new User(
                "Freelancer Demo",
                normalizedEmail,
                passwordHasher.Hash(demoPassword));
            db.Users.Add(demoUser);
            await db.SaveChangesAsync(cancellationToken);
        }

        var alreadyHasData = await db.Clients
            .AnyAsync(c => c.UserId == demoUser.Id, cancellationToken);
        if (alreadyHasData)
            return;

        var now = DateTime.UtcNow;

        // Clientes 100% fictícios (documentos com dígitos verificadores
        // válidos apenas para passar na validação de domínio).
        var agencia = new Client(
            demoUser.Id,
            "Agência Horizonte Criativa",
            "contato@agenciahorizonte.example.com",
            "11222333000181");
        var marina = new Client(
            demoUser.Id,
            "Marina Duarte",
            "marina.duarte@example.com",
            "52998224725");
        var studio = new Client(
            demoUser.Id,
            "Studio Vetor Design",
            "financeiro@studiovetor.example.com",
            "12345678000195");
        db.Clients.AddRange(agencia, marina, studio);

        var site = new Contract(
            agencia.Id, "Site institucional", 8500m, now.AddDays(-45));
        var landing = new Contract(
            marina.Id, "Landing page de lançamento", 3200m, now.AddDays(-60));
        landing.CompleteContract();
        var identidade = new Contract(
            studio.Id, "Identidade visual completa", 4800m, now.AddDays(-20));
        var consultoria = new Contract(
            marina.Id, "Consultoria de portfólio", 1500m, now.AddDays(-90));
        consultoria.CancelContract();
        db.Contracts.AddRange(site, landing, identidade, consultoria);

        db.Receipts.AddRange(
            new Receipt(site.Id, "DEMO-2026-001", 4250m, 255m, "PIX", now.AddDays(-30)),
            new Receipt(landing.Id, "DEMO-2026-002", 3200m, 192m, "Transferência Bancária", now.AddDays(-10)),
            new Receipt(identidade.Id, "DEMO-2026-003", 2400m, 0m, "PIX", now.AddDays(-5)));

        await db.SaveChangesAsync(cancellationToken);
    }
}
