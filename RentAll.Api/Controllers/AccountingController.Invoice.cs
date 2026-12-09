using RentAll.Api.Dtos.Accounting.Invoices;

namespace RentAll.Api.Controllers
{
    public partial class AccountingController
    {
        #region Get

        [HttpPost("invoice/pre-billing/search")]
        public async Task<IActionResult> SearchPreBillingInvoices([FromBody] GetPreBillingInvoicesDto dto)
        {
            if (dto == null)
                return BadRequest("Pre-billing search criteria is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var invoices = await _accountingManager.GetPreBillingInvoicesAsync(CurrentOrganizationId, dto.ResolvedOfficeIds, dto.BillingMonth);
                var response = invoices.Select(invoice => new InvoiceResponseDto(invoice)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching pre-billing invoices");
                return ServerError("An error occurred while retrieving pre-billing invoices");
            }
        }

        [HttpPost("invoice/missing/search")]
        public async Task<IActionResult> SearchMissingInvoices([FromBody] GetMissingInvoicesDto dto)
        {
            if (dto == null)
                return BadRequest("Missing invoice search criteria is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var invoices = await _accountingManager.GetMissingInvoicesAsync(CurrentOrganizationId, dto.ResolvedOfficeIds, CurrentUser);
                var response = invoices.Select(invoice => new InvoiceResponseDto(invoice)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching missing invoices");
                return ServerError("An error occurred while retrieving missing invoices");
            }
        }

        [HttpPost("invoice/reservation/preview-all/search")]
        public async Task<IActionResult> SearchReservationInvoicePreviews([FromBody] GetReservationInvoicePreviewsDto dto)
        {
            if (dto == null)
                return BadRequest("Reservation invoice preview criteria is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var invoices = await _accountingManager.GetReservationInvoicePreviewsAsync(CurrentOrganizationId, dto.ReservationId, CurrentUser);
                var response = invoices.Select(invoice => new InvoiceResponseDto(invoice)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching reservation invoice previews for reservation {ReservationId}", dto.ReservationId);
                return ServerError("An error occurred while retrieving reservation invoice previews");
            }
        }

        [HttpPost("invoice/search")]
        public async Task<IActionResult> SearchInvoices([FromBody] GetInvoiceDto dto)
        {
            if (dto == null)
                return BadRequest("Invoice search criteria is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data");

            try
            {
                var criteria = dto.ToCriteria(CurrentOrganizationId);
                var invoices = await _accountingRepository.GetInvoicesAsync(criteria);
                var response = invoices.Select(i => new InvoiceResponseDto(i)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching invoices");
                return ServerError("An error occurred while retrieving invoices");
            }
        }

        [HttpGet("invoice/{invoiceId}")]
        public async Task<IActionResult> GetInvoiceById(Guid invoiceId)
        {
            if (invoiceId == Guid.Empty)
                return BadRequest("Invoice ID is required");

            try
            {
                var invoice = await _accountingRepository.GetInvoiceByIdAsync(invoiceId, CurrentOrganizationId);
                if (invoice == null)
                    return NotFound("Invoice not found");

                var response = new InvoiceResponseDto(invoice);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting invoice by ID: {InvoiceId}", invoiceId);
                return ServerError("An error occurred while retrieving the invoice");
            }
        }

        #endregion

        #region Post
        [HttpPost("invoice")]
        public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceDto dto)
        {
            if (dto == null)
                return BadRequest("Invoice data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid invoice data");

            var periodCheck = await RefuseIfAccountingPeriodClosedAsync(_accountingRepository, CurrentOrganizationId, dto.OfficeId, dto.AccountingPeriod, "create the invoice");
            if (periodCheck != null)
                return periodCheck;

            try
            {
                var invoice = dto.ToModel(CurrentUser);
                invoice.OrganizationId = CurrentOrganizationId;
                var conversionResult = await ConvertInvoiceToUsdAsync(invoice, dto.AmountsInUsd);
                if (conversionResult != null)
                    return conversionResult;

                var createdInvoice = await _accountingManager.CreateInvoiceAsync(invoice, CurrentUser);

                var response = new InvoiceResponseDto(createdInvoice);
                return Ok(response);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error creating invoice");
                return ServerError("An error occurred while creating the invoice");
            }
        }

        private async Task<IActionResult?> ConvertInvoiceToUsdAsync(Invoice invoice, bool amountsInUsd = false)
        {
            invoice.CurrencyId = (int)Currency.Usd;
            if (!invoice.ReservationId.HasValue || invoice.ReservationId.Value == Guid.Empty)
                return null;

            var reservation = await _reservationRepository.GetReservationByIdAsync(invoice.ReservationId.Value, invoice.OrganizationId);
            if (reservation == null || reservation.Currency == Currency.Usd)
                return null;

            var currencyCode = reservation.Currency.ToString().ToUpperInvariant();
            ExchangeRateQuote quote;
            try
            {
                quote = await _exchangeRateService.GetRateToUsdAsync(currencyCode);
            }
            catch (Exception ex)
            {
                LogApplicationError(ex, "ExchangeRate", invoice.OfficeId);
                return BadRequest($"Invoice was not saved. The {currencyCode} to USD exchange rate could not be retrieved: {ex.Message}");
            }

            invoice.CurrencyId = (int)reservation.Currency;
            invoice.ExchangeRate = quote.Rate;
            invoice.ExchangeRateDate = quote.RateDate;
            invoice.ExchangeRateRetrievedOn = quote.RetrievedOn;
            if (amountsInUsd)
            {
                SetForeignAmountsFromUsd(invoice, quote.Rate);
                return null;
            }

            var originalLineTotal = invoice.LedgerLines.Sum(line => line.Amount);
            var totalMatchesLines = invoice.LedgerLines.Count > 0 && Math.Abs(originalLineTotal - invoice.TotalAmount) < 0.005m;
            foreach (var line in invoice.LedgerLines)
            {
                line.ForeignAmount = line.Amount;
                line.ForeignRate = line.Rate;
                line.Amount = ConvertToUsd(line.Amount, quote.Rate);
                if (line.Rate.HasValue)
                    line.Rate = ConvertToUsd(line.Rate.Value, quote.Rate);
            }

            invoice.TotalAmount = totalMatchesLines ? invoice.LedgerLines.Sum(line => line.Amount) : ConvertToUsd(invoice.TotalAmount, quote.Rate);
            invoice.PaidAmount = ConvertToUsd(invoice.PaidAmount, quote.Rate);
            return null;
        }

        private static decimal ConvertToUsd(decimal amount, decimal exchangeRate) => Math.Round(amount * exchangeRate, 2, MidpointRounding.AwayFromZero);

        /// <summary>USD amounts stay as sent; each line's reservation-currency amount is worked out at the rate.</summary>
        private static void SetForeignAmountsFromUsd(Invoice invoice, decimal exchangeRate)
        {
            foreach (var line in invoice.LedgerLines)
            {
                line.ForeignAmount = Math.Round(line.Amount / exchangeRate, 2, MidpointRounding.AwayFromZero);
                line.ForeignRate = line.Rate.HasValue ? Math.Round(line.Rate.Value / exchangeRate, 2, MidpointRounding.AwayFromZero) : null;
            }
        }

        // A converted invoice is edited in its own currency: USD is recalculated from each line's original amount, at the saved
        // rate or (when asked) today's rate. With a payment applied the rate can't change.
        private async Task<IActionResult?> RecalculateConvertedInvoiceAsync(Invoice invoice, Invoice existingInvoice, bool refreshExchangeRate, bool amountsInUsd = false)
        {
            if (!existingInvoice.ExchangeRate.HasValue || existingInvoice.ExchangeRate.Value <= 0)
            {
                // A USD-amount invoice (work order) on a foreign reservation that was saved in USD: converted like a new one while unpaid.
                if (amountsInUsd && existingInvoice.PaidAmount == 0)
                    return await ConvertInvoiceToUsdAsync(invoice, true);
                return null;
            }

            var hasPayment = existingInvoice.PaidAmount != 0;
            if (hasPayment && refreshExchangeRate)
                return BadRequest("This invoice has a payment applied, so its exchange rate can't be changed.");

            var exchangeRate = existingInvoice.ExchangeRate.Value;
            if (refreshExchangeRate)
            {
                var currencyCode = ((Currency)existingInvoice.CurrencyId).ToString().ToUpperInvariant();
                ExchangeRateQuote quote;
                try
                {
                    quote = await _exchangeRateService.GetRateToUsdAsync(currencyCode);
                }
                catch (Exception ex)
                {
                    LogApplicationError(ex, "ExchangeRate", invoice.OfficeId);
                    return BadRequest($"Invoice was not saved. The {currencyCode} to USD exchange rate could not be retrieved: {ex.Message}");
                }
                exchangeRate = quote.Rate;
                invoice.ExchangeRate = quote.Rate;
                invoice.ExchangeRateDate = quote.RateDate;
                invoice.ExchangeRateRetrievedOn = quote.RetrievedOn;
            }

            if (amountsInUsd)
            {
                SetForeignAmountsFromUsd(invoice, exchangeRate);
                invoice.CurrencyId = existingInvoice.CurrencyId;
                return null;
            }

            // Screens that don't send the original amounts keep them on lines whose USD amount is unchanged.
            var existingLinesById = existingInvoice.LedgerLines.Where(line => line.LedgerLineId != Guid.Empty).ToDictionary(line => line.LedgerLineId);
            foreach (var line in invoice.LedgerLines.Where(line => !line.ForeignAmount.HasValue && existingLinesById.ContainsKey(line.LedgerLineId)))
            {
                var existingLine = existingLinesById[line.LedgerLineId];
                if (existingLine.Amount == line.Amount)
                {
                    line.ForeignAmount = existingLine.ForeignAmount;
                    line.ForeignRate = existingLine.ForeignRate;
                }
            }

            var sentLineTotal = invoice.LedgerLines.Sum(line => line.Amount);
            foreach (var line in invoice.LedgerLines)
            {
                if (line.ForeignAmount.HasValue)
                    line.Amount = ConvertToUsd(line.ForeignAmount.Value, exchangeRate);
                if (line.ForeignRate.HasValue)
                    line.Rate = ConvertToUsd(line.ForeignRate.Value, exchangeRate);
            }
            var recalculatedLineTotal = invoice.LedgerLines.Sum(line => line.Amount);
            invoice.TotalAmount += recalculatedLineTotal - sentLineTotal;
            invoice.CurrencyId = existingInvoice.CurrencyId;
            return null;
        }

        [HttpPost("invoice/ledger-line/reservation")]
        public async Task<IActionResult> CreateLedgerLinesByReservationId([FromBody] CreateInvoiceMonthlyDataDto dto)
        {
            if (dto == null)
                return BadRequest("Invoice data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid invoice data");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(dto.ReservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("Reservation not found");

                if (dto.BillTenant)
                {
                    if (reservation.ReservationType != ReservationType.Corporate)
                        return BadRequest("Tenant charges are only available on Corporate reservations");
                    var tenantIncidentals = await _reservationRepository.GetTenantIncidentalsByReservationIdAsync(reservation.ReservationId, CurrentOrganizationId);
                    if (tenantIncidentals == null)
                        return BadRequest("This reservation has no Tenant Incidentals");

                    var tenantLines = await _accountingManager.CreateTenantLedgerLinesForReservationAsync(reservation, tenantIncidentals, dto.InvoiceDate, dto.StartDate, dto.EndDate);
                    var tenantData = new InvoiceMonthlyData
                    {
                        InvoiceCode = dto.InvoiceCode,
                        ReservationId = dto.ReservationId,
                        LedgerLines = tenantLines,
                        BillToContactId = tenantIncidentals.TenantContactId,
                        BillToContactName = tenantIncidentals.TenantContactName
                    };
                    return Ok(new InvoiceMonthlyDataResponseDto(tenantData));
                }

                var ledgerLines = await _accountingManager.CreateLedgerLinesForReservationIdAsync(reservation, dto.InvoiceDate, dto.StartDate, dto.EndDate);
                var data = new InvoiceMonthlyData { InvoiceCode = dto.InvoiceCode, ReservationId = dto.ReservationId, LedgerLines = ledgerLines };
                var response = new InvoiceMonthlyDataResponseDto(data);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ledger lines: {ReservationId}", dto.ReservationId);
                return ServerError("An error occurred while retrieving the ledger line");
            }
        }

        [HttpPost("invoice/ledger-line/organization")]
        public async Task<IActionResult> CreateLedgerLinesByOrganizationId([FromBody] CreateBillingMonthlyDataDto dto)
        {
            if (dto == null)
                return BadRequest("Invoice data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid billing data");

            try
            {
                var organization = await _organizationRepository.GetOrganizationByIdAsync(dto.OrganizationId);
                if (organization == null)
                    return NotFound("Organization not found");

                var ledgerLines = await _accountingManager.CreateLedgerLinesForOrganizationIdAsync(organization, dto.StartDate, dto.EndDate);
                var data = new BillingMonthlyData { InvoiceCode = dto.InvoiceCode, OrganizationId = dto.OrganizationId, LedgerLines = ledgerLines };
                var response = new BillingMonthlyDataResponseDto(data);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ledger lines: {OrganizationId}", dto.OrganizationId);
                return ServerError("An error occurred while retrieving the ledger line");
            }
        }

        #endregion

        #region Put

        [HttpPut("invoice")]
        public async Task<IActionResult> UpdateInvoice([FromBody] UpdateInvoiceDto dto)
        {
            if (dto == null)
                return BadRequest("Invoice data is required");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid invoice data");

            try
            {
                var existingInvoice = await _accountingRepository.GetInvoiceByIdAsync(dto.InvoiceId, CurrentOrganizationId);
                if (existingInvoice == null)
                    return NotFound("Invoice not found");

                var postingStatusCheck = RefuseIfDocumentUpdateNotAllowed(existingInvoice.PostingStatusId, "invoice");
                if (postingStatusCheck != null)
                    return postingStatusCheck;

                var invoice = dto.ToModel(CurrentUser);
                var conversionResult = await RecalculateConvertedInvoiceAsync(invoice, existingInvoice, dto.RefreshExchangeRate, dto.AmountsInUsd);
                if (conversionResult != null)
                    return conversionResult;

                var updatedInvoice = await _accountingManager.UpdateInvoiceAsync(invoice);

                var response = new InvoiceResponseDto(updatedInvoice);
                return Ok(response);
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating invoice: {InvoiceId}", dto.InvoiceId);
                return ServerError("An error occurred while updating the invoice");
            }
        }

        [HttpPut("invoice/{invoiceId}/deactivate")]
        public async Task<IActionResult> DeactivateInvoiceById(Guid invoiceId)
        {
            if (invoiceId == Guid.Empty)
                return BadRequest("Invoice ID is required");

            try
            {
                var updated = await _accountingRepository.SetInvoiceActiveByIdAsync(
                    CurrentOrganizationId, invoiceId, isActive: false, CurrentUser);
                if (!updated)
                    return NotFound("Invoice not found or already inactive");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating invoice: {InvoiceId}", invoiceId);
                return ServerError("An error occurred while deactivating the invoice");
            }
        }

        [HttpPut("invoice/{invoiceId}/activate")]
        public async Task<IActionResult> ActivateInvoiceById(Guid invoiceId)
        {
            if (invoiceId == Guid.Empty)
                return BadRequest("Invoice ID is required");

            try
            {
                var updated = await _accountingRepository.SetInvoiceActiveByIdAsync(
                    CurrentOrganizationId, invoiceId, isActive: true, CurrentUser);
                if (!updated)
                    return NotFound("Invoice not found or already active");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error activating invoice: {InvoiceId}", invoiceId);
                return ServerError("An error occurred while activating the invoice");
            }
        }

        [HttpPut("invoice/reservation/{reservationId}/deactivate")]
        public async Task<IActionResult> DeactivateInvoicesByReservationId(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation ID is required");

            try
            {
                await _accountingManager.ValidateReservationDeactivationAllowedAsync(CurrentOrganizationId, reservationId);

                var result = await _reservationRepository.SetReservationActiveStateAsync(
                    CurrentOrganizationId, reservationId, isActive: false, CurrentUser);
                if (!result.ReservationUpdated)
                    return NotFound("Reservation not found");

                return Ok(new ReservationActiveStateResponseDto(result));
            }
            catch (InvalidOperationException ex)
            {
                return BadRequest(ex.Message);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating invoices for reservation: {ReservationId}", reservationId);
                return ServerError("An error occurred while deactivating invoices for the reservation");
            }
        }

        [HttpPut("invoice/reservation/{reservationId}/reactivate")]
        public async Task<IActionResult> ReactivateInvoicesByReservationId(Guid reservationId)
        {
            if (reservationId == Guid.Empty)
                return BadRequest("Reservation ID is required");

            try
            {
                var result = await _reservationRepository.SetReservationActiveStateAsync(
                    CurrentOrganizationId, reservationId, isActive: true, CurrentUser);
                if (!result.ReservationUpdated)
                    return NotFound("Reservation not found");

                return Ok(new ReservationActiveStateResponseDto(result));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error reactivating invoices for reservation: {ReservationId}", reservationId);
                return ServerError("An error occurred while reactivating invoices for the reservation");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("invoice/{invoiceId}")]
        public async Task<IActionResult> DeleteInvoiceByIdAsync(Guid invoiceId)
        {
            if (invoiceId == Guid.Empty)
                return BadRequest("Invoice ID is required");

            try
            {
                var invoice = await _accountingRepository.GetInvoiceByIdAsync(invoiceId, CurrentOrganizationId);
                if (invoice == null)
                    return NotFound("Invoice not found");

                if (invoice.PaidAmount != 0)
                    return BadRequest("Invoices with payments applied may not be deleted.");

                var postingStatusCheck = RefuseIfDocumentDeleteNotAllowed(invoice.PostingStatusId, "invoice");
                if (postingStatusCheck != null)
                    return postingStatusCheck;

                var referralBillDeleted = await _accountingManager.DeleteInvoiceAsync(invoiceId, CurrentOrganizationId, CurrentUser);
                return Ok(new { referralBillDeleted });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting invoice: {InvoiceId}", invoiceId);
                return ServerError("An error occurred while deleting the invoice");
            }
        }

        #endregion
    }
}
