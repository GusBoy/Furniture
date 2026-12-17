using System.Data.Common;
using FilterApp.Application;
using FilterApp.Web.Analytics;
using FilterApp.Web.Auth;
using FilterApp.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OrangeFilters.Analytics.Reports;

namespace FilterApp.Web.Controllers;

/// <summary>
/// The store owner's Analytics tab (task 5.4): the console's store screens in English, for the store of the session only.
/// Nothing in the address names a store; a store, store_hash or ID in the query is never read.
/// </summary>
[Authorize]
[Route("analytics")]
public sealed partial class AnalyticsController(IOwnerAnalytics analytics, ILogger<AnalyticsController> logger) : Controller
{
    internal const string NotConnected = "Analytics is not connected for this app yet.";
    internal const string NoData = "No analytics for this store yet. Numbers appear the day after shoppers use the filter.";
    internal const string Unavailable = "Analytics is unavailable right now. Your filter settings are not affected.";
    internal const string BadPeriod = "This period cannot be shown: pick a start and an end, at most a year apart.";

    [HttpGet("{screen?}")]
    public async Task<IActionResult> Index(string? screen, [FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] int? category,
        CancellationToken cancellationToken)
    {
        screen ??= OwnerReports.Overview;
        if (StoreSessionPrincipal.StoreOf(User) is not { } store)
        {
            return Unauthorized();
        }

        if (!OwnerReports.Screens.Contains(screen, StringComparer.Ordinal))
        {
            return NotFound();
        }

        if (!analytics.IsConnected)
        {
            return Tab(StatusCodes.Status200OK, screen, null, NotConnected);
        }

        try
        {
            var page = await analytics.PageAsync(store, screen, from, to, category, cancellationToken).ConfigureAwait(false);
            return Tab(StatusCodes.Status200OK, screen, page, page is null ? NoData : null);
        }
        catch (ArgumentOutOfRangeException)
        {
            return Tab(StatusCodes.Status400BadRequest, screen, null, BadPeriod);
        }
        catch (DbException e)
        {
            LogUnavailable(logger, e, store.Value);
            return Tab(StatusCodes.Status503ServiceUnavailable, screen, null, Unavailable);
        }
    }

    private ViewResult Tab(int status, string screen, OwnerPage? page, string? message)
    {
        Response.StatusCode = status;
        return View("Index", new AnalyticsTabViewModel(screen, page, message));
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The analytics tab of store {Store} could not read the analytics database")]
    private static partial void LogUnavailable(ILogger logger, Exception exception, string store);
}
