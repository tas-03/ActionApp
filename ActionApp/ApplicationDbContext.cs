using ActionApp.Entities;
using Microsoft.EntityFrameworkCore;

namespace ActionApp;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ActionEntity>(a =>
        {
            a.ToTable("Actions");
            a.HasKey(a => a.Id);
        });
        modelBuilder.Entity<ActionsInSale>(a =>
        {
            a.ToTable("ActionsInSale");
            a.HasKey(a => a.Id);
            a.Property(a => a.Id).ValueGeneratedOnAdd();
            a.HasOne(a => a.ActionEntity).WithMany().HasForeignKey(a=> a.ActionsId);


        });
    }

    public DbSet<ActionEntity> Actions { get; set; } = null!;
    public DbSet<ActionsInSale> ActionsInSale { get; set; } = null!;
    
}
