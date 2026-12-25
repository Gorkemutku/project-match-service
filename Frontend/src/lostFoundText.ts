import type { ClaimStatus, ItemType } from "./api/lostFoundApi";
import type { Tone } from "./components/ui";

export const TYPE_LABELS: Record<ItemType, string> = {
    Lost: "Kayıp",
    Found: "Bulundu",
};

export const TYPE_TONES: Record<ItemType, Tone> = {
    Lost: "wait",
    Found: "ok",
};

export const CLAIM_LABELS: Record<ClaimStatus, string> = {
    Pending: "Bekliyor",
    Accepted: "Onaylandı",
    Rejected: "Reddedildi",
};

export const CLAIM_TONES: Record<ClaimStatus, Tone> = {
    Pending: "wait",
    Accepted: "ok",
    Rejected: "bad",
};
