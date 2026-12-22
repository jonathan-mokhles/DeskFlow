using DeskFlow.Core.Domain.Entity;
using DeskFlow.Core.Domain.IdentityEntity;
using DeskFlow.Core.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;


namespace DeskFlow.Infrastructure.DbContext
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
                    : base(options)
        {
        }

        // DbSets
        public DbSet<Department> Departments { get; set; }
        public DbSet<SupportGroup> SupportGroups { get; set; }
        public DbSet<SupportGroupMember> SupportGroupMembers { get; set; }
        public DbSet<Category> Categories { get; set;}
        public DbSet<ServiceCatalogItem> ServiceCatalogItems { get; set; }
        public DbSet<Ticket> Tickets { get; set; }
        public DbSet<TicketComment> TicketComments { get; set; }
        public DbSet<TicketAttachment> TicketAttachments { get; set; }
        public DbSet<TicketAuditLog> TicketAuditLog { get; set; }
        public DbSet<SystemAuditLog> SystemAuditLogs { get; set; }
        public DbSet<SLASetting> SLASettings { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<SupportGroupMember>()
                .HasKey(member => new { member.UserId, member.SupportGroupId });

            modelBuilder.Entity<SupportGroupMember>()
                .HasOne(member => member.User)
                .WithMany()
                .HasForeignKey(member => member.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<SupportGroupMember>()
                .HasOne(member => member.SupportGroup)
                .WithMany(group => group.Members)
                .HasForeignKey(member => member.SupportGroupId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Category>()
                .HasOne(category => category.DefaultSupportGroup)
                .WithMany(group => group.Categories)
                .HasForeignKey(category => category.DefaultSupportGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(ticket => ticket.SupportGroup)
                .WithMany(group => group.Tickets)
                .HasForeignKey(ticket => ticket.SupportGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ServiceCatalogItem>()
                .HasOne(item => item.Category)
                .WithMany()
                .HasForeignKey(item => item.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ServiceCatalogItem>()
                .HasOne(item => item.SupportGroup)
                .WithMany()
                .HasForeignKey(item => item.SupportGroupId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ServiceCatalogItem>()
                .HasOne(item => item.Approver)
                .WithMany()
                .HasForeignKey(item => item.ApproverUserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(ticket => ticket.ServiceCatalogItem)
                .WithMany(item => item.Tickets)
                .HasForeignKey(ticket => ticket.ServiceCatalogItemId)
                .OnDelete(DeleteBehavior.Restrict);

            // Ticket relationships
            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.ReportedBy)
                .WithMany()
                .HasForeignKey(t => t.ReportedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.AssignedTo)
                .WithMany()
                .HasForeignKey(t => t.AssignedToId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Ticket>()
                .HasOne(t => t.LastModifiedBy)
                .WithMany()
                .HasForeignKey(t => t.LastModifiedById)
                .OnDelete(DeleteBehavior.Restrict);

            // TicketAttachment relationships
            modelBuilder.Entity<TicketAttachment>()
                .HasOne(a => a.UploadedBy)
                .WithMany()
                .HasForeignKey(a => a.UploadedById)
                .OnDelete(DeleteBehavior.Restrict);

            // TicketComment relationships
            modelBuilder.Entity<TicketComment>()
                .HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            // TicketStatusHistory relationships
            modelBuilder.Entity<TicketAuditLog>()
                .HasOne(s => s.ChangedBy)
                .WithMany()
                .HasForeignKey(s => s.ChangedById)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<SystemAuditLog>()
                .HasOne(log => log.PerformedBy)
                .WithMany()
                .HasForeignKey(log => log.PerformedById)
                .OnDelete(DeleteBehavior.Restrict);

            //  Relationship: Users belonging to a Department (Members)
            modelBuilder.Entity<ApplicationUser>()
                .HasOne(u => u.Department)
                .WithMany() // Or .WithMany(d => d.Employees) if you add a collection
                .HasForeignKey(u => u.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relationship: A User managing a Department
            modelBuilder.Entity<Department>()
                .HasOne(d => d.Manager)
                .WithMany()
                .HasForeignKey(d => d.ManagerId)
                .OnDelete(DeleteBehavior.Restrict);

            SupportGroupSeed(modelBuilder);
            CategorySeed(modelBuilder);
            SLASettingSeed(modelBuilder);
            DepartmentSeed(modelBuilder);
            RolesSeed(modelBuilder);
        }

        


        private void DepartmentSeed(ModelBuilder builder)
        {
            builder.Entity<Department>().HasData(
                new Department
                {
                    Id = 1,
                    Name = "IT Support",
                    ManagerId = null 

                },
                new Department
                {
                    Id = 2,
                    Name = "Human Resources",
                    ManagerId = null
                },
                new Department
                {
                    Id = 3,
                    Name = "Finance",
                    ManagerId = null
                },
                new Department
                {
                    Id = 4,
                    Name = "Facilities",
                    ManagerId = null
                }
            );
        }
        private void SLASettingSeed(ModelBuilder builder)
        {
            builder.Entity<SLASetting>().HasData(
                // 
                new SLASetting
                {
                    Id = 1,
                    Priority = TicketPriority.Low,
                    ResponseTimeMinutes = 1440, // 24 hours
                    ResolutionTimeMinutes = 2400 // 5 working days
                },

                //  Medium Priority
                new SLASetting
                {
                    Id = 2,
                    Priority = TicketPriority.Medium,
                    ResponseTimeMinutes = 480, // 8 hours
                    ResolutionTimeMinutes = 960 // 2 working days
                },

                // High Priority
                new SLASetting
                {
                    Id = 3,
                    Priority = TicketPriority.High,
                    ResponseTimeMinutes = 120, // 2 hours
                    ResolutionTimeMinutes = 480 // 8 hours
                },

                // Critical Priority
                new SLASetting
                {
                    Id = 4,
                    Priority = TicketPriority.Critical,
                    ResponseTimeMinutes = 30, // 30 minutes
                    ResolutionTimeMinutes = 240 // 4 hours
                }
            );
        }
        private void SupportGroupSeed(ModelBuilder builder)
        {
            builder.Entity<SupportGroup>().HasData(
                new SupportGroup { Id = 1, Name = "Service Desk", Description = "First-line support and general IT requests", IsActive = true },
                new SupportGroup { Id = 2, Name = "Network", Description = "Network, connectivity, and VPN support", IsActive = true },
                new SupportGroup { Id = 3, Name = "Application Support", Description = "Business application, software, and account support", IsActive = true },
                new SupportGroup { Id = 4, Name = "Facilities Support", Description = "Office maintenance and physical access support", IsActive = true }
            );
        }

        private void CategorySeed(ModelBuilder builder)
        {
            builder.Entity<Category>().HasData(
                new Category { Id = 1, Name = "Hardware", Description = "Computer, laptop, printer, and other hardware issues", DefaultSupportGroupId = 1 },
                new Category { Id = 2, Name = "Software", Description = "Application installation, licensing, and software issues", DefaultSupportGroupId = 3 },
                new Category { Id = 3, Name = "Network", Description = "Internet connectivity, VPN, and network access issues", DefaultSupportGroupId = 2 },
                new Category { Id = 4, Name = "Email & Communication", Description = "Email, Teams, Slack, and communication tool issues", DefaultSupportGroupId = 3 },
                new Category { Id = 5, Name = "Account & Access", Description = "Password resets, account creation, and permission requests", DefaultSupportGroupId = 1 },
                new Category { Id = 6, Name = "Payroll", Description = "Salary, benefits, and payroll related issues", DefaultSupportGroupId = 3 },
                new Category { Id = 7, Name = "Leave & Attendance", Description = "Leave requests, attendance tracking, and time-off issues", DefaultSupportGroupId = 3 },
                new Category { Id = 10, Name = "Payment Processing", Description = "Incidents related to failed, delayed, or incorrect financial transactions.", DefaultSupportGroupId = 3 },
                new Category { Id = 11, Name = "Invoice & Billing", Description = "Problems generating, viewing, or processing invoices and billing records.", DefaultSupportGroupId = 3 },
                new Category { Id = 13, Name = "Office Maintenance", Description = "Building maintenance, repairs, and cleaning", DefaultSupportGroupId = 4 },
                new Category { Id = 15, Name = "Security & Access", Description = "Building access, key cards, and security issues", DefaultSupportGroupId = 4 }
            );
        }
        private void RolesSeed(ModelBuilder builder)
        {
            builder.Entity<IdentityRole>().HasData(
                new IdentityRole
                {
                    Id = "1",
                    Name = "Admin",
                    NormalizedName = "ADMIN",
                    ConcurrencyStamp = "a1b2c3d4-e5f6-7890-abcd-1234567890ab"
                },
                new IdentityRole
                {
                    Id = "3",
                    Name = "Agent",
                    NormalizedName = "AGENT",
                    ConcurrencyStamp = "c3d4e5f6-a7b8-9012-cdef-3456789012cd"
                },
                new IdentityRole
                {
                    Id = "4",
                    Name = "User",
                    NormalizedName = "USER",
                    ConcurrencyStamp = "d4e5f6a7-b8c9-0123-def0-4567890123de"
                }
);

        }
    }
}
