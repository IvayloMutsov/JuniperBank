namespace JuniperBank.MVC.Models
{
    public class BankCardViewModel
    {
        public string Iban { get; set; }
        public string CardNumber { get; set; }
        public string CardHolderName { get; set; }
        public string ExpirationDate { get; set; }
        public short Cvv { get; set; }
        public double Balance { get; set; }
    }
}
