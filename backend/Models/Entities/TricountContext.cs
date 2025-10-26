using Microsoft.EntityFrameworkCore;

namespace Tricount.Models.Entities;

//DbContext : passerelle entre le code et la base de données
public class TricountContext : DbContext {
    public TricountContext(DbContextOptions<TricountContext> options) : base(options) { }

    //initialisation des tables
    public DbSet<User> Users => Set<User>();
    public DbSet<Tricount> Tricounts => Set<Tricount>();
    public DbSet<Participation> Participations => Set<Participation>();
    public DbSet<Operation> Operations => Set<Operation>();
    public DbSet<Repartition> Repartitions => Set<Repartition>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) {

        // configuration de la relation many to many entre User et Tricount passant par Participation
        modelBuilder.Entity<Participation>()
            .HasKey(p => new { p.TricountId, p.UserId }); // cle composite

        modelBuilder.Entity<Participation>()
            .HasOne(p => p.User)
            .WithMany(u => u.Participations)
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Participation>()
            .HasOne(p => p.Tricount)
            .WithMany(t => t.Participants)
            .HasForeignKey(p => p.TricountId)
            .OnDelete(DeleteBehavior.Cascade);


        // configuration de la relation many to many entre User et Operation
        modelBuilder.Entity<Repartition>()
            .HasKey(r => new { r.OperationId, r.UserId }); // cle composite

        modelBuilder.Entity<Repartition>()
            .HasOne(r => r.User)
            .WithMany(u => u.Repartitions)
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Repartition>()
            .HasOne(r => r.Operation)
            .WithMany(o => o.Repartitions)
            .HasForeignKey(r => r.OperationId)
            .OnDelete(DeleteBehavior.Cascade);


        // configuration de la relation one to many entre Operation et Initiateur
        modelBuilder.Entity<Operation>()
            .HasOne(o => o.Initiator)
            .WithMany(u => u.InitiatedOperations)
            .HasForeignKey(o => o.InitiatorId)
            .OnDelete(DeleteBehavior.Restrict);
        
        // configuration de la relation one to many entre Operation et tricount
         modelBuilder.Entity<Operation>()
            .HasOne(o => o.Tricount)
            .WithMany(t => t.Operations)
            .HasForeignKey(o => o.TricountId)
            .OnDelete(DeleteBehavior.Restrict); // evite de supprimer le tricount alors qu'elle possede des operations
    }
}