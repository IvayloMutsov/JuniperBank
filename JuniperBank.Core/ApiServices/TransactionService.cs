using JuniperBank.Core.Contracts;
using JuniperBank.Core.Dtos;
using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.EntityFrameworkCore;

namespace JuniperBank.Core.ApiServices
{
    public class TransactionService : ITransactionService
    {
        private readonly IBankDbContext _context;

        public TransactionService(IBankDbContext context)
        {
            _context = context;
        }

        public async Task<Transaction> CreateTransactionAsync(BankCard sender, BankCard receiver, double amount, string? description)
        {
            double senderBalance = sender.Balance;
            double receiverBalance = receiver.Balance;

            if (senderBalance < amount)
            {
                throw new InvalidOperationException("Insufficient funds for the transaction.");
            }

            Transaction transaction = new Transaction
            {
                Amount = amount,
                Description = description,
                Sender = sender,
                Receiver = receiver,
            };

            sender.Balance -= amount;
            receiver.Balance += amount;
            if (sender.Balance == senderBalance - amount && receiver.Balance == receiverBalance + amount)
            {
                transaction.IsSuccessful = true;
                await _context.Transactions.AddAsync(transaction);
                await _context.SaveChangesAsync();
            }

            return transaction;
        }

        public async Task<IEnumerable<Transaction>> GetTransactionsByCardIdAsync(Guid cardId)
        {
            var transactions = await _context.Transactions
                .Where(t => t.Sender.Id == cardId || t.Receiver.Id == cardId)
                .ToListAsync();
            return transactions;
        }

        public async Task<IEnumerable<Transaction>> GetTransactionsByReceiverIdAsync(Guid userId)
        {
            var transactions = await _context.Transactions
                .Where(t => t.Receiver.UserId == userId)
                .ToListAsync();
            return transactions;
        }

        public async Task<IEnumerable<Transaction>> GetTransactionsBySenderIdAsync(Guid userId)
        {
            var transactions = await _context.Transactions
                .Where(t => t.Sender.UserId == userId)
                .ToListAsync();
            return transactions;
        }
    }
}
