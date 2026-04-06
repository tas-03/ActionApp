using ActionApp.Entities;
using Microsoft.EntityFrameworkCore;
using System.Windows.Input;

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
        modelBuilder.Entity<ActionsOwned>(a =>
        {
            a.ToTable("ActionsOwned");
            a.HasKey(a => a.Id);
            a.Property(a => a.Id).ValueGeneratedOnAdd();
            a.HasOne(a => a.ActionEntity).WithMany().HasForeignKey(a => a.ActionsId);
        });
        modelBuilder.Entity<Wallet>(a =>
        {
            a.ToTable("Wallet");
            a.HasKey(a => a.Id);
            a.Property(a => a.Id).ValueGeneratedOnAdd();
            
        });
    }

    public DbSet<ActionEntity> Actions { get; set; } = null!;
    public DbSet<ActionsInSale> ActionsInSale { get; set; } = null!;
    public DbSet<ActionsOwned> ActionsOwned { get; set; } = null!;
    public DbSet<Wallet> Wallet {  get; set; } = null!;


}
