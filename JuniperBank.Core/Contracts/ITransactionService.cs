using JuniperBank.Core.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace JuniperBank.Core.Contracts
{
    public interface ITransactionService
    {
        Task<Transaction> CreateTransactionAsync(BankCard sender, BankCard receiver, double amount, string? description);

        Task<IEnumerable<Transaction>> GetTransactionsByCardIdAsync(Guid cardId);

        Task<IEnumerable<Transaction>> GetTransactionsBySenderIdAsync(Guid userId);

        Task<IEnumerable<Transaction>> GetTransactionsByReceiverIdAsync(Guid userId);
    }
}
