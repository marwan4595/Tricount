using Microsoft.EntityFrameworkCore;
using TricountApp.Models.Entities;
using TricountApp.Helpers;

namespace TricountApp.Models;

public class TricountContext(DbContextOptions<TricountContext> options) : DbContext(options)
{
    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        base.OnConfiguring(optionsBuilder);
        optionsBuilder.LogTo(Console.WriteLine, LogLevel.Information).EnableSensitiveDataLogging();
    }

    //initialisation des tables
    public DbSet<User> Users => Set<User>();
    public DbSet<Tricount> Tricounts => Set<Tricount>();
    public DbSet<Participation> Participations => Set<Participation>();
    public DbSet<Operation> Operations => Set<Operation>();
    public DbSet<Repartition> Repartitions => Set<Repartition>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // configuration de la relation many to many entre User et Tricount passant par Participation
        modelBuilder.Entity<Participation>().HasKey(p => new { p.TricountId, p.UserId }); // cle composite

        modelBuilder
            .Entity<Participation>()
            .HasOne(p => p.User)
            .WithMany(u => u.Participations)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<Participation>()
            .HasOne(p => p.Tricount)
            .WithMany(t => t.Participants)
            .HasForeignKey(p => p.TricountId)
            .OnDelete(DeleteBehavior.Cascade);

        // configuration de la relation many to many entre User et Operation
        modelBuilder.Entity<Repartition>().HasKey(r => new { r.OperationId, r.UserId }); // cle composite

        modelBuilder
            .Entity<Repartition>()
            .HasOne(r => r.User)
            .WithMany(u => u.Repartitions)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder
            .Entity<Repartition>()
            .HasOne(r => r.Operation)
            .WithMany(o => o.Repartitions)
            .HasForeignKey(r => r.OperationId)
            .OnDelete(DeleteBehavior.Cascade);

        // configuration de la relation one to many entre Operation et Initiateur
        modelBuilder
            .Entity<Operation>()
            .HasOne(o => o.Initiator)
            .WithMany(u => u.InitiatedOperations)
            .HasForeignKey(o => o.InitiatorId)
            .OnDelete(DeleteBehavior.Restrict);

        // configuration de la relation one to many entre Operation et tricount
        modelBuilder
            .Entity<Operation>()
            .HasOne(o => o.Tricount)
            .WithMany(t => t.Operations)
            .HasForeignKey(o => o.TricountId)
            .OnDelete(DeleteBehavior.Restrict); // evite de supprimer le tricount alors qu'elle possede des operations

        // configuration des contraintes et options de colonnes :

        // - montant avec précision pour postgreSQL
        modelBuilder.Entity<Operation>().Property(o => o.Amount).HasColumnType("numeric(12,2)");

        // - contrainte d'unicité sur l'email
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();

        // - contrainte required sur l'email
        modelBuilder.Entity<User>().Property(u => u.Email).IsRequired();

        // - contrainte required sur le titre d'un tricount
        modelBuilder.Entity<Tricount>().Property(t => t.Title).IsRequired();

        // - contrainte required sur le titre d'une operation
        modelBuilder.Entity<Operation>().Property(o => o.Title).IsRequired();

        // Remplissage des tables :

        // - User
        modelBuilder
            .Entity<User>()
            .HasData(
                new User
                {
                    Id = 1,
                    Email = "boverhaegen@epfc.eu",
                    Password = PasswordHasher.Hash("Password1,"),
                    Name = "Boris",
                    Iban = null,
                    Role = Roles.BasicUser,
                },
                new User
                {
                    Id = 2,
                    Email = "bepenelle@epfc.eu",
                    Password = PasswordHasher.Hash("Password1,"),
                    Name = "Benoît",
                    Iban = null,
                    Role = Roles.BasicUser,
                },
                new User
                {
                    Id = 3,
                    Email = "xapigeolet@epfc.eu",
                    Password = PasswordHasher.Hash("Password1,"),
                    Name = "Xavier",
                    Iban = null,
                    Role = Roles.BasicUser,
                },
                new User
                {
                    Id = 4,
                    Email = "mamichel@epfc.eu",
                    Password = PasswordHasher.Hash("Password1,"),
                    Name = "Marc",
                    Iban = "BE12 1234 1234 1234",
                    Role = Roles.BasicUser,
                },
                new User
                {
                    Id = 5,
                    Email = "gedielman@epfc.eu",
                    Password = PasswordHasher.Hash("Password1,"),
                    Name = "Geoffrey",
                    Iban = "BE45 4567 4567 4567",
                    Role = Roles.BasicUser,
                },
                new User
                {
                    Id = 9,
                    Email = "admin@epfc.eu",
                    Password = PasswordHasher.Hash("Password1,"),
                    Name = "Admin",
                    Iban = null,
                    Role = Roles.Admin,
                }
            );

        // - Tricount
        modelBuilder
            .Entity<Tricount>()
            .HasData(
                new Tricount
                {
                    Id = 1,
                    Title = "Gers 2022",
                    Description = null,
                    CreatedAt = new DateTime(2024, 10, 10, 18, 42, 24).ToUniversalTime(),
                    CreatorId = 1,
                },
                new Tricount
                {
                    Id = 2,
                    Title = "Resto badminton",
                    Description = null,
                    CreatedAt = new DateTime(2024, 10, 10, 19, 25, 10).ToUniversalTime(),
                    CreatorId = 1,
                },
                new Tricount
                {
                    Id = 4,
                    Title = "Vacances",
                    Description = "A la mer du nord",
                    CreatedAt = new DateTime(2024, 10, 10, 19, 31, 9).ToUniversalTime(),
                    CreatorId = 1,
                }
            );

        // - Participation
        modelBuilder
            .Entity<Participation>()
            .HasData(
                new Participation { TricountId = 1, UserId = 1 },
                new Participation { TricountId = 2, UserId = 1 },
                new Participation { TricountId = 4, UserId = 1 },
                new Participation { TricountId = 2, UserId = 2 },
                new Participation { TricountId = 4, UserId = 2 },
                new Participation { TricountId = 4, UserId = 3 },
                new Participation { TricountId = 4, UserId = 4 }
            );

        // - Operation
        modelBuilder
            .Entity<Operation>()
            .HasData(
                new Operation
                {
                    Id = 1,
                    Title = "Colruyt",
                    TricountId = 4,
                    Amount = 100.00m,
                    OperationDate = new DateOnly(2024, 10, 13),
                    InitiatorId = 2,
                    CreatedAt = new DateTime(2024, 10, 13, 19, 9, 18).ToUniversalTime(),
                },
                new Operation
                {
                    Id = 2,
                    Title = "Plein essence",
                    TricountId = 4,
                    Amount = 75.00m,
                    OperationDate = new DateOnly(2024, 10, 13),
                    InitiatorId = 1,
                    CreatedAt = new DateTime(2024, 10, 13, 20, 10, 41).ToUniversalTime(),
                },
                new Operation
                {
                    Id = 3,
                    Title = "Grosses courses LIDL",
                    TricountId = 4,
                    Amount = 212.47m,
                    OperationDate = new DateOnly(2024, 10, 13),
                    InitiatorId = 3,
                    CreatedAt = new DateTime(2024, 10, 13, 21, 23, 49).ToUniversalTime(),
                },
                new Operation
                {
                    Id = 4,
                    Title = "Apéros",
                    TricountId = 4,
                    Amount = 31.90m,
                    OperationDate = new DateOnly(2024, 10, 13),
                    InitiatorId = 1,
                    CreatedAt = new DateTime(2024, 10, 13, 23, 51, 20).ToUniversalTime(),
                },
                new Operation
                {
                    Id = 5,
                    Title = "Boucherie",
                    TricountId = 4,
                    Amount = 25.50m,
                    OperationDate = new DateOnly(2024, 10, 26),
                    InitiatorId = 2,
                    CreatedAt = new DateTime(2024, 10, 26, 9, 59, 56).ToUniversalTime(),
                },
                new Operation
                {
                    Id = 6,
                    Title = "Loterie",
                    TricountId = 4,
                    Amount = 35.00m,
                    OperationDate = new DateOnly(2024, 10, 26),
                    InitiatorId = 1,
                    CreatedAt = new DateTime(2024, 10, 26, 10, 2, 24).ToUniversalTime(),
                }
            );

        // - Repartition
        modelBuilder
            .Entity<Repartition>()
            .HasData(
                new Repartition
                {
                    OperationId = 1,
                    UserId = 1,
                    Weight = 1,
                },
                new Repartition
                {
                    OperationId = 1,
                    UserId = 2,
                    Weight = 1,
                },
                new Repartition
                {
                    OperationId = 2,
                    UserId = 1,
                    Weight = 1,
                },
                new Repartition
                {
                    OperationId = 2,
                    UserId = 2,
                    Weight = 1,
                },
                new Repartition
                {
                    OperationId = 3,
                    UserId = 1,
                    Weight = 2,
                },
                new Repartition
                {
                    OperationId = 3,
                    UserId = 2,
                    Weight = 1,
                },
                new Repartition
                {
                    OperationId = 3,
                    UserId = 3,
                    Weight = 1,
                },
                new Repartition
                {
                    OperationId = 4,
                    UserId = 1,
                    Weight = 1,
                },
                new Repartition
                {
                    OperationId = 4,
                    UserId = 2,
                    Weight = 2,
                },
                new Repartition
                {
                    OperationId = 4,
                    UserId = 3,
                    Weight = 3,
                },
                new Repartition
                {
                    OperationId = 5,
                    UserId = 1,
                    Weight = 2,
                },
                new Repartition
                {
                    OperationId = 5,
                    UserId = 2,
                    Weight = 1,
                },
                new Repartition
                {
                    OperationId = 5,
                    UserId = 3,
                    Weight = 1,
                },
                new Repartition
                {
                    OperationId = 6,
                    UserId = 1,
                    Weight = 1,
                },
                new Repartition
                {
                    OperationId = 6,
                    UserId = 3,
                    Weight = 1,
                }
            );
    }
}
