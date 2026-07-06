using LeaveTracker.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LeaveTracker.Api.Data
{
    public class SageContext : DbContext
    {
        public SageContext(DbContextOptions<SageContext> options)
            : base(options)
        {
        }

        public DbSet<EmployeeSupervisor> EmployeeSupervisors => Set<EmployeeSupervisor>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<EmployeeSupervisor>(entity =>
            {
                entity.HasNoKey();
                entity.ToView("vw_EmployeeSupervisor", "dbo");

                entity.Property(e => e.EmployeeID).HasColumnName("EmployeeID");
                entity.Property(e => e.EmployeeCode).HasColumnName("EmployeeCode");
                entity.Property(e => e.EmployeeName).HasColumnName("EmployeeName");
                entity.Property(e => e.ReportToEmployeeID).HasColumnName("ReportToEmployeeID");
                entity.Property(e => e.SupervisorEmployeeCode).HasColumnName("SupervisorEmployeeCode");
                entity.Property(e => e.SupervisorName).HasColumnName("SupervisorName");
                entity.Property(e => e.EmployeeEmail).HasColumnName("EmployeeEmail");
                entity.Property(e => e.SupervisorEmail).HasColumnName("SupervisorEmail");
            });
        }
    }
}