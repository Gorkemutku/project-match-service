using System.Text.Json.Serialization;

namespace FoodQr.Service.Models;

[JsonConverter(typeof(JsonStringEnumConverter<MealQrOfferStatus>))]
public enum MealQrOfferStatus
{
    Available,
    Transferred,
    Completed,
    Cancelled,
    Expired
}

[JsonConverter(typeof(JsonStringEnumConverter<MealQrRequestStatus>))]
public enum MealQrRequestStatus
{
    Pending,
    Approved,
    Rejected
}