using LeaveTracker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LeaveTracker.Api.Data
{
    public class LeaveTrackerContext : DbContext
    {
        public LeaveTrackerContext(DbContextOptions<LeaveTrackerContext> options)
            : base(options)
        {
        }

        public DbSet<AppUser> AppUsers => Set<AppUser>();
        public DbSet<LeaveBalance> LeaveBalances => Set<LeaveBalance>();
        public DbSet<LeaveUtilizationRequest> LeaveUtilizationRequests => Set<LeaveUtilizationRequest>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<LeaveBalance>(entity =>
            {
                entity.HasNoKey();
                entity.ToView("vw_LeaveUtilizationBalance");

                entity.Property(e => e.ApprovedLeaveID).HasColumnName("ApprovedLeaveID");
                entity.Property(e => e.EmployeeCode).HasColumnName("EmployeeID");
                entity.Property(e => e.LeaveType).HasColumnName("LeaveType");
                entity.Property(e => e.LeaveYear).HasColumnName("LeaveYear");
                entity.Property(e => e.Entitlement).HasColumnName("Entitlement");
                entity.Property(e => e.CycleStartDate).HasColumnName("CycleStartDate");
                entity.Property(e => e.CycleEndDate).HasColumnName("CycleEndDate");
                entity.Property(e => e.TakenDays).HasColumnName("TakenDays");
                entity.Property(e => e.PendingDays).HasColumnName("PendingDays");
                entity.Property(e => e.RemainingDays).HasColumnName("RemainingDays");
                entity.Property(e => e.AvailableToRequest).HasColumnName("AvailableToRequest");
            });

            modelBuilder.Entity<AppUser>(entity =>
            {
                entity.HasKey(e => e.AppUserID);
                entity.ToTable("AppUser");

                entity.Property(e => e.AppUserID).HasColumnName("AppUserID");
                entity.Property(e => e.Username).HasColumnName("Username");
                entity.Property(e => e.PasswordHash).HasColumnName("PasswordHash");
                entity.Property(e => e.EmployeeCode).HasColumnName("EmployeeCode");
                entity.Property(e => e.FullName).HasColumnName("FullName");
                entity.Property(e => e.RoleName).HasColumnName("RoleName");
                entity.Property(e => e.SupervisorEmployeeCode).HasColumnName("SupervisorEmployeeCode");
                entity.Property(e => e.SectionName).HasColumnName("SectionName");
                entity.Property(e => e.IsActive).HasColumnName("IsActive");
            });

            modelBuilder.Entity<LeaveUtilizationRequest>(entity =>
            {
                entity.HasKey(e => e.UtilizationRequestID);
                entity.ToTable("LeaveUtilizationRequest");

                entity.Property(e => e.UtilizationRequestID).HasColumnName("UtilizationRequestID");
                entity.Property(e => e.EmployeeCode).HasColumnName("EmployeeID");
                entity.Property(e => e.LeaveType).HasColumnName("LeaveType");
                entity.Property(e => e.LeaveYear).HasColumnName("LeaveYear");
                entity.Property(e => e.StartDate).HasColumnName("StartDate");
                entity.Property(e => e.EndDate).HasColumnName("EndDate");
                entity.Property(e => e.DaysRequested).HasColumnName("DaysRequested");
                entity.Property(e => e.Reason).HasColumnName("Reason");
                entity.Property(e => e.Status).HasColumnName("Status");
                entity.Property(e => e.RequestDate).HasColumnName("RequestDate");
            });
        }
    }
}
