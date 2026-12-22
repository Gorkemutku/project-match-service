namespace ProjectMatch.Service.Models
{
    public static class TurkeyClock
    {
        private static readonly TimeZoneInfo Turkey = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

        public static DateOnly Today() =>
            DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Turkey));
    }
}
