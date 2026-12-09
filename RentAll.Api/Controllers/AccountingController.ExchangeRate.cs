using RentAll.Api.Dtos.Accounting.Invoices;

namespace RentAll.Api.Controllers
{
    public partial class AccountingController
    {
        #region Get
        [HttpGet("exchange-rate/{currencyCode}")]
        public async Task<IActionResult> GetExchangeRateToUsd(string currencyCode)
        {
            try
            {
                var quote = await _exchangeRateService.GetRateToUsdAsync(currencyCode);
                return Ok(new ExchangeRateResponseDto(quote));
            }
            catch (InvalidOperationException ex)
            {
                LogApplicationError(ex, "ExchangeRate");
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                return ServerErrorFromException(ex, "ExchangeRate", "An error occurred while retrieving the exchange rate");
            }
        }
        #endregion
    }
}
