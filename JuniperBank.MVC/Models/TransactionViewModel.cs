using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace JuniperBank.MVC.Models
{
    public class TransactionViewModel
    {
        public double Amount { get; set; }
        public string? Description { get; set; }
        public string TransactionDate { get; set; }
        public string SenderName { get; set; }
        public string ReceiverName { get; set; }
        public bool IsSuccessful { get; set; }
    }
}
