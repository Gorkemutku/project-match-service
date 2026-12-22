import { clearSession, getSession, readError } from "./authApi";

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

// Tüm FoodQr istekleri buradan geçer: token'ı ekler, 401'de oturumu kapatır.
async function request<T>(path: string, init: RequestInit = {}): Promise<T> {
    const headers = new Headers(init.headers);
    const session = getSession();
    if (session) headers.set("Authorization", `Bearer ${session.accessToken}`);

    const res = await fetch(`${BASE_URL}/api/food-qr${path}`, { ...init, headers });

    if (res.status === 401) {
        clearSession();
        throw new Error("Oturumunuz sona erdi, tekrar giriş yapın.");
    }
    if (!res.ok) throw new Error(await readError(res));
    return res.json();
}

export function listFoodQrOffers(mealDate?: string): Promise<FoodQrOfferListItemDto[]> {
    return request(mealDate ? `?mealDate=${encodeURIComponent(mealDate)}` : "");
}

export function createFoodQrOffer(params: {
    mealDate: string;
    mealPeriod: MealPeriod;
    qrImage: File;
}): Promise<FoodQrOfferCreatedDto> {
    const formData = new FormData();
    formData.append("MealDate", params.mealDate);
    formData.append("MealPeriod", params.mealPeriod);
    formData.append("QrImage", params.qrImage);

    return request("", { method: "POST", body: formData });
}

export function createFoodQrRequest(offerId: string): Promise<FoodQrRequestCreatedDto> {
    return request(`/${encodeURIComponent(offerId)}/requests`, { method: "POST" });
}

export function approveFoodQrRequest(requestId: string): Promise<FoodQrTransferredDto> {
    return request(`/requests/${encodeURIComponent(requestId)}/approve`, { method: "POST" });
}
