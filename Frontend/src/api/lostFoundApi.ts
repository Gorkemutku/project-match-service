import { request, sendJson } from "./http";

const API_URL = `${import.meta.env.VITE_LOST_FOUND_URL ?? "http://localhost:5391"}/api/lost-found`;

export type ItemType = "Lost" | "Found";
export type ItemStatus = "Open" | "Returned";
export type ClaimStatus = "Pending" | "Accepted" | "Rejected";

export interface Item {
    id: string;
    ownerUserId: string;
    ownerName: string;
    type: ItemType;
    title: string;
    description: string;
    location: string;
    eventDate: string; // YYYY-MM-DD
    question: string | null; // Yalnızca "buldum" ilanında
    contactEmail: string | null; // Yalnızca ilan sahibine gelir
    status: ItemStatus;
    acceptsClaims: boolean;
    createdAt: string;
}

export interface NewItem {
    type: ItemType;
    title: string;
    description: string;
    location: string;
    eventDate: string;
    question: string | null;
    contactEmail: string;
}

export interface IncomingClaim {
    id: string;
    claimantUserId: string;
    claimantName: string;
    message: string;
    contactEmail: string | null; // Onaylanmadan önce null
    status: ClaimStatus;
    createdAt: string;
}

export interface MyClaim {
    id: string;
    itemId: string;
    itemType: ItemType;
    itemTitle: string;
    itemStatus: ItemStatus;
    ownerName: string;
    ownerContactEmail: string | null; // Onaylanmadan önce null
    message: string;
    status: ClaimStatus;
    createdAt: string;
}

// --- İlanlar ---

export function listItems(): Promise<Item[]> {
    return request(API_URL);
}

export function listMyItems(): Promise<Item[]> {
    return request(`${API_URL}/mine`);
}

export function getItem(id: string): Promise<Item> {
    return request(`${API_URL}/${encodeURIComponent(id)}`);
}

export function createItem(item: NewItem): Promise<Item> {
    return sendJson(API_URL, "POST", item);
}

export function setItemStatus(id: string, status: ItemStatus): Promise<Item> {
    return sendJson(`${API_URL}/${id}/status`, "PATCH", { status });
}

export function deleteItem(id: string): Promise<void> {
    return request(`${API_URL}/${id}`, { method: "DELETE" });
}

// --- Başvurular ---

export function createClaim(itemId: string, claim: { message: string; contactEmail: string }): Promise<{ id: string }> {
    return sendJson(`${API_URL}/${itemId}/claims`, "POST", claim);
}

export function listItemClaims(itemId: string): Promise<IncomingClaim[]> {
    return request(`${API_URL}/${itemId}/claims`);
}

export function listMyClaims(): Promise<MyClaim[]> {
    return request(`${API_URL}/claims/mine`);
}

export function setClaimStatus(claimId: string, status: ClaimStatus): Promise<void> {
    return sendJson(`${API_URL}/claims/${claimId}/status`, "PATCH", { status });
}

export function withdrawClaim(claimId: string): Promise<void> {
    return request(`${API_URL}/claims/${claimId}`, { method: "DELETE" });
}
