import { clearSession, getSession, readError } from "./authApi";

const BASE_URL = import.meta.env.VITE_FOOD_QR_URL ?? "http://localhost:5181";

export type MealPeriod = "Lunch" | "Dinner";
export type OfferStatus = "Available" | "Transferred" | "Completed" | "Cancelled" | "Expired";
export type ComplaintReason = "AlreadyUsed" | "InvalidQr";
export type RequestStatus = "Pending" | "Approved" | "Rejected";

export interface FoodQrOfferListItemDto {
    id: string;
    sellerUserId: string;
    sellerName: string;
    mealDate: string; // YYYY-MM-DD
    mealPeriod: MealPeriod;
    diningHall: string;
    expiresAt: string;
    status: OfferStatus;
    createdAt: string;
    sellerComplaintCount: number;
    sellerIsUntrusted: boolean;
}

export interface FoodQrOfferCreatedDto {
    id: string;
    sellerUserId: string;
    mealDate: string;
    mealPeriod: MealPeriod;
    status: OfferStatus;
}

export interface FoodQrRequestCreatedDto {
    requestId: string;
    offerId: string;
    requesterUserId: string;
    status: RequestStatus;
}

export interface FoodQrTransferredDto {
    offerId: string;
    requestId: string;
    sellerUserId: string;
    buyerUserId: string;
    mealDate: string;
    offerStatus: OfferStatus;
}

export interface MyFoodQrOfferDto {
    id: string;
    mealDate: string;
    mealPeriod: MealPeriod;
    diningHall: string;
    expiresAt: string;
    status: OfferStatus;
    requests: { id: string; requesterName: string; status: RequestStatus; createdAt: string }[];
}

export interface MyFoodQrRequestDto {
    id: string;
    offerId: string;
    sellerName: string;
    mealDate: string;
    mealPeriod: MealPeriod;
    diningHall: string;
    expiresAt: string;
    status: RequestStatus;
    offerStatus: OfferStatus;
    hasComplaint: boolean;
    canComplain: boolean;
}

// Tüm FoodQr istekleri buradan geçer: token'ı ekler, 401'de oturumu kapatır.
async function send(path: string, init: RequestInit = {}): Promise<Response> {
    const headers = new Headers(init.headers);
    const session = getSession();
    if (session) headers.set("Authorization", `Bearer ${session.accessToken}`);

    const res = await fetch(`${BASE_URL}/api/food-qr${path}`, { ...init, headers });

    if (res.status === 401) {
        clearSession();
        throw new Error("Oturumunuz sona erdi, tekrar giriş yapın.");
    }
    if (!res.ok) throw new Error(await readError(res));
    return res;
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
    const res = await send(path, init);
    // 204 No Content: işlem başarılı, gövde yok.
    return res.status === 204 ? (undefined as T) : res.json();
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

export function listMyFoodQrOffers(): Promise<MyFoodQrOfferDto[]> {
    return request("/mine");
}

export function listMyFoodQrRequests(): Promise<MyFoodQrRequestDto[]> {
    return request("/my-requests");
}

// Görsel JSON değil dosya olduğu için Blob (ham veri) olarak alınır.
export async function getFoodQrImage(offerId: string): Promise<Blob> {
    const res = await send(`/${encodeURIComponent(offerId)}/qr`);
    return res.blob();
}

export function rejectFoodQrRequest(requestId: string): Promise<void> {
    return request(`/requests/${encodeURIComponent(requestId)}/reject`, { method: "POST" });
}

export function withdrawFoodQrRequest(requestId: string): Promise<void> {
    return request(`/requests/${encodeURIComponent(requestId)}`, { method: "DELETE" });
}

export function createFoodQrComplaint(offerId: string, reason: ComplaintReason): Promise<void> {
    return request(`/${encodeURIComponent(offerId)}/complaints`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ reason }),
    });
}

export function cancelFoodQrOffer(offerId: string): Promise<void> {
    return request(`/${encodeURIComponent(offerId)}/cancel`, { method: "POST" });
}
