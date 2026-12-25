import type { ListingCategory, ListingType, RequestStatus } from "./api/sharingApi";
import type { Tone } from "./components/ui";

export const TYPE_LABELS: Record<ListingType, string> = {
    Offer: "Veriyorum",
    Wanted: "Arıyorum",
};

export const TYPE_TONES: Record<ListingType, Tone> = {
    Offer: "ok",
    Wanted: "wait",
};

export const CATEGORY_LABELS: Record<ListingCategory, string> = {
    Book: "Kitap",
    Electronics: "Elektronik",
    CourseMaterial: "Ders malzemesi",
    Other: "Diğer",
};

export const CATEGORIES = Object.keys(CATEGORY_LABELS) as ListingCategory[];

export const REQUEST_LABELS: Record<RequestStatus, string> = {
    Pending: "Bekliyor",
    Accepted: "Seçildi",
    Rejected: "Reddedildi",
};

export const REQUEST_TONES: Record<RequestStatus, Tone> = {
    Pending: "wait",
    Accepted: "ok",
    Rejected: "bad",
};
