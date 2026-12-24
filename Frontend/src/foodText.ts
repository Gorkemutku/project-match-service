import type { ComplaintReason, MealPeriod } from "./api/foodQrApi";

export const PERIOD_LABELS: Record<MealPeriod, string> = {
    Lunch: "Öğle (11.00–14.30)",
    Dinner: "Akşam (16.00–19.00)",
};

export const COMPLAINT_LABELS: Record<ComplaintReason, string> = {
    AlreadyUsed: "QR daha önce kullanılmış",
    InvalidQr: "QR geçersiz ya da sahte",
};
