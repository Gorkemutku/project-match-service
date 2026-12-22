using System.Text.Json.Serialization;

namespace FoodQr.Service.Models;

// JSON'da 0/1 yerine "Lunch"/"Dinner" görünsün.
[JsonConverter(typeof(JsonStringEnumConverter<MealPeriod>))]
public enum MealPeriod
{
    Lunch,  // 11.00 - 14.30
    Dinner  // 16.00 - 19.00
}

public static class MealSchedule
{
    public const string DiningHall = "Merkez Yemekhane";

    private static readonly TimeZoneInfo Turkey = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    // UTC'deki bir anın Türkiye takvimindeki günü.
    public static DateOnly TurkeyDate(DateTimeOffset instant) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, Turkey).DateTime);

    // Öğünün bittiği an. PostgreSQL'e UTC yazılması gerektiği için UTC döner.
    public static DateTimeOffset EndsAt(DateOnly mealDate, MealPeriod period)
    {
        var endTime = period == MealPeriod.Lunch ? new TimeOnly(14, 30) : new TimeOnly(19, 0);
        var utc = TimeZoneInfo.ConvertTimeToUtc(mealDate.ToDateTime(endTime), Turkey);
        return new DateTimeOffset(utc);
    }
}
