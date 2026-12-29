using Microsoft.AspNetCore.Authorization;
using RentAll.Api.Dtos.Logs;
using RentAll.Domain.Interfaces.Repositories;

namespace RentAll.Api.Controllers
{
    [ApiController]
    [Route("api/log")]
    [Authorize]
    public class LogController : BaseController
    {
        private readonly ILoggingRepository _loggingRepository;

        public LogController(ILoggingRepository loggingRepository)
        {
            _loggingRepository = loggingRepository;
        }

        #region Accounting Error Log
        [HttpGet("accounting-error")]
        public async Task<IActionResult> GetAllAccountingError()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var rows = await _loggingRepository.GetAllAccountingErrorsByOrganizationIdAsync(LogQueryOrganizationId());
            var response = rows.Select(row => new AccountingErrorLogResponseDto(row)).ToList();
            return Ok(response);
        }

        [HttpGet("accounting-error/{accountingErrorId:guid}")]
        public async Task<IActionResult> GetAccountingErrorById(Guid accountingErrorId)
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var row = await _loggingRepository.GetAccountingErrorByIdAsync(accountingErrorId, LogQueryOrganizationId());
            if (row == null)
                return NotFound("The log entry could not be found. Please refresh the page and try again.");

            return Ok(new AccountingErrorLogResponseDto(row));
        }

        [HttpDelete("accounting-error")]
        public async Task<IActionResult> DeleteAllAccountingError()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            await _loggingRepository.DeleteAllAccountingErrorsByOrganizationIdAsync(LogQueryOrganizationId());
            return Ok();
        }
        #endregion

        #region Accounting Log
        [HttpGet("accounting-log")]
        public async Task<IActionResult> GetAllAccountingLog()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var rows = await _loggingRepository.GetAllAccountingLogsByOrganizationIdAsync(LogQueryOrganizationId());
            var response = rows.Select(row => new AccountingLogResponseDto(row)).ToList();
            return Ok(response);
        }

        [HttpGet("accounting-log/{id:int}")]
        public async Task<IActionResult> GetAccountingLogById(int id)
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var row = await _loggingRepository.GetAccountingLogByIdAsync(id, LogQueryOrganizationId());
            if (row == null)
                return NotFound("The log entry could not be found. Please refresh the page and try again.");

            return Ok(new AccountingLogResponseDto(row));
        }

        [HttpDelete("accounting-log")]
        public async Task<IActionResult> DeleteAllAccountingLog()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            await _loggingRepository.DeleteAllAccountingLogsByOrganizationIdAsync(LogQueryOrganizationId());
            return Ok();
        }
        #endregion

        #region Application Log
        [HttpGet("application-log")]
        public async Task<IActionResult> GetAllApplicationLog()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var rows = await _loggingRepository.GetAllApplicationLogsByOrganizationIdAsync(LogQueryOrganizationId());
            var response = rows.Select(row => new ApplicationLogResponseDto(row)).ToList();
            return Ok(response);
        }

        [HttpGet("application-log/{id:int}")]
        public async Task<IActionResult> GetApplicationLogById(int id)
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var row = await _loggingRepository.GetApplicationLogByIdAsync(id, LogQueryOrganizationId());
            if (row == null)
                return NotFound("The log entry could not be found. Please refresh the page and try again.");

            return Ok(new ApplicationLogResponseDto(row));
        }

        [HttpDelete("application-log")]
        public async Task<IActionResult> DeleteAllApplicationLog()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            await _loggingRepository.DeleteAllApplicationLogsByOrganizationIdAsync(LogQueryOrganizationId());
            return Ok();
        }
        #endregion

        #region Database Error Log
        [HttpGet("database-error")]
        public async Task<IActionResult> GetAllDatabaseError()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var rows = await _loggingRepository.GetAllDatabaseErrorLogsByOrganizationIdAsync(LogQueryOrganizationId());
            var response = rows.Select(row => new DatabaseErrorLogResponseDto(row)).ToList();
            return Ok(response);
        }

        [HttpGet("database-error/{id:int}")]
        public async Task<IActionResult> GetDatabaseErrorById(int id)
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var row = await _loggingRepository.GetDatabaseErrorLogByIdAsync(id, LogQueryOrganizationId());
            if (row == null)
                return NotFound("The log entry could not be found. Please refresh the page and try again.");

            return Ok(new DatabaseErrorLogResponseDto(row));
        }

        [HttpDelete("database-error")]
        public async Task<IActionResult> DeleteAllDatabaseError()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            await _loggingRepository.DeleteAllDatabaseErrorLogsByOrganizationIdAsync(LogQueryOrganizationId());
            return Ok();
        }
        #endregion

        #region General Error Log
        [HttpGet("general-error")]
        public async Task<IActionResult> GetAllGeneralError()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var rows = await _loggingRepository.GetAllGeneralErrorLogsByOrganizationIdAsync(LogQueryOrganizationId());
            var response = rows.Select(row => new GeneralErrorLogResponseDto(row)).ToList();
            return Ok(response);
        }

        [HttpGet("general-error/{id:int}")]
        public async Task<IActionResult> GetGeneralErrorById(int id)
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var row = await _loggingRepository.GetGeneralErrorLogByIdAsync(id, LogQueryOrganizationId());
            if (row == null)
                return NotFound("The log entry could not be found. Please refresh the page and try again.");

            return Ok(new GeneralErrorLogResponseDto(row));
        }

        [HttpDelete("general-error")]
        public async Task<IActionResult> DeleteAllGeneralError()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            await _loggingRepository.DeleteAllGeneralErrorLogsByOrganizationIdAsync(LogQueryOrganizationId());
            return Ok();
        }
        #endregion

        #region Property Upload Log
        [HttpGet("property-upload")]
        public async Task<IActionResult> GetAllPropertyUploadLog()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var rows = await _loggingRepository.GetAllPropertyUploadLogsByOrganizationIdAsync(LogQueryOrganizationId());
            var response = rows.Select(row => new PropertyUploadLogResponseDto(row)).ToList();
            return Ok(response);
        }

        [HttpGet("property-upload/{id:int}")]
        public async Task<IActionResult> GetPropertyUploadLogById(int id)
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var row = await _loggingRepository.GetPropertyUploadLogByIdAsync(id, LogQueryOrganizationId());
            if (row == null)
                return NotFound("The log entry could not be found. Please refresh the page and try again.");

            return Ok(new PropertyUploadLogResponseDto(row));
        }

        [HttpDelete("property-upload")]
        public async Task<IActionResult> DeleteAllPropertyUploadLog()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            await _loggingRepository.DeleteAllPropertyUploadLogsByOrganizationIdAsync(LogQueryOrganizationId());
            return Ok();
        }
        #endregion

        #region Number Message Log
        [HttpGet("number-message")]
        public async Task<IActionResult> GetAllNumberMessageLog()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var rows = await _loggingRepository.GetAllNumberMessageLogsByOrganizationIdAsync(LogQueryOrganizationId());
            var response = rows.Select(row => new NumberMessageLogResponseDto(row)).ToList();
            return Ok(response);
        }

        [HttpGet("number-message/{id:int}")]
        public async Task<IActionResult> GetNumberMessageLogById(int id)
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            var row = await _loggingRepository.GetNumberMessageLogByIdAsync(id, LogQueryOrganizationId());
            if (row == null)
                return NotFound("The log entry could not be found. Please refresh the page and try again.");

            return Ok(new NumberMessageLogResponseDto(row));
        }

        [HttpDelete("number-message")]
        public async Task<IActionResult> DeleteAllNumberMessageLog()
        {
            if (!HasAdminAccess())
                return Unauthorized("You are not authorized to view logs. Please contact your administrator.");

            await _loggingRepository.DeleteAllNumberMessageLogsByOrganizationIdAsync(LogQueryOrganizationId());
            return Ok();
        }
        #endregion

        #region Utility
        private bool HasAdminAccess()
        {
            return IsAdmin() || IsSuperAdmin();
        }

        private Guid? LogQueryOrganizationId()
        {
            if (CurrentUser == SystemUserId || CurrentOrganizationId == SystemOrganizationId)
                return null;

            return CurrentOrganizationId;
        }
        #endregion
    }
}
