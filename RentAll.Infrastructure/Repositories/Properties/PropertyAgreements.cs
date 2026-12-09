using Microsoft.Data.SqlClient;
using RentAll.Domain.Constants;
using RentAll.Domain.Models;
using RentAll.Infrastructure.Configuration;

namespace RentAll.Infrastructure.Repositories.Properties;

public partial class PropertyRepository
{
    #region Selects
    public async Task<PropertyAgreement?> GetPropertyAgreementByPropertyIdAsync(Guid propertyId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var res = await db.DapperProcQueryAsync<PropertyAgreementEntity>("Property.PropertyAgreements_GetByPropertyId", new
        {
            PropertyId = propertyId
        });

        if (res == null || !res.Any())
            return null;

        var model = ConvertEntityToModel(res.First());
        model.AgreementLines = await GetAgreementLinesByAgreementIdAsync(db, model.PropertyId);
        return model;
    }

    public async Task<IEnumerable<PropertyAgreement>> GetMonthlyLinensAndTowelsAsync(Guid organizationId, string officeAccess)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var result = await db.DapperProcQueryAsync<PropertyAgreementEntity>("Property.PropertyAgreement_GetMonthlyLinensAndTowels", new
        {
            OrganizationId = organizationId,
            Offices = officeAccess
        });

        if (result == null || !result.Any())
            return Enumerable.Empty<PropertyAgreement>();

        return result.Select(ConvertEntityToModel);
    }

    public async Task<IEnumerable<PropertyAgreement>> GetAnnualLinensAndTowelsAsync(Guid organizationId, string officeAccess)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var result = await db.DapperProcQueryAsync<PropertyAgreementEntity>("Property.PropertyAgreement_GetAnnualLinensAndTowels", new
        {
            OrganizationId = organizationId,
            Offices = officeAccess
        });

        if (result == null || !result.Any())
            return Enumerable.Empty<PropertyAgreement>();

        return result.Select(ConvertEntityToModel);
    }

    public async Task<IEnumerable<PropertyAgreementRentRoll>> GetPropertyAgreementRentRollByOfficeIdsAsync(Guid organizationId, string officeAccess)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var result = await db.DapperProcQueryAsync<PropertyAgreementRentRollEntity>("Property.PropertyAgreements_GetRentRollByOfficeIds", new
        {
            OrganizationId = organizationId,
            Offices = officeAccess
        });

        if (result == null || !result.Any())
            return Enumerable.Empty<PropertyAgreementRentRoll>();

        return result
            .GroupBy(item => new { item.PropertyId, item.PropertyCode, item.OfficeId })
            .Select(group => new PropertyAgreementRentRoll
            {
                PropertyId = group.Key.PropertyId,
                PropertyCode = group.Key.PropertyCode,
                OfficeId = group.Key.OfficeId,
                AgreementLines = group.Select(item => new AgreementLine
                {
                    AgreementLineId = item.AgreementLineId,
                    AgreementId = item.AgreementId,
                    OrganizationId = item.OrganizationId,
                    OfficeId = item.OfficeId,
                    Title = item.Title,
                    VendorId = item.VendorId,
                    VendorName = item.VendorName,
                    BankCardId = item.BankCardId,
                    TermsId = item.TermsId,
                    Terms = string.IsNullOrWhiteSpace(item.Terms) ? "Due on receipt" : item.Terms,
                    StartDate = item.StartDate,
                    EndDate = item.EndDate,
                    Deposit = item.Deposit,
                    OneTime = item.OneTime,
                    Monthly = item.Monthly,
                    Daily = item.Daily,
                    CurrencyId = item.CurrencyId,
                    ChartOfAccountId = item.ChartOfAccountId,
                    IsRent = item.IsRent,
                    ReceiptTypeId = item.ReceiptTypeId,
                    Notes = item.Notes
                }).ToList()
            })
            .OrderBy(item => item.PropertyCode == ReceiptPropertyConstants.CompanyPropertyCode ? string.Empty : item.PropertyCode);
    }

    public async Task<AgreementLine?> GetAgreementLineByIdAsync(int agreementLineId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var result = await db.DapperProcQueryAsync<AgreementLineEntity>("Property.AgreementLine_GetById", new
        {
            AgreementLineId = agreementLineId
        });

        if (result == null || !result.Any())
            return null;

        var line = result.First();
        return new AgreementLine
        {
            AgreementLineId = line.AgreementLineId,
            AgreementId = line.AgreementId,
            OrganizationId = line.OrganizationId,
            OfficeId = line.OfficeId,
            Title = line.Title,
            VendorId = line.VendorId,
            VendorName = line.VendorName,
            BankCardId = line.BankCardId,
            TermsId = line.TermsId,
            Terms = string.IsNullOrWhiteSpace(line.Terms) ? "Due on receipt" : line.Terms,
            StartDate = line.StartDate,
            EndDate = line.EndDate,
            Deposit = line.Deposit,
            OneTime = line.OneTime,
            Monthly = line.Monthly,
            Daily = line.Daily,
            CurrencyId = line.CurrencyId,
            ChartOfAccountId = line.ChartOfAccountId,
            IsRent = line.IsRent,
            ReceiptTypeId = line.ReceiptTypeId,
            Notes = line.Notes
        };
    }

    #endregion

    #region Creates
    public async Task<PropertyAgreement> CreatePropertyAgreementAsync(PropertyAgreement agreement)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        await db.OpenAsync();
        await using var transaction = await db.BeginTransactionAsync();

        try
        {
            var res = await db.DapperProcQueryAsync<PropertyAgreementEntity>("Property.PropertyAgreements_Add", new
            {
                PropertyId = agreement.PropertyId,
                OrganizationId = agreement.OrganizationId,
                OfficeId = agreement.OfficeId,
                ManagementFeeTypeId = (int)agreement.ManagementFeeType,
                FlatRateAmount = agreement.FlatRateAmount,
                W9Path = agreement.W9Path,
                InsurancePath = agreement.InsurancePath,
                InsuranceExpiration = agreement.InsuranceExpiration,
                AgreementPath = agreement.AgreementPath,
                Markup = agreement.Markup,
                RevenueSplitOwner = agreement.RevenueSplitOwner,
                RevenueSplitOffice = agreement.RevenueSplitOffice,
                WorkingCapitalBalance = agreement.WorkingCapitalBalance,
                LinenAndTowelFee = agreement.LinenAndTowelFee,
                IsMonthly = agreement.IsMonthly,
                HourlyLaborCost = agreement.HourlyLaborCost,
                BankName = agreement.BankName,
                RoutingNumber = agreement.RoutingNumber,
                AccountNumber = agreement.AccountNumber,
                OwnerPaymentTypeId = (int)agreement.OwnerPaymentType,
                Notes = agreement.Notes
            }, transaction: transaction);

            if (res == null || !res.Any())
                throw new InvalidOperationException("Property agreement not created");

            var createdAgreement = ConvertEntityToModel(res.First());

            if (agreement.AgreementLines != null && agreement.AgreementLines.Any())
            {
                foreach (var line in agreement.AgreementLines)
                {
                    await db.DapperProcQueryAsync<AgreementLineEntity>("Property.AgreementLine_Add", new
                    {
                        AgreementId = line.AgreementId,
                        OrganizationId = line.OrganizationId,
                        OfficeId = line.OfficeId,
                        Title = line.Title,
                        VendorId = line.VendorId,
                        VendorName = line.VendorName,
                        BankCardId = line.BankCardId,
                        StartDate = line.StartDate,
                        EndDate = line.EndDate,
                        Deposit = line.Deposit,
                        OneTime = line.OneTime,
                        Monthly = line.Monthly,
                        Daily = line.Daily,
                        CurrencyId = line.CurrencyId,
                        ChartOfAccountId = line.ChartOfAccountId,
                        IsRent = line.IsRent,
                        ReceiptTypeId = line.ReceiptTypeId,
                        Notes = line.Notes
                    }, transaction: transaction);
                }
            }

            var populatedRes = await db.DapperProcQueryAsync<PropertyAgreementEntity>("Property.PropertyAgreements_GetByPropertyId", new
            {
                PropertyId = createdAgreement.PropertyId
            }, transaction: transaction);

            if (populatedRes == null || !populatedRes.Any())
                throw new InvalidOperationException("Property agreement not found");

            var model = ConvertEntityToModel(populatedRes.First());
            model.AgreementLines = await GetAgreementLinesByAgreementIdAsync(db, model.PropertyId, transaction);
            await transaction.CommitAsync();
            return model;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<AgreementLine> CreateRentRollAgreementLineAsync(AgreementLine line)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var result = await db.DapperProcQueryAsync<AgreementLineEntity>("Property.AgreementLine_Add", new
        {
            AgreementId = line.AgreementId,
            OrganizationId = line.OrganizationId,
            OfficeId = line.OfficeId,
            Title = line.Title,
            VendorId = line.VendorId,
            VendorName = line.VendorName,
            BankCardId = line.BankCardId,
            StartDate = line.StartDate,
            EndDate = line.EndDate,
            Deposit = line.Deposit,
            OneTime = line.OneTime,
            Monthly = line.Monthly,
            Daily = line.Daily,
            CurrencyId = line.CurrencyId,
            ChartOfAccountId = line.ChartOfAccountId,
            IsRent = line.IsRent,
            ReceiptTypeId = line.ReceiptTypeId,
            Notes = line.Notes
        });

        if (result == null || !result.Any())
            throw new InvalidOperationException("Agreement line not created");

        var created = await GetAgreementLineByIdAsync(result.First().AgreementLineId);
        if (created == null)
            throw new InvalidOperationException("Agreement line not found");

        return created;
    }

    #endregion

    #region Updates
    public async Task<PropertyAgreement> UpdatePropertyAgreementByPropertyIdAsync(PropertyAgreement agreement)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        await db.OpenAsync();
        await using var transaction = await db.BeginTransactionAsync();

        try
        {
            var currentAgreementResult = await db.DapperProcQueryAsync<PropertyAgreementEntity>("Property.PropertyAgreements_GetByPropertyId", new
            {
                PropertyId = agreement.PropertyId
            }, transaction: transaction);

            if (currentAgreementResult == null || !currentAgreementResult.Any())
                throw new InvalidOperationException("Property agreement not found");

            var currentLineItems = await GetAgreementLinesByAgreementIdAsync(db, agreement.PropertyId, transaction);
            var currentLineIds = currentLineItems.Select(line => line.AgreementLineId).ToHashSet();
            var incomingLineIds = agreement.AgreementLines.Where(line => line.AgreementLineId > 0).Select(line => line.AgreementLineId).ToHashSet();

            var res = await db.DapperProcQueryAsync<PropertyAgreementEntity>("Property.PropertyAgreements_UpdateByPropertyId", new
            {
                PropertyId = agreement.PropertyId,
                OrganizationId = agreement.OrganizationId,
                OfficeId = agreement.OfficeId,
                ManagementFeeTypeId = (int)agreement.ManagementFeeType,
                FlatRateAmount = agreement.FlatRateAmount,
                W9Path = agreement.W9Path,
                InsurancePath = agreement.InsurancePath,
                InsuranceExpiration = agreement.InsuranceExpiration,
                AgreementPath = agreement.AgreementPath,
                Markup = agreement.Markup,
                RevenueSplitOwner = agreement.RevenueSplitOwner,
                RevenueSplitOffice = agreement.RevenueSplitOffice,
                WorkingCapitalBalance = agreement.WorkingCapitalBalance,
                LinenAndTowelFee = agreement.LinenAndTowelFee,
                IsMonthly = agreement.IsMonthly,
                HourlyLaborCost = agreement.HourlyLaborCost,
                BankName = agreement.BankName,
                RoutingNumber = agreement.RoutingNumber,
                AccountNumber = agreement.AccountNumber,
                OwnerPaymentTypeId = (int)agreement.OwnerPaymentType,
                Notes = agreement.Notes
            }, transaction: transaction);

            if (res == null || !res.Any())
                throw new InvalidOperationException("Property agreement not found");

            foreach (var line in agreement.AgreementLines)
            {
                if (line.AgreementLineId <= 0)
                {
                    await db.DapperProcQueryAsync<AgreementLineEntity>("Property.AgreementLine_Add", new
                    {
                        AgreementId = line.AgreementId,
                        OrganizationId = line.OrganizationId,
                        OfficeId = line.OfficeId,
                        Title = line.Title,
                        VendorId = line.VendorId,
                        VendorName = line.VendorName,
                        BankCardId = line.BankCardId,
                        StartDate = line.StartDate,
                        EndDate = line.EndDate,
                        Deposit = line.Deposit,
                        OneTime = line.OneTime,
                        Monthly = line.Monthly,
                        Daily = line.Daily,
                        CurrencyId = line.CurrencyId,
                        ChartOfAccountId = line.ChartOfAccountId,
                        IsRent = line.IsRent,
                        ReceiptTypeId = line.ReceiptTypeId,
                        Notes = line.Notes
                    }, transaction: transaction);
                }
                else if (currentLineIds.Contains(line.AgreementLineId))
                {
                    await db.DapperProcQueryAsync<AgreementLineEntity>("Property.AgreementLine_UpdateById", new
                    {
                        AgreementLineId = line.AgreementLineId,
                        AgreementId = line.AgreementId,
                        OrganizationId = line.OrganizationId,
                        OfficeId = line.OfficeId,
                        Title = line.Title,
                        VendorId = line.VendorId,
                        VendorName = line.VendorName,
                        BankCardId = line.BankCardId,
                        StartDate = line.StartDate,
                        EndDate = line.EndDate,
                        Deposit = line.Deposit,
                        OneTime = line.OneTime,
                        Monthly = line.Monthly,
                        Daily = line.Daily,
                        CurrencyId = line.CurrencyId,
                        ChartOfAccountId = line.ChartOfAccountId,
                        IsRent = line.IsRent,
                        ReceiptTypeId = line.ReceiptTypeId,
                        Notes = line.Notes
                    }, transaction: transaction);
                }
            }

            var lineIdsToDelete = currentLineIds.Except(incomingLineIds).ToList();
            foreach (var lineId in lineIdsToDelete)
            {
                await db.DapperProcExecuteAsync("Property.AgreementLine_DeleteById", new
                {
                    AgreementLineId = lineId
                }, transaction: transaction);
            }

            var populatedRes = await db.DapperProcQueryAsync<PropertyAgreementEntity>("Property.PropertyAgreements_GetByPropertyId", new
            {
                PropertyId = agreement.PropertyId
            }, transaction: transaction);

            if (populatedRes == null || !populatedRes.Any())
                throw new InvalidOperationException("Property agreement not found");

            var model = ConvertEntityToModel(populatedRes.First());
            model.AgreementLines = await GetAgreementLinesByAgreementIdAsync(db, model.PropertyId, transaction);
            await transaction.CommitAsync();
            return model;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<AgreementLine> UpdateRentRollAgreementLineAsync(AgreementLine line)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var result = await db.DapperProcQueryAsync<AgreementLineEntity>("Property.AgreementLine_UpdateById", new
        {
            AgreementLineId = line.AgreementLineId,
            AgreementId = line.AgreementId,
            OrganizationId = line.OrganizationId,
            OfficeId = line.OfficeId,
            Title = line.Title,
            VendorId = line.VendorId,
            VendorName = line.VendorName,
            BankCardId = line.BankCardId,
            StartDate = line.StartDate,
            EndDate = line.EndDate,
            Deposit = line.Deposit,
            OneTime = line.OneTime,
            Monthly = line.Monthly,
            Daily = line.Daily,
            CurrencyId = line.CurrencyId,
            ChartOfAccountId = line.ChartOfAccountId,
            IsRent = line.IsRent,
            ReceiptTypeId = line.ReceiptTypeId,
            Notes = line.Notes
        });

        if (result == null || !result.Any())
            throw new InvalidOperationException("Agreement line not found");

        var updated = await GetAgreementLineByIdAsync(line.AgreementLineId);
        if (updated == null)
            throw new InvalidOperationException("Agreement line not found");

        return updated;
    }

    #endregion

    #region Deletes
    public async Task DeletePropertyAgreementByPropertyIdAsync(Guid propertyId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        await db.DapperProcExecuteAsync("Property.PropertyAgreements_DeleteByPropertyId", new
        {
            PropertyId = propertyId
        });
    }

    public async Task DeleteRentRollAgreementLineByIdAsync(int agreementLineId, Guid organizationId)
    {
        var existing = await GetAgreementLineByIdAsync(agreementLineId);
        if (existing == null)
            return;

        if (existing.OrganizationId != organizationId)
            throw new InvalidOperationException("Agreement line not found");

        await using var db = new SqlConnection(_dbConnectionString);
        await db.DapperProcExecuteAsync("Property.AgreementLine_DeleteById", new
        {
            AgreementLineId = agreementLineId
        });
    }

    #endregion

    private static async Task<List<AgreementLine>> GetAgreementLinesByAgreementIdAsync(SqlConnection db, Guid agreementId, System.Data.Common.DbTransaction? transaction = null)
    {
        var lineRows = await db.DapperProcQueryAsync<AgreementLineEntity>("Property.AgreementLine_GetByAgreementId", new
        {
            AgreementId = agreementId
        }, transaction: transaction);

        if (lineRows == null || !lineRows.Any())
            return new List<AgreementLine>();

        return lineRows.Select(line => new AgreementLine
        {
            AgreementLineId = line.AgreementLineId,
            AgreementId = line.AgreementId,
            OrganizationId = line.OrganizationId,
            OfficeId = line.OfficeId,
            Title = line.Title,
            VendorId = line.VendorId,
            VendorName = line.VendorName,
            BankCardId = line.BankCardId,
            TermsId = line.TermsId,
            Terms = string.IsNullOrWhiteSpace(line.Terms) ? "Due on receipt" : line.Terms,
            StartDate = line.StartDate,
            EndDate = line.EndDate,
            Deposit = line.Deposit,
            OneTime = line.OneTime,
            Monthly = line.Monthly,
            Daily = line.Daily,
            CurrencyId = line.CurrencyId,
            ChartOfAccountId = line.ChartOfAccountId,
            IsRent = line.IsRent,
            ReceiptTypeId = line.ReceiptTypeId,
            Notes = line.Notes
        }).ToList();
    }

    public async Task SaveEncryptedAgreementAccountNumberAsync(Guid propertyId, byte[] encryptedAccountNumber, string lastFour)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        await db.DapperProcExecuteAsync("Property.PropertyAgreements_SaveEncryptedAccountNumber", new
        {
            PropertyId = propertyId,
            AccountNumberEncrypted = encryptedAccountNumber,
            AccountNumberLastFour = lastFour
        });
    }

    public async Task<byte[]?> GetEncryptedAgreementAccountNumberAsync(Guid propertyId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var rows = await db.DapperProcQueryAsync<EncryptedAgreementAccountNumberRow>("Property.PropertyAgreements_GetEncryptedAccountNumber", new
        {
            PropertyId = propertyId
        });
        return rows?.FirstOrDefault()?.AccountNumberEncrypted;
    }

    public async Task<IEnumerable<(Guid PropertyId, string AccountNumber)>> GetClearAgreementAccountNumbersAsync(Guid organizationId)
    {
        await using var db = new SqlConnection(_dbConnectionString);
        var rows = await db.DapperProcQueryAsync<ClearAgreementAccountNumberRow>("Property.PropertyAgreements_GetClearAccountNumbers", new
        {
            OrganizationId = organizationId
        });
        return (rows ?? []).Select(row => (row.PropertyId, row.AccountNumber ?? string.Empty));
    }

    private sealed class EncryptedAgreementAccountNumberRow
    {
        public byte[]? AccountNumberEncrypted { get; set; }
    }

    private sealed class ClearAgreementAccountNumberRow
    {
        public Guid PropertyId { get; set; }
        public string? AccountNumber { get; set; }
    }
}
