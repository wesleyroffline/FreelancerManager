using FreelancerManager.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FreelancerManager.Infrastructure.Persistence.Configurations;

public sealed class ClientConfiguration : IEntityTypeConfiguration<Client>
{
    public void Configure(EntityTypeBuilder<Client> builder)
    {
        builder.ToTable("Clients");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Id).ValueGeneratedNever();

        builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Email).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Document).IsRequired().HasMaxLength(20);
        builder.Property(c => c.CreatedAt).IsRequired();

        // E-mail e documento são únicos. Gere a migration correspondente
        // antes de rodar em um banco existente:
        // dotnet ef migrations add AddClientUniqueIndexes
        //   --project FreelancerManager.Infrastructure
        //   --startup-project FreelancerManager.API
        builder.HasIndex(c => c.Email)
            .IsUnique()
            .HasDatabaseName("IX_Clients_Email_Unique");

        builder.HasIndex(c => c.Document)
            .IsUnique()
            .HasDatabaseName("IX_Clients_Document_Unique");
    }
}
