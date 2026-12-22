using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace QuanLySuCoMayTinh.Data;
public class ErdV4DesignFactory : IDesignTimeDbContextFactory<ApplicationDbContext> {
 public ApplicationDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer("Server=localhost;Database=DESIGN_ONLY_NEVER_CONNECT;Integrated Security=True;TrustServerCertificate=True").Options);
}
