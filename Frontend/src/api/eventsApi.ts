import { request, send, sendJson } from "./http";

const API_URL = `${import.meta.env.VITE_EVENTS_URL ?? "http://localhost:5491"}/api`;

export type ManagerStatus = "Pending" | "Approved" | "Rejected";
export type EventStatus = "Active" | "Cancelled";

export interface Club {
    id: string;
    name: string;
    myStatus: ManagerStatus | null; // null: bu kulüp için isteğim yok
}

export interface CampusEvent {
    id: string;
    clubId: string;
    clubName: string;
    title: string;
    description: string;
    location: string;
    startsAt: string; // UTC
    endsAt: string;
    formUrl: string | null;
    status: EventStatus;
    canManage: boolean;
    createdByName: string | null; // Yalnızca kulüp yetkilisine ve yöneticiye gelir
    createdAt: string;
}

export interface EventInput {
    title: string;
    description: string;
    location: string;
    startsAt: string;
    endsAt: string;
    formUrl: string | null;
}

export interface ClubManager {
    id: string;
    userId: string;
    userName: string;
    userEmail: string;
    status: ManagerStatus;
    createdAt: string;
}

export interface AdminClub {
    id: string;
    name: string;
    managers: ClubManager[];
}

// --- Etkinlikler ---

export function listEvents(): Promise<CampusEvent[]> {
    return request(`${API_URL}/events`);
}

export function getEvent(id: string): Promise<CampusEvent> {
    return request(`${API_URL}/events/${encodeURIComponent(id)}`);
}

export function createEvent(clubId: string, event: EventInput): Promise<CampusEvent> {
    return sendJson(`${API_URL}/clubs/${clubId}/events`, "POST", event);
}

export function updateEvent(id: string, event: EventInput): Promise<CampusEvent> {
    return sendJson(`${API_URL}/events/${id}`, "PUT", event);
}

export function setEventStatus(id: string, status: EventStatus): Promise<CampusEvent> {
    return sendJson(`${API_URL}/events/${id}/status`, "PATCH", { status });
}

// --- Kulüpler ---

export function listClubs(): Promise<Club[]> {
    return request(`${API_URL}/clubs`);
}

// request değil send: sunucu 201 döner ama gövde göndermez.
export async function requestClubManagement(clubId: string): Promise<void> {
    await send(`${API_URL}/clubs/${clubId}/managers`, { method: "POST" });
}

export function leaveClubManagement(clubId: string): Promise<void> {
    return request(`${API_URL}/clubs/${clubId}/managers/me`, { method: "DELETE" });
}

// --- Yönetici ---

export function listAdminClubs(): Promise<AdminClub[]> {
    return request(`${API_URL}/admin/clubs`);
}

export function createClub(name: string): Promise<AdminClub> {
    return sendJson(`${API_URL}/admin/clubs`, "POST", { name });
}

export function renameClub(id: string, name: string): Promise<AdminClub> {
    return sendJson(`${API_URL}/admin/clubs/${id}`, "PUT", { name });
}

export function deleteClub(id: string): Promise<void> {
    return request(`${API_URL}/admin/clubs/${id}`, { method: "DELETE" });
}

export function setManagerStatus(managerId: string, status: ManagerStatus): Promise<void> {
    return sendJson(`${API_URL}/admin/clubs/managers/${managerId}/status`, "PATCH", { status });
}

export function removeEvent(id: string): Promise<void> {
    return request(`${API_URL}/admin/events/${id}`, { method: "DELETE" });
}
