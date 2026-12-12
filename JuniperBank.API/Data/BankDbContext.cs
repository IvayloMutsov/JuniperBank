using JuniperBank.Core.Contracts;
using JuniperBank.Core.Dtos;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace JuniperBank.API.Data
{
    public class BankDbContext : IdentityDbContext<BankUser, IdentityRole<Guid>, Guid>, IBankDbContext
    {
        public BankDbContext(DbContextOptions<BankDbContext> options) : base(options)
        {
        }

        public DbSet<BankUser> BankUsers { get; set; }

        public DbSet<BankCard> BankCards { get; set; }

        public DbSet<Transaction> Transactions { get; set; }

        public override Task<int> SaveChangesAsync(CancellationToken cancellationToken)
        {
            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
