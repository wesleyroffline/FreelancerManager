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

        builder.Property(c => c.UserId).IsRequired();
        builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Email).IsRequired().HasMaxLength(100);
        builder.Property(c => c.Document).IsRequired().HasMaxLength(20);
        builder.Property(c => c.CreatedAt).IsRequired();

        // Relacionamento: 1 Freelancer (User) tem N Clientes.
        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(c => c.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.UserId)
            .HasDatabaseName("IX_Clients_UserId");

        // E-mail e documento são únicos POR FREELANCER, não globais:
        // dois usuários diferentes podem cadastrar o mesmo cliente.
        builder.HasIndex(c => new { c.UserId, c.Email })
            .IsUnique()
            .HasDatabaseName("IX_Clients_UserId_Email_Unique");

        builder.HasIndex(c => new { c.UserId, c.Document })
            .IsUnique()
            .HasDatabaseName("IX_Clients_UserId_Document_Unique");
    }
}
