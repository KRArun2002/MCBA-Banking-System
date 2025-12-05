using Microsoft.EntityFrameworkCore;
using Assignment_2.Models;

namespace Assignment_2.Data
{
    public class McbaContext : DbContext
    {
        public McbaContext(DbContextOptions<McbaContext> options)
            : base(options)
        {
        }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Login> Logins { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<Payee> Payees { get; set; }
        public DbSet<BillPay> BillPays { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Customer Configuration
            modelBuilder.Entity<Customer>(entity =>
            {
                entity.ToTable("Customer");
                entity.HasKey(e => e.CustomerID);
                entity.Property(e => e.CustomerID).ValueGeneratedNever();
            });

            // Login Configuration
            modelBuilder.Entity<Login>(entity =>
            {
                entity.ToTable("Login");
                entity.HasKey(e => e.LoginID);
                entity.HasIndex(e => e.CustomerID).IsUnique();
                
                entity.HasOne(e => e.Customer)
                    .WithOne(c => c.Login)
                    .HasForeignKey<Login>(e => e.CustomerID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Account Configuration
            modelBuilder.Entity<Account>(entity =>
            {
                entity.ToTable("Account", t =>
                {
                    t.HasCheckConstraint("CHK_Account_AccountType", "AccountType IN ('C', 'S')");
                    t.HasCheckConstraint("CHK_Account_Balance", "Balance >= -200 AND Balance <= 1000000");
                });
                
                entity.HasKey(e => e.AccountNumber);
                entity.Property(e => e.AccountNumber).ValueGeneratedNever();

                entity.HasOne(e => e.Customer)
                    .WithMany(c => c.Accounts)
                    .HasForeignKey(e => e.CustomerID)
                    .OnDelete(DeleteBehavior.Cascade);
            });

            // Transaction Configuration
            modelBuilder.Entity<Transaction>(entity =>
            {
                entity.ToTable("Transaction", t =>
                {
                    t.HasCheckConstraint("CHK_Transaction_TransactionType", 
                        "TransactionType IN ('D', 'W', 'T', 'S', 'B')");
                    t.HasCheckConstraint("CHK_Transaction_Amount", "Amount > 0");
                });
                
                entity.HasKey(e => e.TransactionID);

                entity.HasOne(e => e.Account)
                    .WithMany(a => a.Transactions)
                    .HasForeignKey(e => e.AccountNumber)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.DestinationAccount)
                    .WithMany()
                    .HasForeignKey(e => e.DestinationAccountNumber)
                    .OnDelete(DeleteBehavior.NoAction);
            });

            // Payee Configuration
            modelBuilder.Entity<Payee>(entity =>
            {
                entity.ToTable("Payee");
                entity.HasKey(e => e.PayeeID);
            });

            // BillPay Configuration
            modelBuilder.Entity<BillPay>(entity =>
            {
                entity.ToTable("BillPay", t =>
                {
                    t.HasCheckConstraint("CHK_BillPay_Period", "Period IN ('O', 'M')");
                    t.HasCheckConstraint("CHK_BillPay_Amount", "Amount > 0");
                });
                
                entity.HasKey(e => e.BillPayID);

                entity.HasOne(e => e.Account)
                    .WithMany(a => a.BillPays)
                    .HasForeignKey(e => e.AccountNumber)
                    .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Payee)
                    .WithMany(p => p.BillPays)
                    .HasForeignKey(e => e.PayeeID)
                    .OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}