using Blazor_Ecommerce_WebAPI.Helper;
using Microsoft.AspNetCore.Mvc;

namespace Blazor_Ecommerce_WebAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class CurrencyController : ControllerBase
    {
        private readonly ExchangeRateService _exchangeRates;

        public CurrencyController(ExchangeRateService exchangeRates)
        {
            _exchangeRates = exchangeRates;
        }

        /// <summary>Today's exchange rates from the base currency to every supported currency</summary>
        [HttpGet("rates")]
        public async Task<IActionResult> GetRates()
        {
            return Ok(await _exchangeRates.GetRates());
        }
    }
}
