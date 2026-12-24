import type { ApplicationStatus } from "./api/projectApi";
import type { Tone } from "./components/ui";

export const APPLICATION_LABELS: Record<ApplicationStatus, string> = {
    Pending: "Bekliyor",
    Accepted: "Ekipte",
    Rejected: "Reddedildi",
    Removed: "Ekipten çıkarıldı",
};

export const APPLICATION_TONES: Record<ApplicationStatus, Tone> = {
    Pending: "wait",
    Accepted: "ok",
    Rejected: "bad",
    Removed: "off",
};

// "2026-12-30" → "30.12.2026"
export function formatDate(date: string) {
    return date.split("-").reverse().join(".");
}

// "React, CSS , " → ["React", "CSS"]
export function splitSkills(text: string) {
    return text
        .split(",")
        .map((skill) => skill.trim())
        .filter((skill) => skill !== "");
}
