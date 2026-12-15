using JuniperBank.Core.Dtos;
using System;
using System.Collections.Generic;
using System.Text;

namespace JuniperBank.Core.Contracts
{
    public interface IBankCardService
    {
        Task UpdateCrdDetailsAsync(Guid cardId, string cardHolderName, DateOnly expirationDate, short cvv);

        Task<BankCard> GetCardByIdAsync(Guid cardId);

        Task<IEnumerable<BankCard>> GetCardsByUserIdAsync(Guid userId);

        Task DeleteCardAsync(Guid cardId);

        Task<string> GenerateCardNumberAsync();

        Task<string> GenerateIbanAsync();

        Task<short> GenerateCvvAsync();
    }
}
