import { useEffect, useState } from "react";
import {
    approveFoodQrRequest,
    createFoodQrOffer,
    createFoodQrRequest,
    type FoodQrOfferListItemDto,
    listFoodQrOffers,
    type MealPeriod,
} from "../api/foodQrApi";

const PERIOD_LABELS: Record<MealPeriod, string> = {
    Lunch: "Öğle (11.00–14.30)",
    Dinner: "Akşam (16.00–19.00)",
};

export function FoodQrPage() {
    const [sellerUserId, setSellerUserId] = useState<string>(crypto.randomUUID());
    const [requesterUserId, setRequesterUserId] = useState<string>(crypto.randomUUID());
    const [mealDate, setMealDate] = useState(() => {
        const d = new Date();
        d.setDate(d.getDate() + 1);
        return d.toISOString().slice(0, 10);
    });
    const [mealPeriod, setMealPeriod] = useState<MealPeriod>("Lunch");
    const [qrImage, setQrImage] = useState<File | null>(null);

    const [offers, setOffers] = useState<FoodQrOfferListItemDto[]>([]);
    const [offerId, setOfferId] = useState("");
    const [requestId, setRequestId] = useState("");
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");

    async function refreshOffers() {
        try {
            const data = await listFoodQrOffers();
            setOffers(data);
            if (!offerId && data.length > 0) {
                setOfferId(data[0].id);
            }
        } catch (err) {
            setError(err instanceof Error ? err.message : "İlanlar alınamadı.");
        }
    }

    useEffect(() => {
        refreshOffers();
    }, []);

    async function handleCreate(e: React.FormEvent) {
        e.preventDefault();
        setError("");
        setMessage("");
        if (!qrImage) return setError("Önce QR görseli seç.");

        try {
            const created = await createFoodQrOffer({ sellerUserId, mealDate, mealPeriod, qrImage });
            setOfferId(created.id);
            setMessage(`İlan açıldı: ${created.id}`);
            await refreshOffers();
        } catch (err) {
            setError(err instanceof Error ? err.message : "İlan açılamadı.");
        }
    }

    async function handleRequest() {
        setError("");
        setMessage("");
        if (!offerId) return setError("Offer ID yok.");

        try {
            const createdReq = await createFoodQrRequest(offerId, requesterUserId);
            setRequestId(createdReq.requestId);
            setMessage(`Talep oluşturuldu: ${createdReq.requestId}`);
        } catch (err) {
            setError(err instanceof Error ? err.message : "Talep gönderilemedi.");
        }
    }

    async function handleApprove() {
        setError("");
        setMessage("");
        if (!requestId) return setError("Request ID yok.");

        try {
            const transferred = await approveFoodQrRequest(requestId, sellerUserId);
            setMessage(
                `Onaylandı — OfferStatus: ${transferred.offerStatus}, BuyerUserId: ${transferred.buyerUserId}`
            );
            await refreshOffers();
        } catch (err) {
            setError(err instanceof Error ? err.message : "Onay başarısız.");
        }
    }

    return (
        <div style={{ maxWidth: 720, margin: "2rem auto", display: "grid", gap: 20 }}>
            <h1>CampusBite — Yemek QR Devri</h1>

            <form onSubmit={handleCreate} style={{ display: "grid", gap: 10 }}>
                <input
                    value={sellerUserId}
                    onChange={(e) => setSellerUserId(e.target.value)}
                    placeholder="SellerUserId"
                />
                <input
                    type="date"
                    value={mealDate}
                    onChange={(e) => setMealDate(e.target.value)}
                />
                <select
                    value={mealPeriod}
                    onChange={(e) => setMealPeriod(e.target.value as MealPeriod)}
                >
                    <option value="Lunch">{PERIOD_LABELS.Lunch}</option>
                    <option value="Dinner">{PERIOD_LABELS.Dinner}</option>
                </select>
                <input
                    type="file"
                    accept=".png,.jpg,.jpeg,.webp,image/png,image/jpeg,image/webp"
                    onChange={(e) => setQrImage(e.target.files?.[0] ?? null)}
                />
                <button type="submit">1. İlanı Yayınla</button>
            </form>

            <div style={{ display: "grid", gap: 10 }}>
                <input
                    placeholder="Offer ID"
                    value={offerId}
                    onChange={(e) => setOfferId(e.target.value)}
                />
                <input
                    value={requesterUserId}
                    onChange={(e) => setRequesterUserId(e.target.value)}
                    placeholder="RequesterUserId"
                />
                <button type="button" onClick={handleRequest}>
                    2. Talep Gönder
                </button>
            </div>

            <div style={{ display: "grid", gap: 10 }}>
                <input
                    placeholder="Request ID"
                    value={requestId}
                    onChange={(e) => setRequestId(e.target.value)}
                />
                <button type="button" onClick={handleApprove}>
                    3. Onayla (RabbitMQ Tetikler)
                </button>
            </div>

            <section>
                <h2>Aktif İlanlar ({offers.length})</h2>
                <ul>
                    {offers.map((o) => (
                        <li key={o.id}>
                            <strong>{o.id}</strong> — {o.mealDate} — {PERIOD_LABELS[o.mealPeriod]} —{" "}
                            {o.diningHall} — Durum: {String(o.status)}{" "}
                            <button type="button" onClick={() => setOfferId(o.id)}>
                                Seç
                            </button>
                        </li>
                    ))}
                </ul>
            </section>

            {message && <p style={{ color: "green" }}>{message}</p>}
            {error && <p style={{ color: "crimson" }}>{error}</p>}
        </div>
    );
}