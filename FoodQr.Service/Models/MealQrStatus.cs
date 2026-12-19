namespace FoodQr.Service.Models;

public enum MealQrOfferStatus
{
    Available,
    Transferred,
    Completed,
    Cancelled,
    Expired
}

public enum MealQrRequestStatus
{
    Pending,
    Approved,
    Rejected
}