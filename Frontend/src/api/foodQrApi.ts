import { request, send, sendJson } from "./http";

const SERVICE_URL = import.meta.env.VITE_FOOD_QR_URL ?? "http://localhost:5181";
const API_URL = `${SERVICE_URL}/api/food-qr`;
const COMPLAINTS_URL = `${SERVICE_URL}/api/admin/complaints`;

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

export function listFoodQrOffers(mealDate?: string): Promise<FoodQrOfferListItemDto[]> {
    return request(mealDate ? `${API_URL}?mealDate=${encodeURIComponent(mealDate)}` : API_URL);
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

    return request(API_URL, { method: "POST", body: formData });
}

export function createFoodQrRequest(offerId: string): Promise<FoodQrRequestCreatedDto> {
    return request(`${API_URL}/${encodeURIComponent(offerId)}/requests`, { method: "POST" });
}

export function approveFoodQrRequest(requestId: string): Promise<FoodQrTransferredDto> {
    return request(`${API_URL}/requests/${encodeURIComponent(requestId)}/approve`, { method: "POST" });
}

export function listMyFoodQrOffers(): Promise<MyFoodQrOfferDto[]> {
    return request(`${API_URL}/mine`);
}

export function listMyFoodQrRequests(): Promise<MyFoodQrRequestDto[]> {
    return request(`${API_URL}/my-requests`);
}

// Görsel JSON değil dosya olduğu için Blob (ham veri) olarak alınır.
export async function getFoodQrImage(offerId: string): Promise<Blob> {
    const res = await send(`${API_URL}/${encodeURIComponent(offerId)}/qr`);
    return res.blob();
}

export function rejectFoodQrRequest(requestId: string): Promise<void> {
    return request(`${API_URL}/requests/${encodeURIComponent(requestId)}/reject`, { method: "POST" });
}

export function withdrawFoodQrRequest(requestId: string): Promise<void> {
    return request(`${API_URL}/requests/${encodeURIComponent(requestId)}`, { method: "DELETE" });
}

export function createFoodQrComplaint(offerId: string, reason: ComplaintReason): Promise<void> {
    return sendJson(`${API_URL}/${encodeURIComponent(offerId)}/complaints`, "POST", { reason });
}

export function cancelFoodQrOffer(offerId: string): Promise<void> {
    return request(`${API_URL}/${encodeURIComponent(offerId)}/cancel`, { method: "POST" });
}

// --- Yönetici ---

export interface AdminComplaint {
    id: string;
    sellerName: string;
    reporterName: string;
    reason: ComplaintReason;
    mealDate: string;
    mealPeriod: MealPeriod;
    createdAt: string;
    dismissedAt: string | null; // Doluysa yönetici geçersiz saymış
    dismissedByName: string | null;
    sellerComplaintCount: number; // Yalnızca geçerli şikayetler
    sellerIsUntrusted: boolean;
}

export function listComplaints(): Promise<AdminComplaint[]> {
    return request(COMPLAINTS_URL);
}

export function setComplaintDismissed(id: string, isDismissed: boolean): Promise<void> {
    return sendJson(`${COMPLAINTS_URL}/${encodeURIComponent(id)}/status`, "PATCH", { isDismissed });
}
