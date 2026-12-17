using Shipper.Application.Rates;
using Shipper.Tests.Fakes;

namespace Shipper.Tests.Application;

public sealed class DispatchClockTests
{
    [Fact]
    public void Dispatch_is_now_plus_the_dispatch_days_in_the_shop_time_zone()
    {
        var clock = new DispatchClock(new ManualTimeProvider(new DateTimeOffset(2026, 12, 17, 20, 30, 0, TimeSpan.Zero)), Opt.Of(Sites.Furniture()));

        var moment = clock.DispatchMoment();

        Assert.Equal(new DateTimeOffset(2026, 12, 20, 15, 30, 0, TimeSpan.FromHours(-5)), moment);
        Assert.Equal(TimeSpan.FromHours(-5), moment.Offset);
        Assert.Equal("2026-12-20T15:30:00-05:00", DispatchClock.Format(moment));
    }
}
