const BASE_URL = import.meta.env.VITE_FOOD_QR_URL ?? "http://localhost:5181";

export type MealPeriod = "Lunch" | "Dinner";

export interface FoodQrOfferListItemDto {
    id: string;
    sellerUserId: string;
    mealDate: string; // YYYY-MM-DD
    mealPeriod: MealPeriod;
    diningHall: string;
    expiresAt: string;
    status: number | string;
    createdAt: string;
}

export interface FoodQrOfferCreatedDto {
    id: string;
    sellerUserId: string;
    mealDate: string;
    mealPeriod: MealPeriod;
    status: number | string;
}

export interface FoodQrRequestCreatedDto {
    requestId: string;
    offerId: string;
    requesterUserId: string;
    status: number | string;
}

export interface FoodQrTransferredDto {
    offerId: string;
    requestId: string;
    sellerUserId: string;
    buyerUserId: string;
    mealDate: string;
    offerStatus: number | string;
}

export async function listFoodQrOffers(mealDate?: string): Promise<FoodQrOfferListItemDto[]> {
    const url = mealDate
        ? `${BASE_URL}/api/food-qr?mealDate=${encodeURIComponent(mealDate)}`
        : `${BASE_URL}/api/food-qr`;

    const res = await fetch(url);
    if (!res.ok) throw new Error(await res.text());
    return res.json();
}

export async function createFoodQrOffer(params: {
    sellerUserId: string;
    mealDate: string;
    mealPeriod: MealPeriod;
    qrImage: File;
}): Promise<FoodQrOfferCreatedDto> {
    const formData = new FormData();
    formData.append("SellerUserId", params.sellerUserId);
    formData.append("MealDate", params.mealDate);
    formData.append("MealPeriod", params.mealPeriod);
    formData.append("QrImage", params.qrImage);

    const res = await fetch(`${BASE_URL}/api/food-qr`, {
        method: "POST",
        body: formData,
    });
    if (!res.ok) throw new Error(await res.text());
    return res.json();
}

export async function createFoodQrRequest(
    offerId: string,
    requesterUserId: string
): Promise<FoodQrRequestCreatedDto> {
    const res = await fetch(`${BASE_URL}/api/food-qr/${offerId}/requests`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ requesterUserId }),
    });
    if (!res.ok) throw new Error(await res.text());
    return res.json();
}

export async function approveFoodQrRequest(
    requestId: string,
    sellerUserId: string
): Promise<FoodQrTransferredDto> {
    const res = await fetch(
        `${BASE_URL}/api/food-qr/requests/${requestId}/approve`,
        {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify({ sellerUserId }),
        }
    );
    if (!res.ok) throw new Error(await res.text());
    return res.json();
}