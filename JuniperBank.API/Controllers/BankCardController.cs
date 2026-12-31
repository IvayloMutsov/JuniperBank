using JuniperBank.Core.Contracts;
using JuniperBank.Core.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace JuniperBank.API.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class BankCardController : ControllerBase
    {
        private readonly IBankCardService _bankCardService;
        private readonly UserManager<BankUser> _userManager;

        public BankCardController(IBankCardService bankCardService, UserManager<BankUser> userManager)
        {
            _bankCardService = bankCardService;
            _userManager = userManager;
        }

        [HttpDelete("{id}")]
        [Authorize(Roles = "Admin, BankTeller")]
        public async Task<IActionResult> DeleteBankCard(Guid id)
        {
            var bankCard = await _bankCardService.GetCardByIdAsync(id);
            if (bankCard == null)
            {
                return NotFound();
            }

            await _bankCardService.DeleteCardAsync(bankCard.Id);
            return NoContent();
        }

        [HttpGet("my-cards")]
        [Authorize]
        public async Task<IActionResult> GetAllBankCards()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }
            var bankCards = await _bankCardService.GetCardsByUserIdAsync(user.Id);
            if (bankCards.Count() <= 0)
            {
                return NoContent();
            }
            return Ok(bankCards);
        }

        [HttpGet("{id}")]
        [Authorize]
        public async Task<IActionResult> GetBankCard(Guid id)
        {
            var bankCard = await _bankCardService.GetCardByIdAsync(id);
            if (bankCard == null)
            {
                return NotFound();
            }
            return Ok(bankCard);
        }

        [HttpPost("create-card")]
        [Authorize(Roles = "Admin, BankTeller")]
        public async Task<IActionResult> CreateBankCard([FromBody] BankCard createBankCardDto)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Unauthorized();
            }

            var bankCard = await _bankCardService.CreateCardAsync(user.Id);
            return Created();
        }
    }
}
