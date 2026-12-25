import { request, send, sendJson } from "./http";

const SERVICE_URL = import.meta.env.VITE_SHARING_URL ?? "http://localhost:5591";
const API_URL = `${SERVICE_URL}/api/listings`;

export type ListingType = "Offer" | "Wanted";
export type ListingCategory = "Book" | "Electronics" | "CourseMaterial" | "Other";
export type ListingStatus = "Open" | "Closed";
export type RequestStatus = "Pending" | "Accepted" | "Rejected";

export interface Listing {
    id: string;
    ownerUserId: string;
    ownerName: string;
    type: ListingType;
    category: ListingCategory;
    title: string;
    description: string;
    contactEmail: string | null; // Yalnızca ilan sahibine gelir
    photoId: string | null;
    status: ListingStatus;
    acceptsRequests: boolean;
    createdAt: string;
}

export interface ListingInput {
    type: ListingType; // Düzenlemede sunucu bunu dikkate almaz, tür değişmez
    category: ListingCategory;
    title: string;
    description: string;
    contactEmail: string;
}

export interface IncomingRequest {
    id: string;
    requesterUserId: string;
    requesterName: string;
    message: string;
    contactEmail: string | null; // Seçilmeden önce null
    status: RequestStatus;
    createdAt: string;
}

export interface MyRequest {
    id: string;
    listingId: string;
    listingType: ListingType;
    listingTitle: string;
    listingStatus: ListingStatus;
    ownerName: string;
    ownerContactEmail: string | null; // Seçilmeden önce null
    message: string;
    status: RequestStatus;
    createdAt: string;
}

// --- İlanlar ---

export function listListings(): Promise<Listing[]> {
    return request(API_URL);
}

export function listMyListings(): Promise<Listing[]> {
    return request(`${API_URL}/mine`);
}

export function getListing(id: string): Promise<Listing> {
    return request(`${API_URL}/${encodeURIComponent(id)}`);
}

export function createListing(listing: ListingInput): Promise<Listing> {
    return sendJson(API_URL, "POST", listing);
}

export function updateListing(id: string, listing: ListingInput): Promise<Listing> {
    return sendJson(`${API_URL}/${id}`, "PUT", listing);
}

export function setListingStatus(id: string, status: ListingStatus): Promise<Listing> {
    return sendJson(`${API_URL}/${id}/status`, "PATCH", { status });
}

export function deleteListing(id: string): Promise<void> {
    return request(`${API_URL}/${id}`, { method: "DELETE" });
}

// Yönetici uygunsuz ilanı kaldırır.
export function removeListing(id: string): Promise<void> {
    return request(`${SERVICE_URL}/api/admin/listings/${id}`, { method: "DELETE" });
}

// --- Fotoğraf ---

export async function getPhoto(photoId: string): Promise<Blob> {
    const res = await send(`${API_URL}/photos/${photoId}`);
    return res.blob();
}

// Dosya JSON'a sığmaz; FormData ile gönderilir.
export function uploadPhoto(listingId: string, photo: Blob): Promise<void> {
    const formData = new FormData();
    formData.append("photo", photo, "photo.jpg");
    return request(`${API_URL}/${listingId}/photo`, { method: "PUT", body: formData });
}

export function deletePhoto(listingId: string): Promise<void> {
    return request(`${API_URL}/${listingId}/photo`, { method: "DELETE" });
}

// --- İstekler ---

export function createRequest(
    listingId: string,
    body: { message: string; contactEmail: string }
): Promise<{ id: string }> {
    return sendJson(`${API_URL}/${listingId}/requests`, "POST", body);
}

export function listListingRequests(listingId: string): Promise<IncomingRequest[]> {
    return request(`${API_URL}/${listingId}/requests`);
}

export function listMyRequests(): Promise<MyRequest[]> {
    return request(`${API_URL}/requests/mine`);
}

export function setRequestStatus(requestId: string, status: RequestStatus): Promise<void> {
    return sendJson(`${API_URL}/requests/${requestId}/status`, "PATCH", { status });
}

export function withdrawRequest(requestId: string): Promise<void> {
    return request(`${API_URL}/requests/${requestId}`, { method: "DELETE" });
}
