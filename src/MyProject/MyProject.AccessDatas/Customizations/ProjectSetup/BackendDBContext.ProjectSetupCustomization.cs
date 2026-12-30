using Microsoft.EntityFrameworkCore;
using MyProject.AccessDatas.Models;

namespace MyProject.AccessDatas;

public partial class BackendDBContext
{
    public virtual DbSet<ProjectSetup> ProjectSetup { get; set; }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ProjectSetup>(entity =>
        {
            entity.HasIndex(x => new { x.Env, x.Name }).IsUnique().HasFilter("\"IsDeleted\" = 0");
        });
    }
}
