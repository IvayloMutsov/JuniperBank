using JuniperBank.Core.Dtos;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace JuniperBank.Core.Contracts
{
    public interface IBankDbContext
    {
        public DbSet<BankUser> BankUsers { get; set; }

        public DbSet<BankCard> BankCards { get; set; }

        public DbSet<Transaction> Transactions { get; set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
    }
}
