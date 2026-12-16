using MessMate.DAL.Model;
using Microsoft.EntityFrameworkCore;

namespace MessMate.DAL.EF;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; } = null!;

    public DbSet<OtpVerification> OtpVerifications { get; set; } = null!;

    public DbSet<Mess> Messes { get; set; } = null!;

    public DbSet<MessInvitation> MessInvitations { get; set; } = null!;

    public DbSet<MealEntry> MealEntries { get; set; } = null!;

    public DbSet<MealOffRequest> MealOffRequests { get; set; } = null!;

    public DbSet<BazarExpense> BazarExpenses { get; set; } = null!;

    public DbSet<MemberDeposit> MemberDeposits { get; set; } = null!;

    public DbSet<FixedUtilityBill> FixedUtilityBills { get; set; } = null!;

    public DbSet<MonthlyStatement> MonthlyStatements { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Login is by username or email, so both must be unique.
        modelBuilder.Entity<User>().HasIndex(u => u.Username).IsUnique();
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<User>().Property(u => u.IsEmailVerified).HasDefaultValue(false);
        // The Mess navigation is named here so Include loads this FK and EF makes no shadow MessId1.
        modelBuilder.Entity<User>()
            .HasOne(u => u.Mess)
            .WithMany()
            .HasForeignKey(u => u.MessId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Mess>().Property(m => m.Currency).HasDefaultValue("BDT");
        // Mess.ManagerId and User.MessId point at each other, so both sides must be Restrict.
        modelBuilder.Entity<Mess>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(m => m.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<OtpVerification>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(o => o.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MessInvitation>().HasIndex(i => i.InviteToken).IsUnique();
        // Named navigation, same reason as User.Mess: Include needs it and no shadow FK should appear.
        modelBuilder.Entity<MessInvitation>()
            .HasOne(i => i.Mess)
            .WithMany()
            .HasForeignKey(i => i.MessId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MessInvitation>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(i => i.InvitedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MessInvitation>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(i => i.InvitedUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Meal counts allow halves, so pin the same precision instead of letting SQL Server truncate.
        modelBuilder.Entity<MealEntry>().Property(e => e.Breakfast).HasPrecision(18, 2);
        modelBuilder.Entity<MealEntry>().Property(e => e.Lunch).HasPrecision(18, 2);
        modelBuilder.Entity<MealEntry>().Property(e => e.Dinner).HasPrecision(18, 2);
        modelBuilder.Entity<MealEntry>().Property(e => e.TotalMeals).HasPrecision(18, 2);
        modelBuilder.Entity<MealEntry>()
            .HasOne<Mess>()
            .WithMany()
            .HasForeignKey(e => e.MessId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MealEntry>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MealOffRequest>()
            .HasOne<Mess>()
            .WithMany()
            .HasForeignKey(r => r.MessId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MealOffRequest>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MealOffRequest>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(r => r.ReviewedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<BazarExpense>().Property(b => b.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<BazarExpense>()
            .HasOne<Mess>()
            .WithMany()
            .HasForeignKey(b => b.MessId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BazarExpense>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(b => b.BuyerUserId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<BazarExpense>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(b => b.ApprovedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<MemberDeposit>().Property(d => d.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<MemberDeposit>()
            .HasOne<Mess>()
            .WithMany()
            .HasForeignKey(d => d.MessId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MemberDeposit>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(d => d.UserId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MemberDeposit>()
            .HasOne<BazarExpense>()
            .WithMany()
            .HasForeignKey(d => d.RelatedBazarExpenseId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MemberDeposit>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(d => d.ApprovedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<FixedUtilityBill>().Property(b => b.Amount).HasPrecision(18, 2);
        modelBuilder.Entity<FixedUtilityBill>()
            .HasOne<Mess>()
            .WithMany()
            .HasForeignKey(b => b.MessId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<FixedUtilityBill>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(b => b.AddedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Every value on the statement is money except the meal count, so keep one precision.
        modelBuilder.Entity<MonthlyStatement>().Property(s => s.TotalMeals).HasPrecision(18, 2);
        modelBuilder.Entity<MonthlyStatement>().Property(s => s.MealRate).HasPrecision(18, 2);
        modelBuilder.Entity<MonthlyStatement>().Property(s => s.MealCost).HasPrecision(18, 2);
        modelBuilder.Entity<MonthlyStatement>().Property(s => s.UtilityShare).HasPrecision(18, 2);
        modelBuilder.Entity<MonthlyStatement>().Property(s => s.TotalDeposit).HasPrecision(18, 2);
        modelBuilder.Entity<MonthlyStatement>().Property(s => s.FinalBalance).HasPrecision(18, 2);
        modelBuilder.Entity<MonthlyStatement>()
            .HasOne<Mess>()
            .WithMany()
            .HasForeignKey(s => s.MessId)
            .OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<MonthlyStatement>()
            .HasOne<User>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
