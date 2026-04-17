using JAGOM.Core.Entities;
using JAGOM.Core.Enums;
using Microsoft.EntityFrameworkCore;
using System;

namespace JAGOM.Infrastructure.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users { get; set; }
        public DbSet<Branch> Branches { get; set; }
        public DbSet<Member> Members { get; set; }
        public DbSet<Attendance> Attendances { get; set; }
        public DbSet<UsherSubmission> UsherSubmissions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // User configuration
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Email)
                .IsUnique();

            modelBuilder.Entity<User>()
                .Property(u => u.Role)
                .HasConversion<int>();

            // Branch configuration
            modelBuilder.Entity<Branch>()
                .HasIndex(b => b.Name)
                .IsUnique();

            // Member configuration
            modelBuilder.Entity<Member>()
                .HasOne(m => m.Branch)
                .WithMany(b => b.Members)
                .HasForeignKey(m => m.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Member>()
                .HasOne(m => m.Registrar)
                .WithMany(u => u.RegisteredMembers)
                .HasForeignKey(m => m.RegisteredBy)
                .OnDelete(DeleteBehavior.Restrict);

            // Attendance configuration
            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.Member)
                .WithMany(m => m.Attendances)
                .HasForeignKey(a => a.MemberId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.Branch)
                .WithMany(b => b.Attendances)
                .HasForeignKey(a => a.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Attendance>()
                .HasOne(a => a.Marker)
                .WithMany(u => u.MarkedAttendances)
                .HasForeignKey(a => a.MarkedBy)
                .OnDelete(DeleteBehavior.Restrict);

            // UsherSubmission configuration
            modelBuilder.Entity<UsherSubmission>()
                .Property(u => u.Status)
                .HasConversion<int>();

            // Fix: Configure User <-> UsherSubmission relationships
            // This tells EF Core which foreign key belongs to which navigation property
            modelBuilder.Entity<UsherSubmission>()
                .HasOne(u => u.Submitter)
                .WithMany(u => u.SubmittedUshers)
                .HasForeignKey(u => u.SubmittedBy)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UsherSubmission>()
                .HasOne(u => u.Approver)
                .WithMany(u => u.ApprovedUshers)
                .HasForeignKey(u => u.ApprovedBy)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<UsherSubmission>()
                .HasOne(u => u.Branch)
                .WithMany(b => b.UsherSubmissions)
                .HasForeignKey(u => u.BranchId)
                .OnDelete(DeleteBehavior.Restrict);

            // Seed default branches
            modelBuilder.Entity<Branch>().HasData(
                new Branch { Id = 1, Name = "Opebi", CreatedAt = DateTime.UtcNow },
                new Branch { Id = 2, Name = "Ikorodu", CreatedAt = DateTime.UtcNow },
                new Branch { Id = 3, Name = "Otuyelu", CreatedAt = DateTime.UtcNow },
                new Branch { Id = 4, Name = "Likosi", CreatedAt = DateTime.UtcNow }
            );

            // Seed default users (passwords are "admin123" hashed with BCrypt)
            // Note: These are placeholder hashes. You'll need to replace with actual BCrypt hashes.
            modelBuilder.Entity<User>().HasData(
                new User
                {
                    Id = 1,
                    Name = "Super Admin",
                    Email = "superadmin@jagom.com",
                    PasswordHash = "$2a$11$KjXc5T8X9X9X9X9X9X9X9O9X9X9X9X9X9X9X9X9X9X9X9X9X9",
                    Role = UserRole.SuperAdmin,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    Id = 2,
                    Name = "John Admin",
                    Email = "admin@jagom.com",
                    PasswordHash = "$2a$11$KjXc5T8X9X9X9X9X9X9X9O9X9X9X9X9X9X9X9X9X9X9X9X9X9",
                    Role = UserRole.Admin,
                    BranchId = 1,
                    CreatedAt = DateTime.UtcNow
                },
                new User
                {
                    Id = 3,
                    Name = "Sarah User",
                    Email = "user@jagom.com",
                    PasswordHash = "$2a$11$KjXc5T8X9X9X9X9X9X9X9O9X9X9X9X9X9X9X9X9X9X9X9X9X9",
                    Role = UserRole.User,
                    BranchId = 1,
                    CreatedAt = DateTime.UtcNow
                }
            );
        }
    }
}