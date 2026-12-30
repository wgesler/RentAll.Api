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
                return BadRequest("Pre-billing search criteria is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var invoices = await _accountingManager.GetPreBillingInvoicesAsync(CurrentOrganizationId, dto.ResolvedOfficeIds, dto.BillingMonth, CurrentUser);
                var response = invoices.Select(invoice => new InvoiceResponseDto(invoice)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching pre-billing invoices");
                return ServerError("The pre-billing report could not be loaded.");
            }
        }

        [HttpPost("invoice/missing/search")]
        public async Task<IActionResult> SearchMissingInvoices([FromBody] GetMissingInvoicesDto dto)
        {
            if (dto == null)
                return BadRequest("Missing invoice search criteria is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var invoices = await _accountingManager.GetMissingInvoicesAsync(CurrentOrganizationId, dto.ResolvedOfficeIds, CurrentUser, dto.StartDate, dto.EndDate);
                var response = invoices.Select(invoice => new InvoiceResponseDto(invoice)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching missing invoices");
                return ServerError("The missing invoice report could not be loaded.");
            }
        }

        [HttpPost("invoice/reservation/preview-all/search")]
        public async Task<IActionResult> SearchReservationInvoicePreviews([FromBody] GetReservationInvoicePreviewsDto dto)
        {
            if (dto == null)
                return BadRequest("Reservation invoice preview criteria is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

            try
            {
                var invoices = await _accountingManager.GetReservationInvoicePreviewsAsync(CurrentOrganizationId, dto.ReservationId, CurrentUser);
                var response = invoices.Select(invoice => new InvoiceResponseDto(invoice)).ToList();
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error searching reservation invoice previews for reservation {ReservationId}", dto.ReservationId);
                return ServerError("The invoice previews could not be loaded.");
            }
        }

        [HttpPost("invoice/search")]
        public async Task<IActionResult> SearchInvoices([FromBody] GetInvoiceDto dto)
        {
            if (dto == null)
                return BadRequest("Invoice search criteria is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid request data.");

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
                return ServerError("The invoices could not be loaded.");
            }
        }

        [HttpGet("invoice/{invoiceId}")]
        public async Task<IActionResult> GetInvoiceById(Guid invoiceId)
        {
            if (invoiceId == Guid.Empty)
                return BadRequest("Invoice is required.");

            try
            {
                var invoice = await _accountingRepository.GetInvoiceByIdAsync(invoiceId, CurrentOrganizationId);
                if (invoice == null)
                    return NotFound("The invoice could not be found. Please refresh the page and try again.");

                var response = new InvoiceResponseDto(invoice);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting invoice by ID: {InvoiceId}", invoiceId);
                return ServerError("The invoice could not be loaded.");
            }
        }

        #endregion

        #region Post
        [HttpPost("invoice")]
        public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceDto dto)
        {
            if (dto == null)
                return BadRequest("Invoice information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid invoice data.");

            var periodCheck = await RefuseIfAccountingPeriodClosedAsync(_accountingRepository, CurrentOrganizationId, dto.OfficeId, dto.AccountingPeriod, "create the invoice");
            if (periodCheck != null)
                return periodCheck;

            try
            {
                var invoice = dto.ToModel(CurrentUser);
                invoice.OrganizationId = CurrentOrganizationId;
                var conversionError = await _accountingManager.ConvertInvoiceToUsdAsync(invoice, dto.AmountsInUsd);
                if (conversionError != null)
                    return BadRequest(conversionError);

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
                return ServerError("The invoice could not be saved.");
            }
        }

        [HttpPost("invoice/ledger-line/reservation")]
        public async Task<IActionResult> CreateLedgerLinesByReservationId([FromBody] CreateInvoiceMonthlyDataDto dto)
        {
            if (dto == null)
                return BadRequest("Invoice information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid invoice data.");

            try
            {
                var reservation = await _reservationRepository.GetReservationByIdAsync(dto.ReservationId, CurrentOrganizationId);
                if (reservation == null)
                    return NotFound("Reservation not found.");

                if (dto.BillTenant)
                {
                    if (reservation.ReservationType != ReservationType.Corporate)
                        return BadRequest("Tenant charges are only available on Corporate reservations.");
                    var tenantIncidentals = await _reservationRepository.GetTenantIncidentalsByReservationIdAsync(reservation.ReservationId, CurrentOrganizationId);
                    if (tenantIncidentals == null)
                        return BadRequest("This reservation does not have Tenant Incidentals.");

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
                return ServerError("The ledger lines could not be loaded.");
            }
        }

        [HttpPost("invoice/ledger-line/organization")]
        public async Task<IActionResult> CreateLedgerLinesByOrganizationId([FromBody] CreateBillingMonthlyDataDto dto)
        {
            if (dto == null)
                return BadRequest("Invoice information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid billing data.");

            try
            {
                var organization = await _organizationRepository.GetOrganizationByIdAsync(dto.OrganizationId);
                if (organization == null)
                    return NotFound("Organization not found.");

                var ledgerLines = await _accountingManager.CreateLedgerLinesForOrganizationIdAsync(organization, dto.StartDate, dto.EndDate);
                var data = new BillingMonthlyData { InvoiceCode = dto.InvoiceCode, OrganizationId = dto.OrganizationId, LedgerLines = ledgerLines };
                var response = new BillingMonthlyDataResponseDto(data);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ledger lines: {OrganizationId}", dto.OrganizationId);
                return ServerError("The ledger lines could not be loaded.");
            }
        }

        #endregion

        #region Put

        [HttpPut("invoice")]
        public async Task<IActionResult> UpdateInvoice([FromBody] UpdateInvoiceDto dto)
        {
            if (dto == null)
                return BadRequest("Invoice information is required.");

            var (isValid, errorMessage) = dto.IsValid();
            if (!isValid)
                return BadRequest(errorMessage ?? "Invalid invoice data.");

            try
            {
                var existingInvoice = await _accountingRepository.GetInvoiceByIdAsync(dto.InvoiceId, CurrentOrganizationId);
                if (existingInvoice == null)
                    return NotFound("The invoice could not be found. Please refresh the page and try again.");

                var postingStatusCheck = RefuseIfDocumentUpdateNotAllowed(existingInvoice.PostingStatusId, "invoice");
                if (postingStatusCheck != null)
                    return postingStatusCheck;

                var invoice = dto.ToModel(CurrentUser);
                var conversionError = await _accountingManager.RecalculateConvertedInvoiceAsync(invoice, existingInvoice, dto.RefreshExchangeRate, dto.AmountsInUsd);
                if (conversionError != null)
                    return BadRequest(conversionError);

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
                return ServerError("The invoice could not be saved.");
            }
        }

        [HttpPut("invoice/{invoiceId}/deactivate")]
        public async Task<IActionResult> DeactivateInvoiceById(Guid invoiceId)
        {
            if (invoiceId == Guid.Empty)
                return BadRequest("Invoice is required.");

            try
            {
                var updated = await _accountingRepository.SetInvoiceActiveByIdAsync(
                    CurrentOrganizationId, invoiceId, isActive: false, CurrentUser);
                if (!updated)
                    return NotFound("Invoice not found or already inactive.");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deactivating invoice: {InvoiceId}", invoiceId);
                return ServerError("The invoice could not be made inactive.");
            }
        }

        [HttpPut("invoice/{invoiceId}/activate")]
        public async Task<IActionResult> ActivateInvoiceById(Guid invoiceId)
        {
            if (invoiceId == Guid.Empty)
                return BadRequest("Invoice is required.");

            try
            {
                var updated = await _accountingRepository.SetInvoiceActiveByIdAsync(
                    CurrentOrganizationId, invoiceId, isActive: true, CurrentUser);
                if (!updated)
                    return NotFound("Invoice not found or already active.");

                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error activating invoice: {InvoiceId}", invoiceId);
                return ServerError("The invoice could not be made active.");
            }
        }

        #endregion

        #region Delete

        [HttpDelete("invoice/{invoiceId}")]
        public async Task<IActionResult> DeleteInvoiceByIdAsync(Guid invoiceId)
        {
            if (invoiceId == Guid.Empty)
                return BadRequest("Invoice is required.");

            try
            {
                var invoice = await _accountingRepository.GetInvoiceByIdAsync(invoiceId, CurrentOrganizationId);
                if (invoice == null)
                    return NotFound("The invoice could not be found. Please refresh the page and try again.");

                if (invoice.PaidAmount != 0)
                    return BadRequest("Invoices with payments applied cannot be deleted.");

                var postingStatusCheck = RefuseIfDocumentDeleteNotAllowed(invoice.PostingStatusId, "invoice");
                if (postingStatusCheck != null)
                    return postingStatusCheck;

                var referralBillDeleted = await _accountingManager.DeleteInvoiceAsync(invoiceId, CurrentOrganizationId, CurrentUser);
                return Ok(new { referralBillDeleted });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error deleting invoice: {InvoiceId}", invoiceId);
                return ServerError("The invoice could not be deleted.");
            }
        }

        #endregion
    }
}
