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

    public static DateTimeOffset StartsAt(DateOnly mealDate, MealPeriod period) =>
        ToUtc(mealDate, period == MealPeriod.Lunch ? new TimeOnly(11, 0) : new TimeOnly(16, 0));

    public static DateTimeOffset EndsAt(DateOnly mealDate, MealPeriod period) =>
        ToUtc(mealDate, period == MealPeriod.Lunch ? new TimeOnly(14, 30) : new TimeOnly(19, 0));

    // PostgreSQL'e UTC yazılması gerektiği için Türkiye saatini UTC'ye çevirir.
    private static DateTimeOffset ToUtc(DateOnly date, TimeOnly time) =>
        new(TimeZoneInfo.ConvertTimeToUtc(date.ToDateTime(time), Turkey));
}
