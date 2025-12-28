using Microsoft.EntityFrameworkCore;
using sandbox_code.Models;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {


    }
    public DbSet<Test> tests {  get; set; }



}