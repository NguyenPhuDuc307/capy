using capy_api.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace capy_api.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<capy_api.Models.Product> Product { get; set; } = default!;

    public DbSet<capy_api.Models.Customer> Customer { get; set; } = default!;

    // Define DbSets for your entities here
    // public DbSet<YourEntity> YourEntities { get; set; }
}