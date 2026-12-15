using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace JuniperBank.Core.Dtos
{
    public class Transaction : BaseEntity
    {
        [Required]
        public double Amount { get; set; }
        public string? Description { get; set; }
        public DateTime TransactionDate { get; set; } = DateTime.UtcNow;

        [Required]
        public BankCard Sender { get; set; }

        [Required]
        public BankCard Receiver { get; set; }

        [Required,DefaultValue(false)]
        public bool IsSuccessful { get; set; }
    }
}
