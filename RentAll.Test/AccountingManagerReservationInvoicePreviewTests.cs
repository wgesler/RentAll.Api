using Moq;
using RentAll.Domain.Configuration;
using RentAll.Domain.Enums;
using RentAll.Domain.Helpers;
using RentAll.Domain.Interfaces.Repositories;
using RentAll.Domain.Interfaces.Services;
using RentAll.Domain.Managers;
using RentAll.Domain.Models;
using static System.FormattableString;

namespace RentAll.Test;

public class AccountingManagerReservationInvoicePreviewTests
{
    private static readonly DateOnly Today = new(2026, 10, 15);
    private static readonly DateOnly CurrentMonth = new(Today.Year, Today.Month, 1);

    [Theory]
    [InlineData(ProrateType.FirstMonth)]
    [InlineData(ProrateType.SecondMonth)]
    public void PreviewAllScenario_7_21_2026_Through_10_31_2026_UsesMonthBoundariesForLedgerLines(ProrateType prorateType)
    {
        var arrival = new DateOnly(2026, 7, 21);
        var departure = new DateOnly(2026, 10, 31);
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            arrival,
            departure,
            prorateType,
            BillingType.Monthly,
            3000m);
        reservation.ReservationCode = "R-TEST";
        reservation.CurrentInvoiceNo = 0;

        var manager = AccountingManagerJournalEntryTestSupport.CreateLedgerLineManager();
        var billingMonths = new[]
        {
            new DateOnly(2026, 7, 1),
            new DateOnly(2026, 8, 1),
            new DateOnly(2026, 9, 1),
            new DateOnly(2026, 10, 1)
        };

        var monthBoundaryCount = 0;

        foreach (var billingMonth in billingMonths)
        {
            var monthStart = billingMonth;
            var monthEnd = new DateOnly(billingMonth.Year, billingMonth.Month, DateTime.DaysInMonth(billingMonth.Year, billingMonth.Month));

            var monthLines = manager.GetLedgerLinesByReservationIdAsync(reservation, monthStart, monthEnd, 77);
            if (monthLines.Count > 0 && monthLines.Sum(line => line.Amount) != 0)
                monthBoundaryCount++;
        }

        Assert.Equal(4, monthBoundaryCount);
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_ReturnsPreviewsWhenBillingRateIsZero()
    {
        var reservation = CreatePreviewReservation();
        reservation.BillingRate = 0m;
        var manager = CreatePreviewManager(reservation);

        var previews = await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Equal(4, previews.Count);
        Assert.Equal(new DateOnly(2026, 7, 1), previews[0].AccountingPeriod);
        Assert.Equal(new DateOnly(2026, 10, 1), previews[3].AccountingPeriod);
        Assert.All(previews, preview => Assert.Equal(0m, preview.TotalAmount));
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_ReturnsEveryBillableMonthThroughDeparture()
    {
        var reservation = CreatePreviewReservation();
        var manager = CreatePreviewManager(reservation);

        var previews = await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Equal(4, previews.Count);
        Assert.Equal(new DateOnly(2026, 7, 1), previews[0].AccountingPeriod);
        Assert.Equal(new DateOnly(2026, 8, 1), previews[1].AccountingPeriod);
        Assert.Equal(new DateOnly(2026, 9, 1), previews[2].AccountingPeriod);
        Assert.Equal(new DateOnly(2026, 10, 1), previews[3].AccountingPeriod);
    }

    [Fact]
    public async Task GetPreBillingInvoicesAsync_ReturnsOnlySelectedBillingMonth()
    {
        var reservation = CreatePreviewReservation();
        var manager = CreatePreviewManager(
            reservation,
            configureReservationRepository: repo =>
            {
                repo
                    .Setup(r => r.GetActiveReservationsByOfficeIdsAsync(
                        AccountingManagerJournalEntryTestSupport.OrganizationId,
                        AccountingManagerJournalEntryTestSupport.OfficeId.ToString()))
                    .ReturnsAsync([reservation]);
            });

        var augustOnly = await manager.GetPreBillingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            new DateOnly(2026, 8, 1),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        var julyOnly = await manager.GetPreBillingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            new DateOnly(2026, 7, 1),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Single(augustOnly);
        Assert.Equal(new DateOnly(2026, 8, 1), augustOnly[0].AccountingPeriod);
        Assert.Single(julyOnly);
        Assert.Equal(new DateOnly(2026, 7, 1), julyOnly[0].AccountingPeriod);
    }

    [Fact]
    public async Task GetPreBillingInvoicesAsync_SkipsMonthWhoseNightsAreBilled()
    {
        var reservation = CreatePreviewReservation();
        var existingAugustInvoice = CreateExistingInvoiceWithBillableCoverage(reservation, "R-PREVIEW-002", new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31));

        var manager = CreatePreviewManager(
            reservation,
            configureReservationRepository: repo =>
            {
                repo
                    .Setup(r => r.GetActiveReservationsByOfficeIdsAsync(
                        AccountingManagerJournalEntryTestSupport.OrganizationId,
                        AccountingManagerJournalEntryTestSupport.OfficeId.ToString()))
                    .ReturnsAsync([reservation]);
            },
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync([existingAugustInvoice]);
            });

        var augustPreviews = await manager.GetPreBillingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            new DateOnly(2026, 8, 1),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Empty(augustPreviews);
    }

    [Fact]
    public async Task GetPreBillingInvoicesAsync_TenantIncidentalsInvoiceDoesNotCoverCompanyNights()
    {
        var reservation = CreatePreviewReservation();
        var tenantAugustInvoice = CreateExistingInvoiceWithBillableCoverage(reservation, "R-PREVIEW-002", new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31));
        tenantAugustInvoice.InvoiceKindId = (int)InvoiceKind.TenantIncidentals;

        var manager = CreatePreviewManager(
            reservation,
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync([tenantAugustInvoice]);
            });

        var augustPreviews = await manager.GetPreBillingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            new DateOnly(2026, 8, 1),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        var preview = Assert.Single(augustPreviews);
        Assert.Equal(new DateOnly(2026, 8, 1), preview.AccountingPeriod);
        Assert.Equal((int)InvoiceKind.Standard, preview.InvoiceKindId);
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_LoadsExistingInvoicesWithIncludePaid()
    {
        var reservation = CreatePreviewReservation();
        InvoiceGetCriteria? capturedCriteria = null;

        var manager = CreatePreviewManager(
            reservation,
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .Callback<InvoiceGetCriteria>(criteria => capturedCriteria = criteria)
                    .ReturnsAsync([]);
            });

        await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.NotNull(capturedCriteria);
        Assert.True(capturedCriteria!.IncludePaid);
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_AssignsNextAvailableInvoiceCodes()
    {
        var reservation = CreatePreviewReservation();
        reservation.CurrentInvoiceNo = 4;
        var existingInvoices = new[]
        {
            CreateExistingInvoiceWithBillableCoverage(reservation, "R-PREVIEW-001", new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 21), new DateOnly(2026, 7, 31)),
            CreateExistingInvoiceWithBillableCoverage(reservation, "R-PREVIEW-002", new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31)),
            CreateExistingInvoiceWithBillableCoverage(reservation, "R-PREVIEW-003", new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 1), new DateOnly(2026, 9, 30)),
            CreateExistingInvoiceWithBillableCoverage(reservation, "R-PREVIEW-004", new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31))
        };

        var manager = CreatePreviewManager(
            reservation,
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync(existingInvoices);
            });

        var previews = await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Empty(previews);
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_SkipsUsedCodesWhenMonthsAreMissing()
    {
        var reservation = CreatePreviewReservation();
        reservation.CurrentInvoiceNo = 4;
        var existingInvoices = new[]
        {
            CreateExistingInvoiceWithBillableCoverage(reservation, "R-PREVIEW-001", new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 21), new DateOnly(2026, 7, 31)),
            CreateExistingInvoiceWithBillableCoverage(reservation, "R-PREVIEW-002", new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31)),
            CreateExistingInvoiceWithBillableCoverage(reservation, "R-PREVIEW-004", new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 1), new DateOnly(2026, 10, 31))
        };

        var manager = CreatePreviewManager(
            reservation,
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync(existingInvoices);
            });

        var previews = await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Single(previews);
        Assert.Equal(new DateOnly(2026, 9, 1), previews[0].AccountingPeriod);
        Assert.Equal("R-PREVIEW-005", previews[0].InvoiceCode);
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_SkipsNightlyCheckoutOnlyDepartureMonth()
    {
        var currentMonth = CurrentMonth;
        var arrival = currentMonth;
        var departure = currentMonth.AddMonths(3);
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            arrival,
            departure,
            ProrateType.FirstMonth,
            BillingType.Nightly,
            100m);
        reservation.ReservationCode = "R-NIGHTLY-CO";
        reservation.CurrentInvoiceNo = 0;
        reservation.OfficeName = "Test Office";

        var manager = CreatePreviewManager(reservation);

        var previews = await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Equal(3, previews.Count);
        Assert.DoesNotContain(previews, preview => preview.AccountingPeriod == new DateOnly(departure.Year, departure.Month, 1));
        Assert.Equal(currentMonth, previews[0].AccountingPeriod);
        Assert.Equal(currentMonth.AddMonths(1), previews[1].AccountingPeriod);
        Assert.Equal(currentMonth.AddMonths(2), previews[2].AccountingPeriod);
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_IncludesCheckoutDayForDailyAndMonthlyDepartureMonth()
    {
        var currentMonth = CurrentMonth;
        var arrival = currentMonth.AddMonths(-1);
        var departure = currentMonth.AddMonths(1);
        var dailyReservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            arrival,
            departure,
            ProrateType.FirstMonth,
            BillingType.Daily,
            100m);
        dailyReservation.ReservationCode = "R-DAILY-CO";
        dailyReservation.CurrentInvoiceNo = 0;
        dailyReservation.OfficeName = "Test Office";

        var monthlyReservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            arrival,
            departure,
            ProrateType.FirstMonth,
            BillingType.Monthly,
            3000m);
        monthlyReservation.ReservationCode = "R-MONTHLY-CO";
        monthlyReservation.CurrentInvoiceNo = 0;
        monthlyReservation.OfficeName = "Test Office";

        var dailyManager = CreatePreviewManager(dailyReservation);
        var monthlyManager = CreatePreviewManager(monthlyReservation);

        var dailyPreviews = await dailyManager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            dailyReservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);
        var monthlyPreviews = await monthlyManager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            monthlyReservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Contains(dailyPreviews, preview => preview.AccountingPeriod == new DateOnly(departure.Year, departure.Month, 1));
        Assert.Contains(monthlyPreviews, preview => preview.AccountingPeriod == new DateOnly(departure.Year, departure.Month, 1));
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_PlatformNightlyCheckoutOnFirst_PutsDepartureFeeOnJuneNotJuly()
    {
        var currentMonth = CurrentMonth;
        var arrival = currentMonth;
        var departure = currentMonth.AddMonths(3);
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            arrival,
            departure,
            ProrateType.FirstMonth,
            BillingType.Nightly,
            100m);
        reservation.ReservationCode = "R-PLATFORM-NIGHTLY";
        reservation.ReservationType = ReservationType.Platform;
        reservation.DepartureFee = 175m;
        reservation.CurrentInvoiceNo = 0;
        reservation.OfficeName = "Test Office";

        var manager = CreatePreviewManager(reservation);

        var previews = await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Equal(3, previews.Count);
        Assert.DoesNotContain(previews, preview => preview.AccountingPeriod == new DateOnly(departure.Year, departure.Month, 1));

        var departureFeeMonth = currentMonth.AddMonths(2);
        var departureFeePreview = Assert.Single(previews, preview => preview.AccountingPeriod == new DateOnly(departureFeeMonth.Year, departureFeeMonth.Month, 1));
        Assert.Contains(departureFeePreview.LedgerLines, line => line.Description == "Departure Fee" && line.Amount == 175m);
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_CorporateReservation_UsesCompanyContactCompanyNameNotDisplayName()
    {
        var companyId = Guid.NewGuid();
        var reservation = CreatePreviewReservation();
        reservation.ReservationType = ReservationType.Corporate;
        reservation.CompanyId = companyId;
        reservation.CompanyName = "Display Name Inc";
        reservation.ContactName = "Display Name Inc";

        var manager = CreatePreviewManager(
            reservation,
            configureContactRepository: repo =>
            {
                repo
                    .Setup(r => r.GetContactByIdsAsync(companyId, AccountingManagerJournalEntryTestSupport.OrganizationId))
                    .ReturnsAsync(new Contact
                    {
                        ContactId = companyId,
                        OrganizationId = AccountingManagerJournalEntryTestSupport.OrganizationId,
                        CompanyName = "Legal Company Name LLC",
                        DisplayName = "Display Name Inc"
                    });
            });

        var previews = await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.NotEmpty(previews);
        Assert.All(previews, preview =>
        {
            Assert.Equal("Legal Company Name LLC", preview.ResponsibleParty);
            Assert.Equal("Legal Company Name LLC", preview.ContactName);
        });
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_CorporateReservation_AddsCompanyMarkupOnEachInvoice()
    {
        var companyId = Guid.NewGuid();
        var reservation = CreatePreviewReservation();
        reservation.ReservationType = ReservationType.Corporate;
        reservation.CompanyId = companyId;

        var manager = CreatePreviewManager(
            reservation,
            configureContactRepository: repo =>
            {
                repo
                    .Setup(r => r.GetContactByIdsAsync(companyId, AccountingManagerJournalEntryTestSupport.OrganizationId))
                    .ReturnsAsync(new Contact
                    {
                        ContactId = companyId,
                        OrganizationId = AccountingManagerJournalEntryTestSupport.OrganizationId,
                        EntityType = EntityType.Company,
                        Markup = 10
                    });
            });

        var previews = await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.NotEmpty(previews);
        Assert.All(previews, preview =>
        {
            var rent = Assert.Single(preview.LedgerLines, line => line.Description.StartsWith("Rental Fee"));
            var markup = Assert.Single(preview.LedgerLines, line => line.Description == "Company Markup 10%");
            Assert.Equal(rent.CostCodeId, markup.CostCodeId);
            Assert.Equal(rent.LedgerLineDate, markup.LedgerLineDate);
            Assert.Equal(Math.Round(rent.Amount * 0.10m, 2, MidpointRounding.AwayFromZero), markup.Amount);
        });
    }

    [Fact]
    public async Task GetMissingInvoicesAsync_LoadsExistingInvoicesWithIncludePaid()
    {
        var reservation = CreatePreviewReservation();
        InvoiceGetCriteria? capturedCriteria = null;

        var manager = CreatePreviewManager(
            reservation,
            configureReservationRepository: repo =>
            {
                repo
                    .Setup(r => r.GetActiveReservationsByOfficeIdsAsync(
                        AccountingManagerJournalEntryTestSupport.OrganizationId,
                        AccountingManagerJournalEntryTestSupport.OfficeId.ToString()))
                    .ReturnsAsync([reservation]);
            },
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .Callback<InvoiceGetCriteria>(criteria => capturedCriteria = criteria)
                    .ReturnsAsync([]);
            });

        await manager.GetMissingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.NotNull(capturedCriteria);
        Assert.True(capturedCriteria!.IncludePaid);
    }

    [Fact]
    public async Task GetMissingInvoicesAsync_SkipsMonthsWithFullyPaidExistingInvoices()
    {
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            new DateOnly(2026, 6, 1),
            new DateOnly(2026, 8, 31),
            ProrateType.FirstMonth,
            BillingType.Monthly,
            3000m);
        reservation.ReservationCode = "R-PREVIEW-PAID";
        reservation.CurrentInvoiceNo = 1;
        reservation.OfficeName = "Test Office";
        var existingInvoices = new[]
        {
            CreateExistingInvoice(reservation, "R-PREVIEW-PAID-001", new DateOnly(2026, 6, 1))
        };
        existingInvoices[0].TotalAmount = 3000m;
        existingInvoices[0].PaidAmount = 3000m;

        var manager = CreatePreviewManager(
            reservation,
            configureReservationRepository: repo =>
            {
                repo
                    .Setup(r => r.GetActiveReservationsByOfficeIdsAsync(
                        AccountingManagerJournalEntryTestSupport.OrganizationId,
                        AccountingManagerJournalEntryTestSupport.OfficeId.ToString()))
                    .ReturnsAsync([reservation]);
            },
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync((InvoiceGetCriteria criteria) =>
                        criteria.IncludePaid ? existingInvoices : []);
                repo
                    .Setup(r => r.GetBilledByOrganizationAndOfficeIdsAsync(It.IsAny<Guid>(), It.IsAny<string>()))
                    .ReturnsAsync([
                        CreateBilledMismatchRow(reservation, new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 1), new DateOnly(2026, 7, 31), 31, 0),
                        CreateBilledMismatchRow(reservation, new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 1), new DateOnly(2026, 8, 31), 31, 0)
                    ]);
            });

        var previews = await manager.GetMissingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.DoesNotContain(previews, preview => preview.AccountingPeriod == new DateOnly(2026, 6, 1));
        Assert.Equal(2, previews.Count);
        Assert.Contains(previews, preview => preview.AccountingPeriod == new DateOnly(2026, 7, 1));
        Assert.Contains(previews, preview => preview.AccountingPeriod == new DateOnly(2026, 8, 1));
    }

    [Fact]
    public async Task GetMissingInvoicesAsync_DoesNotScanMonthsBeforeInvoiceStart()
    {
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            new DateOnly(2018, 3, 1),
            new DateOnly(2026, 10, 31),
            ProrateType.FirstMonth,
            BillingType.Monthly,
            3000m);
        reservation.ReservationCode = "R-OLD";
        reservation.CurrentInvoiceNo = 0;
        reservation.OfficeName = "Test Office";

        var manager = CreatePreviewManager(
            reservation,
            configureReservationRepository: repo =>
            {
                repo
                    .Setup(r => r.GetActiveReservationsByOfficeIdsAsync(
                        AccountingManagerJournalEntryTestSupport.OrganizationId,
                        AccountingManagerJournalEntryTestSupport.OfficeId.ToString()))
                    .ReturnsAsync([reservation]);
            },
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync([]);
                repo
                    .Setup(r => r.GetBilledByOrganizationAndOfficeIdsAsync(It.IsAny<Guid>(), It.IsAny<string>()))
                    .ReturnsAsync(
                        Enumerable.Range(6, 5)
                            .Select(month => CreateBilledMismatchRow(
                                reservation,
                                new DateOnly(2026, month, 1),
                                new DateOnly(2026, month, 1),
                                ReservationStayDays.LastDayOfMonth(new DateOnly(2026, month, 1)),
                                30,
                                0))
                            .ToList());
            });

        var previews = await manager.GetMissingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.NotEmpty(previews);
        Assert.All(previews, preview => Assert.True(preview.AccountingPeriod >= new DateOnly(2026, 6, 1)));
        Assert.DoesNotContain(previews, preview => preview.AccountingPeriod < new DateOnly(2026, 6, 1));
    }

    [Fact]
    public async Task GetMissingInvoicesAsync_PriorYearRentalLine_DoesNotCoverSameMonthThisYear()
    {
        var currentMonth = CurrentMonth;
        var currentMonthEnd = new DateOnly(currentMonth.Year, currentMonth.Month, DateTime.DaysInMonth(currentMonth.Year, currentMonth.Month));
        var priorMonth = currentMonth.AddYears(-1);
        var priorMonthEnd = new DateOnly(priorMonth.Year, priorMonth.Month, DateTime.DaysInMonth(priorMonth.Year, priorMonth.Month));
        var arrival = new DateOnly(priorMonth.Year, priorMonth.Month, 15);
        var departure = new DateOnly(currentMonth.AddMonths(2).Year, currentMonth.AddMonths(2).Month, DateTime.DaysInMonth(currentMonth.AddMonths(2).Year, currentMonth.AddMonths(2).Month));
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            arrival,
            departure,
            ProrateType.SecondMonth,
            BillingType.Monthly,
            3000m);
        reservation.ReservationCode = "R-YEAR";
        reservation.CurrentInvoiceNo = 1;
        reservation.OfficeName = "Test Office";
        var existingInvoice = CreateExistingInvoice(reservation, "R-YEAR-001", priorMonth);
        existingInvoice.InvoicePeriod = Invariant($"{arrival:MM/dd/yyyy} - {priorMonthEnd:MM/dd/yyyy}");
        existingInvoice.LedgerLines =
        [
            new LedgerLine
            {
                Description = Invariant($"Rental Fee ({arrival:MM/dd}-{priorMonthEnd:MM/dd})"),
                Amount = 1700m
            }
        ];

        var manager = CreatePreviewManager(
            reservation,
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync([existingInvoice]);
            },
            invoiceStart: priorMonth);

        var previews = await manager.GetMissingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        var current = Assert.Single(previews, preview => preview.AccountingPeriod == currentMonth);
        Assert.Equal(Invariant($"{currentMonth:MM/dd/yyyy} - {currentMonthEnd:MM/dd/yyyy}"), current.InvoicePeriod);
        Assert.Contains(current.LedgerLines, line => line.Description == Invariant($"Rental Fee ({currentMonth:MM/dd}-{currentMonthEnd:MM/dd})"));
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_ExtendedStay_BillsOnlyUncoveredDays()
    {
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            new DateOnly(2026, 9, 1),
            new DateOnly(2026, 9, 22),
            ProrateType.FirstMonth,
            BillingType.Monthly,
            3000m);
        reservation.ReservationCode = "R-EXTEND";
        reservation.CurrentInvoiceNo = 1;
        reservation.OfficeName = "Test Office";
        var existingInvoice = CreateExistingInvoice(reservation, "R-EXTEND-001", new DateOnly(2026, 9, 1));
        existingInvoice.InvoicePeriod = "09/01/2026 - 09/15/2026";
        existingInvoice.LedgerLines =
        [
            new LedgerLine
            {
                Description = "Rental Fee (09/01-09/15)",
                Amount = 1500m
            }
        ];

        var manager = CreatePreviewManager(
            reservation,
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync([existingInvoice]);
            });

        var previews = await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Single(previews);
        Assert.Equal(new DateOnly(2026, 9, 1), previews[0].AccountingPeriod);
        Assert.Equal("09/16/2026 - 09/22/2026", previews[0].InvoicePeriod);
        Assert.Equal(700m, previews[0].TotalAmount);
        Assert.Contains(previews[0].LedgerLines, line => line.Description == "Rental Fee (09/16-09/22)" && line.Amount == 700m);
    }

    [Fact]
    public async Task GetReservationInvoicePreviewsAsync_ExtendedStay_UsesRentalLineEndNotInvoicePeriodEnd()
    {
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            new DateOnly(2026, 8, 18),
            new DateOnly(2026, 9, 25),
            ProrateType.SecondMonth,
            BillingType.Monthly,
            3000m);
        reservation.ReservationCode = "R-000000429";
        reservation.CurrentInvoiceNo = 2;
        reservation.OfficeName = "Test Office";
        var existingInvoice = CreateExistingInvoice(reservation, "R-000000429-002", new DateOnly(2026, 9, 1));
        existingInvoice.InvoicePeriod = "09/01/2026 - 09/17/2026";
        existingInvoice.LedgerLines =
        [
            new LedgerLine
            {
                Description = "Rental Fee (08/18-09/16)",
                Amount = 5950m
            }
        ];

        var manager = CreatePreviewManager(
            reservation,
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync([existingInvoice]);
            });

        var previews = await manager.GetReservationInvoicePreviewsAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            reservation.ReservationId,
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Single(previews);
        Assert.Contains(
            previews[0].LedgerLines,
            line => line.Description == "Rental Fee (09/17-09/25)" && line.Amount > 0);
    }

    [Fact]
    public async Task GetMissingInvoicesAsync_ExtendedStay_IncludesUncoveredDaysOfCurrentMonth()
    {
        var monthStart = CurrentMonth;
        var coveredThrough = monthStart.AddDays(14);
        var departure = monthStart.AddDays(21);
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            monthStart,
            departure,
            ProrateType.FirstMonth,
            BillingType.Monthly,
            3000m);
        reservation.ReservationCode = "R-EXTEND-MISSING";
        reservation.CurrentInvoiceNo = 1;
        reservation.OfficeName = "Test Office";
        var existingInvoice = CreateExistingInvoice(reservation, "R-EXTEND-MISSING-001", monthStart);
        existingInvoice.InvoicePeriod = Invariant($"{monthStart:MM/dd/yyyy} - {coveredThrough:MM/dd/yyyy}");
        existingInvoice.LedgerLines =
        [
            new LedgerLine
            {
                Description = Invariant($"Rental Fee ({monthStart:MM/dd}-{coveredThrough:MM/dd})"),
                Amount = 2300m
            }
        ];

        var manager = CreatePreviewManager(
            reservation,
            configureReservationRepository: repo =>
            {
                repo
                    .Setup(r => r.GetActiveReservationsByOfficeIdsAsync(
                        AccountingManagerJournalEntryTestSupport.OrganizationId,
                        AccountingManagerJournalEntryTestSupport.OfficeId.ToString()))
                    .ReturnsAsync([reservation]);
            },
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync([existingInvoice]);
                repo
                    .Setup(r => r.GetBilledByOrganizationAndOfficeIdsAsync(It.IsAny<Guid>(), It.IsAny<string>()))
                    .ReturnsAsync([
                        CreateBilledMismatchRow(
                            reservation,
                            monthStart,
                            monthStart,
                            departure,
                            22,
                            15)
                    ]);
            });

        var previews = await manager.GetMissingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Single(previews);
        Assert.Equal(monthStart, previews[0].AccountingPeriod);
        Assert.Equal(Invariant($"{coveredThrough.AddDays(1):MM/dd/yyyy} - {departure:MM/dd/yyyy}"), previews[0].InvoicePeriod);
        Assert.Equal(700m, previews[0].TotalAmount);
    }

    [Fact]
    public async Task GetMissingInvoicesAsync_ExtendedStayThrough31st_CapsMonthAt30AndSkipsFirstMonthCharges()
    {
        var monthStart = CurrentMonth;
        var coveredThrough = monthStart.AddDays(14);
        var departure = new DateOnly(monthStart.Year, monthStart.Month, DateTime.DaysInMonth(monthStart.Year, monthStart.Month));
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            monthStart,
            departure,
            ProrateType.FirstMonth,
            BillingType.Monthly,
            3000m);
        reservation.ReservationCode = "R-EXTEND-31";
        reservation.CurrentInvoiceNo = 1;
        reservation.OfficeName = "Test Office";
        reservation.DepositType = DepositType.Deposit;
        reservation.Deposit = 500m;
        reservation.HasPets = true;
        reservation.PetFee = 75m;
        var existingInvoice = CreateExistingInvoice(reservation, "R-EXTEND-31-001", monthStart);
        existingInvoice.InvoicePeriod = Invariant($"{monthStart:MM/dd/yyyy} - {coveredThrough:MM/dd/yyyy}");
        existingInvoice.LedgerLines =
        [
            new LedgerLine
            {
                Description = Invariant($"Rental Fee ({monthStart:MM/dd}-{coveredThrough:MM/dd})"),
                Amount = 1500m
            },
            new LedgerLine { Description = "Security Deposit", Amount = 500m },
            new LedgerLine { Description = "Pet Fee", Amount = 75m }
        ];

        var gapStart = coveredThrough.AddDays(1);
        var calendarGapDays = departure.DayNumber - gapStart.DayNumber + 1;
        var expectedDays = Math.Min(calendarGapDays, 30 - 15);
        var expectedRent = 3000m / 30m * expectedDays;

        var manager = CreatePreviewManager(
            reservation,
            configureReservationRepository: repo =>
            {
                repo
                    .Setup(r => r.GetActiveReservationsByOfficeIdsAsync(
                        AccountingManagerJournalEntryTestSupport.OrganizationId,
                        AccountingManagerJournalEntryTestSupport.OfficeId.ToString()))
                    .ReturnsAsync([reservation]);
            },
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync([existingInvoice]);
                repo
                    .Setup(r => r.GetBilledByOrganizationAndOfficeIdsAsync(It.IsAny<Guid>(), It.IsAny<string>()))
                    .ReturnsAsync([
                        CreateBilledMismatchRow(
                            reservation,
                            monthStart,
                            monthStart,
                            departure,
                            calendarGapDays + 15,
                            15)
                    ]);
            });

        var previews = await manager.GetMissingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.Single(previews);
        Assert.Equal(Invariant($"{gapStart:MM/dd/yyyy} - {departure:MM/dd/yyyy}"), previews[0].InvoicePeriod);
        Assert.Contains(previews[0].LedgerLines, line => line.Description == Invariant($"Rental Fee ({gapStart:MM/dd}-{departure:MM/dd})") && line.Amount == expectedRent);
        Assert.DoesNotContain(previews[0].LedgerLines, line => line.Description == "Security Deposit");
        Assert.DoesNotContain(previews[0].LedgerLines, line => line.Description == "Pet Fee");
        Assert.Equal(expectedRent, previews[0].TotalAmount);
    }

    [Fact]
    public async Task GetMissingInvoicesAsync_FirstThirtyDayLineCrossingIntoAugust_DoesNotRebillAugustSlice()
    {
        var arrival = new DateOnly(2026, 7, 11);
        var firstThirtyEnd = arrival.AddDays(29);
        var departure = new DateOnly(2026, 9, 30);
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            arrival,
            departure,
            ProrateType.SecondMonth,
            BillingType.Monthly,
            3000m);
        reservation.ReservationCode = "STL-000411";
        reservation.CurrentInvoiceNo = 1;
        reservation.OfficeName = "Test Office";
        var existingInvoice = CreateExistingInvoice(reservation, "STL-000411-001", new DateOnly(2026, 7, 1));
        existingInvoice.InvoicePeriod = Invariant($"{arrival:MM/dd/yyyy} - {firstThirtyEnd:MM/dd/yyyy}");
        existingInvoice.LedgerLines =
        [
            new LedgerLine
            {
                Description = Invariant($"Rental Fee ({arrival:MM/dd}-{firstThirtyEnd:MM/dd})"),
                Amount = 3000m
            }
        ];

        var manager = CreatePreviewManager(
            reservation,
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync([existingInvoice]);
            });

        var previews = await manager.GetMissingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        var august = previews.SingleOrDefault(preview => preview.AccountingPeriod == new DateOnly(2026, 8, 1));
        Assert.NotNull(august);
        Assert.DoesNotContain(
            august!.LedgerLines,
            line => line.Description != null && line.Description.Contains("08/01", StringComparison.Ordinal));
        Assert.Contains(
            august.LedgerLines,
            line => line.Description == "Rental Fee (08/10-08/31)");
    }

    [Fact]
    public async Task GetMissingInvoicesAsync_PaidFirstThirtyDaysThroughAugust9_OmitsAugustRow()
    {
        var arrival = new DateOnly(2026, 7, 11);
        var departure = new DateOnly(2026, 8, 9);
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            arrival,
            departure,
            ProrateType.SecondMonth,
            BillingType.Monthly,
            5200m);
        reservation.ReservationCode = "R-000000411";
        reservation.CurrentInvoiceNo = 1;
        reservation.OfficeName = "St Louis";
        var existingInvoice = CreateExistingInvoice(reservation, "R-000000411-001", new DateOnly(2026, 7, 1));
        existingInvoice.InvoiceDate = new DateOnly(2026, 7, 1);
        existingInvoice.TotalAmount = 5850m;
        existingInvoice.PaidAmount = 5850m;
        existingInvoice.LedgerLines =
        [
            new LedgerLine { Description = "Rental Fee (07/11-08/09)", Amount = 5850m },
            new LedgerLine { Description = "Check 07/11-07/31", Amount = 4095m },
            new LedgerLine { Description = "Check 08/01-08/09", Amount = 1755m }
        ];

        var manager = CreatePreviewManager(
            reservation,
            invoiceStart: new DateOnly(2026, 8, 1),
            configureAccountingRepository: repo =>
            {
                repo
                    .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
                    .ReturnsAsync([existingInvoice]);
            });

        var previews = await manager.GetMissingInvoicesAsync(
            AccountingManagerJournalEntryTestSupport.OrganizationId,
            AccountingManagerJournalEntryTestSupport.OfficeId.ToString(),
            AccountingManagerJournalEntryTestSupport.CurrentUser);

        Assert.DoesNotContain(previews, preview => preview.AccountingPeriod.Month == 8);
    }

    private static Invoice CreateExistingInvoice(Reservation reservation, string invoiceCode, DateOnly accountingPeriod)
        => new()
        {
            InvoiceId = Guid.NewGuid(),
            OrganizationId = reservation.OrganizationId,
            OfficeId = reservation.OfficeId,
            ReservationId = reservation.ReservationId,
            ReservationCode = reservation.ReservationCode,
            InvoiceCode = invoiceCode,
            AccountingPeriod = accountingPeriod,
            IsActive = true
        };

    private static Invoice CreateExistingInvoiceWithBillableCoverage(
        Reservation reservation,
        string invoiceCode,
        DateOnly accountingPeriod,
        DateOnly coveredStart,
        DateOnly coveredEnd)
    {
        var invoice = CreateExistingInvoice(reservation, invoiceCode, accountingPeriod);
        invoice.InvoicePeriod = Invariant($"{coveredStart:MM/dd/yyyy} - {coveredEnd:MM/dd/yyyy}");
        invoice.LedgerLines =
        [
            new LedgerLine
            {
                Description = Invariant($"Rental Fee ({coveredStart:MM/dd}-{coveredEnd:MM/dd})"),
                Amount = 1m
            }
        ];
        return invoice;
    }

    private static Billed CreateBilledMismatchRow(
        Reservation reservation,
        DateOnly monthStart,
        DateOnly periodStart,
        DateOnly periodEnd,
        int daysStayed,
        int daysBilled)
        => new()
        {
            OrganizationId = reservation.OrganizationId,
            OfficeId = reservation.OfficeId,
            ReservationId = reservation.ReservationId,
            ReservationCode = reservation.ReservationCode ?? string.Empty,
            StartDate = reservation.ArrivalDate,
            EndDate = reservation.DepartureDate,
            InvoiceStart = new DateOnly(2026, 6, 1),
            BillingType = reservation.BillingType,
            MonthStart = monthStart,
            MonthEnd = ReservationStayDays.LastDayOfMonth(monthStart),
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            DaysStayed = daysStayed,
            DaysBilled = daysBilled
        };

    private static Reservation CreatePreviewReservation()
    {
        var reservation = AccountingManagerJournalEntryTestSupport.CreateReservation(
            new DateOnly(2026, 7, 21),
            new DateOnly(2026, 10, 31),
            ProrateType.FirstMonth,
            BillingType.Monthly,
            3000m);
        reservation.ReservationCode = "R-PREVIEW";
        reservation.CurrentInvoiceNo = 0;
        reservation.OfficeName = "Test Office";
        return reservation;
    }

    private static AccountingManager CreatePreviewManager(
        Reservation reservation,
        Action<Mock<IReservationRepository>>? configureReservationRepository = null,
        Action<Mock<IAccountingRepository>>? configureAccountingRepository = null,
        Action<Mock<IContactRepository>>? configureContactRepository = null,
        DateOnly? invoiceStart = null)
    {
        var accountingRepository = new Mock<IAccountingRepository>();
        accountingRepository
            .Setup(r => r.GetInvoicesAsync(It.IsAny<InvoiceGetCriteria>()))
            .ReturnsAsync([]);
        accountingRepository
            .Setup(r => r.GetCostCodesByOfficeIdAsync(AccountingManagerJournalEntryTestSupport.OrganizationId, AccountingManagerJournalEntryTestSupport.OfficeId))
            .ReturnsAsync([
                new CostCode
                {
                    CostCodeId = AccountingManagerJournalEntryTestSupport.RentalCostCodeId,
                    OrganizationId = AccountingManagerJournalEntryTestSupport.OrganizationId,
                    OfficeId = AccountingManagerJournalEntryTestSupport.OfficeId,
                    Code = "4000",
                    Description = "Rent",
                    TransactionType = TransactionType.ChargeProrate,
                    IsActive = true
                }
            ]);
        accountingRepository
            .Setup(r => r.GetChartOfAccountsByOfficeIdAsync(AccountingManagerJournalEntryTestSupport.OrganizationId, AccountingManagerJournalEntryTestSupport.OfficeId))
            .ReturnsAsync([]);
        accountingRepository
            .Setup(r => r.GetBankCardsByOfficeIdAsync(AccountingManagerJournalEntryTestSupport.OrganizationId, AccountingManagerJournalEntryTestSupport.OfficeId))
            .ReturnsAsync([]);
        var billedRowsByReservationId = new Dictionary<Guid, List<Billed>>();
        accountingRepository
            .Setup(r => r.ReplaceBilledMonthlyRowsForReservationAsync(
                It.IsAny<Guid>(),
                It.IsAny<Guid>(),
                It.IsAny<IReadOnlyList<Billed>>()))
            .Callback<Guid, Guid, IReadOnlyList<Billed>>((_, reservationId, rows) =>
            {
                billedRowsByReservationId[reservationId] = rows.ToList();
            })
            .Returns(Task.CompletedTask);
        accountingRepository
            .Setup(r => r.DeleteBilledByOrganizationAndOfficeIdsExceptReservationsAsync(
                It.IsAny<Guid>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyCollection<Guid>>()))
            .Returns(Task.CompletedTask);
        accountingRepository
            .Setup(r => r.GetBilledByReservationIdAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ReturnsAsync((Guid _, Guid reservationId) =>
                billedRowsByReservationId.TryGetValue(reservationId, out var rows)
                    ? rows
                    : []);
        accountingRepository
            .Setup(r => r.GetBilledByOrganizationAndOfficeIdsAsync(It.IsAny<Guid>(), It.IsAny<string>()))
            .Returns((Guid _, string _) =>
                Task.FromResult(billedRowsByReservationId.Values.SelectMany(rows => rows).ToList()));
        configureAccountingRepository?.Invoke(accountingRepository);

        var organizationRepository = new Mock<IOrganizationRepository>();
        organizationRepository
            .Setup(r => r.GetOfficeByIdAsync(AccountingManagerJournalEntryTestSupport.OfficeId, AccountingManagerJournalEntryTestSupport.OrganizationId))
            .ReturnsAsync(new Office
            {
                OrganizationId = AccountingManagerJournalEntryTestSupport.OrganizationId,
                OfficeId = AccountingManagerJournalEntryTestSupport.OfficeId,
                FurnishedRentChargeCcId = AccountingManagerJournalEntryTestSupport.RentalCostCodeId,
                UnfurnishedRentChargeCcId = AccountingManagerJournalEntryTestSupport.RentalCostCodeId
            });
        var invoiceStartDate = invoiceStart ?? new DateOnly(2026, 6, 1);
        var accountingOffice = new AccountingOffice
        {
            OrganizationId = AccountingManagerJournalEntryTestSupport.OrganizationId,
            OfficeId = AccountingManagerJournalEntryTestSupport.OfficeId,
            StartMonth = 1,
            StartYear = 2026,
            InvoiceStartMonth = invoiceStartDate.Month,
            InvoiceStartYear = invoiceStartDate.Year
        };
        organizationRepository
            .Setup(r => r.GetAccountingOfficeByIdAsync(AccountingManagerJournalEntryTestSupport.OrganizationId, AccountingManagerJournalEntryTestSupport.OfficeId))
            .ReturnsAsync(accountingOffice);
        organizationRepository
            .Setup(r => r.GetAccountingOfficesByOfficeIdsAsync(
                AccountingManagerJournalEntryTestSupport.OrganizationId,
                It.IsAny<string>()))
            .ReturnsAsync([accountingOffice]);

        var propertyRepository = new Mock<IPropertyRepository>();
        propertyRepository
            .Setup(r => r.GetPropertyByIdAsync(AccountingManagerJournalEntryTestSupport.PropertyId, AccountingManagerJournalEntryTestSupport.OrganizationId))
            .ReturnsAsync(new Property
            {
                PropertyId = AccountingManagerJournalEntryTestSupport.PropertyId,
                OrganizationId = AccountingManagerJournalEntryTestSupport.OrganizationId,
                Unfurnished = false
            });

        var reservationRepository = new Mock<IReservationRepository>();
        reservationRepository
            .Setup(r => r.GetReservationByIdAsync(reservation.ReservationId, AccountingManagerJournalEntryTestSupport.OrganizationId))
            .ReturnsAsync(reservation);
        reservationRepository
            .Setup(r => r.GetActiveReservationsByOfficeIdsAsync(
                AccountingManagerJournalEntryTestSupport.OrganizationId,
                AccountingManagerJournalEntryTestSupport.OfficeId.ToString()))
            .ReturnsAsync([reservation]);
        configureReservationRepository?.Invoke(reservationRepository);

        var contactRepository = new Mock<IContactRepository>();
        configureContactRepository?.Invoke(contactRepository);

        return new AccountingManager(
            organizationRepository.Object,
            propertyRepository.Object,
            accountingRepository.Object,
            maintenanceRepository: null!,
            reservationRepository.Object,
            journalEntryRepository: null!,
            organizationManager: null!,
            contactRepository.Object,
            new EnabledFeatureFlagService(),
            healthRepository: null!,
            timeProvider: new FixedTimeProvider(Today));
    }

    private sealed class EnabledFeatureFlagService : IFeatureFlagService
    {
        public IReadOnlyDictionary<string, bool> GetAll()
            => new Dictionary<string, bool> { [FeatureFlagKeys.Accounting] = true };

        public bool IsEnabled(string featureName) => true;

        public Task<bool> IsEnabledAsync(string featureName, Guid organizationId, CancellationToken cancellationToken = default)
            => Task.FromResult(true);

        public void Set(string featureName, bool enabled)
        {
        }
    }
}
