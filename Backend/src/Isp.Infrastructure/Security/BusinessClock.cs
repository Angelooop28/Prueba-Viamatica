using Isp.Application.Common.Interfaces;
using Microsoft.Extensions.Options;

namespace Isp.Infrastructure.Security;

public sealed class BusinessClock : IBusinessClock
{
    private readonly TimeZoneInfo _timeZone;

    public BusinessClock(IOptions<SecuritySettings> options)
    {
        var tzId = options.Value.BusinessTimeZone;
        _timeZone = TryResolveTimeZone(tzId);
    }

    public DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, _timeZone));

    public (DateTime StartUtc, DateTime EndUtc) GetUtcRange(DateOnly from, DateOnly to)
    {
        var startLocal = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var endLocal = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

        var startUtc = TimeZoneInfo.ConvertTimeToUtc(startLocal, _timeZone);
        var endUtc = TimeZoneInfo.ConvertTimeToUtc(endLocal, _timeZone);
        return (startUtc, endUtc);
    }

    private static TimeZoneInfo TryResolveTimeZone(string tzId)
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(tzId);
        }
        catch
        {
            // Fallback to UTC-5 (SA Pacific Standard Time on Windows) when IANA id isn't mapped.
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById("SA Pacific Standard Time");
            }
            catch
            {
                return TimeZoneInfo.CreateCustomTimeZone("BusinessTz", TimeSpan.FromHours(-5), "UTC-5", "UTC-5");
            }
        }
    }
}
