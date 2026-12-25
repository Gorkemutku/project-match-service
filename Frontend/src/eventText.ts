import type { ManagerStatus } from "./api/eventsApi";
import type { Tone } from "./components/ui";

const TIME_ZONE = "Europe/Istanbul";

export const MANAGER_LABELS: Record<ManagerStatus, string> = {
    Pending: "Onay bekliyor",
    Approved: "Yetkili",
    Rejected: "Yetki verilmedi",
};

export const MANAGER_TONES: Record<ManagerStatus, Tone> = {
    Pending: "wait",
    Approved: "ok",
    Rejected: "bad",
};

// Sunucudan gelen UTC saat → "30 Aralık 2026 Çarşamba 18:00 – 20:00" (Türkiye saati)
export function formatEventTime(startsAt: string, endsAt: string) {
    const day = (value: string) =>
        new Date(value).toLocaleDateString("tr-TR", {
            timeZone: TIME_ZONE,
            day: "numeric",
            month: "long",
            year: "numeric",
            weekday: "long",
        });
    const hour = (value: string) =>
        new Date(value).toLocaleTimeString("tr-TR", { timeZone: TIME_ZONE, hour: "2-digit", minute: "2-digit" });

    const endDay = day(startsAt) === day(endsAt) ? "" : `${day(endsAt)} `;
    return `${day(startsAt)} ${hour(startsAt)} – ${endDay}${hour(endsAt)}`;
}

// UTC saat → form alanının beklediği "2026-12-30T18:00" (Türkiye saati)
export function toTimeInput(value: string | Date) {
    return new Date(value)
        .toLocaleString("sv-SE", { timeZone: TIME_ZONE, dateStyle: "short", timeStyle: "short" })
        .replace(" ", "T");
}

// Tersi. Türkiye yıl boyu UTC+3; bilgisayarın saat dilimi yanlış olsa da doğru saat gider.
export function fromTimeInput(value: string) {
    return `${value}:00+03:00`;
}
