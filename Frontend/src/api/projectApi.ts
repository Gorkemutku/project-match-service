import { request, sendJson } from "./http";

const API_URL = `${import.meta.env.VITE_PROJECT_MATCH_URL ?? "http://localhost:5291"}/api`;
const POSTS_URL = `${API_URL}/projects-posts`;
const APPLICATIONS_URL = `${API_URL}/project-applications`;
const PROFILES_URL = `${API_URL}/profiles`;

export type ProjectStatus = "Open" | "Closed";
export type ApplicationStatus = "Pending" | "Accepted" | "Rejected" | "Removed";

export interface ProjectRole {
    id: string;
    title: string;
    requiredSkills: string[];
    capacity: number;
    acceptedCount: number;
    isClosed: boolean;
    acceptsApplications: boolean;
}

export interface ProjectPost {
    id: string;
    ownerUserId: string;
    ownerName: string;
    title: string;
    competitionOrTopic: string;
    description: string;
    contactEmail: string | null; // Yalnızca ilan sahibine gelir
    applicationDeadline: string | null; // YYYY-MM-DD
    acceptsApplications: boolean;
    roles: ProjectRole[];
    status: ProjectStatus;
    createdAt: string;
}

export interface NewProjectPost {
    title: string;
    competitionOrTopic: string;
    description: string;
    contactEmail: string;
    applicationDeadline: string | null;
    roles: { title: string; requiredSkills: string[]; capacity: number }[];
}

export interface IncomingApplication {
    id: string;
    roleId: string;
    roleTitle: string;
    applicantUserId: string;
    applicantName: string;
    message: string;
    contactEmail: string | null; // Kabul edilmeden önce null
    status: ApplicationStatus;
    createdAt: string;
}

export interface MyApplication {
    id: string;
    postId: string;
    postTitle: string;
    roleId: string;
    roleTitle: string;
    ownerName: string;
    ownerContactEmail: string | null; // Kabul edilmeden önce null
    message: string;
    status: ApplicationStatus;
    createdAt: string;
}

export interface Profile {
    userId: string;
    fullName: string;
    department: string;
    skills: string[];
    about: string;
}

// --- İlanlar ---

export function listProjects(): Promise<ProjectPost[]> {
    return request(POSTS_URL);
}

export function getProject(postId: string): Promise<ProjectPost> {
    return request(`${POSTS_URL}/${encodeURIComponent(postId)}`);
}

export function createProject(post: NewProjectPost): Promise<ProjectPost> {
    return sendJson(POSTS_URL, "POST", post);
}

export function setProjectStatus(postId: string, status: ProjectStatus): Promise<ProjectPost> {
    return sendJson(`${POSTS_URL}/${postId}/status`, "PATCH", { status });
}

export function setRoleClosed(postId: string, roleId: string, isClosed: boolean): Promise<ProjectPost> {
    return sendJson(`${POSTS_URL}/${postId}/roles/${roleId}/status`, "PATCH", { isClosed });
}

export function deleteProject(postId: string): Promise<void> {
    return request(`${POSTS_URL}/${postId}`, { method: "DELETE" });
}

// --- Başvurular ---

export function applyToRole(
    postId: string,
    roleId: string,
    application: { message: string; contactEmail: string }
): Promise<{ id: string }> {
    return sendJson(`${POSTS_URL}/${postId}/roles/${roleId}/applications`, "POST", application);
}

export function listProjectApplications(postId: string): Promise<IncomingApplication[]> {
    return request(`${POSTS_URL}/${postId}/applications`);
}

export function listMyApplications(): Promise<MyApplication[]> {
    return request(`${APPLICATIONS_URL}/mine`);
}

export function acceptApplication(id: string): Promise<void> {
    return request(`${APPLICATIONS_URL}/${id}/accept`, { method: "POST" });
}

export function rejectApplication(id: string): Promise<void> {
    return request(`${APPLICATIONS_URL}/${id}/reject`, { method: "POST" });
}

export function removeMember(id: string): Promise<void> {
    return request(`${APPLICATIONS_URL}/${id}/remove`, { method: "POST" });
}

// Bekleyen başvuruyu geri çeker; kabul edilmişse projeden ayrılır.
export function withdrawOrLeave(id: string): Promise<void> {
    return request(`${APPLICATIONS_URL}/${id}`, { method: "DELETE" });
}

// --- Profil ---

export function getMyProfile(): Promise<Profile> {
    return request(`${PROFILES_URL}/me`);
}

export function getProfile(userId: string): Promise<Profile> {
    return request(`${PROFILES_URL}/${encodeURIComponent(userId)}`);
}

export function updateMyProfile(profile: Pick<Profile, "department" | "skills" | "about">): Promise<Profile> {
    return sendJson(`${PROFILES_URL}/me`, "PUT", profile);
}
