import { useEffect, useState } from "react";
import { getSession } from "../api/authApi";
import {
    approveFoodQrRequest,
    cancelFoodQrOffer,
    createFoodQrComplaint,
    createFoodQrOffer,
    createFoodQrRequest,
    getFoodQrImage,
    listFoodQrOffers,
    listMyFoodQrOffers,
    listMyFoodQrRequests,
    rejectFoodQrRequest,
    withdrawFoodQrRequest,
    type ComplaintReason,
    type FoodQrOfferListItemDto,
    type MealPeriod,
    type MyFoodQrOfferDto,
    type MyFoodQrRequestDto,
    type OfferStatus,
    type RequestStatus,
} from "../api/foodQrApi";

const PERIOD_LABELS: Record<MealPeriod, string> = {
    Lunch: "Öğle (11.00–14.30)",
    Dinner: "Akşam (16.00–19.00)",
};

const OFFER_LABELS: Record<OfferStatus, string> = {
    Available: "Yayında",
    Transferred: "Devredildi",
    Completed: "Tamamlandı",
    Cancelled: "İptal edildi",
    Expired: "Süresi doldu",
};

const REQUEST_LABELS: Record<RequestStatus, string> = {
    Pending: "Bekliyor",
    Approved: "Onaylandı",
    Rejected: "Reddedildi",
};

const COMPLAINT_LABELS: Record<ComplaintReason, string> = {
    AlreadyUsed: "QR daha önce kullanılmış",
    InvalidQr: "QR geçersiz ya da sahte",
};

interface Lists {
    offers: FoodQrOfferListItemDto[];
    myOffers: MyFoodQrOfferDto[];
    myRequests: MyFoodQrRequestDto[];
}

// Üç liste birbirini beklemez, aynı anda istenir.
async function loadLists(): Promise<Lists> {
    const [offers, myOffers, myRequests] = await Promise.all([
        listFoodQrOffers(),
        listMyFoodQrOffers(),
        listMyFoodQrRequests(),
    ]);
    return { offers, myOffers, myRequests };
}

function errorText(err: unknown) {
    return err instanceof Error ? err.message : "İşlem başarısız.";
}

function mealText(meal: { mealDate: string; mealPeriod: MealPeriod; diningHall: string }) {
    const [year, month, day] = meal.mealDate.split("-");
    return `${day}.${month}.${year} — ${PERIOD_LABELS[meal.mealPeriod]} — ${meal.diningHall}`;
}

function isOpen(status: OfferStatus, expiresAt: string) {
    return status === "Available" && new Date(expiresAt).getTime() > Date.now();
}

function offerLabel(offer: MyFoodQrOfferDto) {
    if (offer.status === "Available" && !isOpen(offer.status, offer.expiresAt)) return OFFER_LABELS.Expired;
    return OFFER_LABELS[offer.status];
}

function requestLabel(request: MyFoodQrRequestDto) {
    if (request.status === "Pending" && !isOpen(request.offerStatus, request.expiresAt)) return "İlan kapandı";
    return REQUEST_LABELS[request.status];
}

function SellerTrust({ offer }: { offer: FoodQrOfferListItemDto }) {
    if (offer.sellerComplaintCount === 0) return null;
    if (offer.sellerIsUntrusted) {
        return <strong style={{ color: "crimson" }}>Güvensiz ({offer.sellerComplaintCount} kişi şikayet etti)</strong>;
    }
    return <span style={{ color: "darkorange" }}>{offer.sellerComplaintCount} kişi şikayet etti</span>;
}

function ComplaintForm({ busy, onSubmit }: { busy: boolean; onSubmit: (reason: ComplaintReason) => void }) {
    const [reason, setReason] = useState<ComplaintReason>("AlreadyUsed");

    return (
        <div style={{ display: "flex", gap: 8, marginTop: 8 }}>
            <select
                aria-label="Şikayet nedeni"
                value={reason}
                onChange={(e) => setReason(e.target.value as ComplaintReason)}
            >
                <option value="AlreadyUsed">{COMPLAINT_LABELS.AlreadyUsed}</option>
                <option value="InvalidQr">{COMPLAINT_LABELS.InvalidQr}</option>
            </select>
            <button type="button" disabled={busy} onClick={() => onSubmit(reason)}>
                Şikayet et
            </button>
        </div>
    );
}

// <img src> token gönderemez; görseli biz indirip tarayıcıya geçici bir adresle veriyoruz.
function QrImage({ offerId }: { offerId: string }) {
    const [url, setUrl] = useState("");
    const [error, setError] = useState("");

    useEffect(() => {
        let closed = false;
        let objectUrl = "";

        getFoodQrImage(offerId).then(
            (blob) => {
                if (closed) return;
                objectUrl = URL.createObjectURL(blob);
                setUrl(objectUrl);
            },
            (err) => {
                if (!closed) setError(errorText(err));
            }
        );

        // Bileşen kapanınca geçici adres silinir, görsel bellekte kalmaz.
        return () => {
            closed = true;
            if (objectUrl) URL.revokeObjectURL(objectUrl);
        };
    }, [offerId]);

    if (error) return <p style={{ color: "crimson" }}>{error}</p>;
    if (!url) return <p>QR yükleniyor…</p>;
    return <img src={url} alt="Yemek QR kodu" style={{ display: "block", maxWidth: 320, marginTop: 8 }} />;
}

export function FoodQrPage() {
    const userId = getSession()?.userId;

    const [mealDate, setMealDate] = useState(() => {
        const d = new Date();
        d.setDate(d.getDate() + 1);
        // sv-SE biçimi YYYY-MM-DD verir; toISOString UTC'ye çevirdiği için gece yanlış gün döndürüyordu.
        return d.toLocaleDateString("sv-SE", { timeZone: "Europe/Istanbul" });
    });
    const [mealPeriod, setMealPeriod] = useState<MealPeriod>("Lunch");
    const [qrImage, setQrImage] = useState<File | null>(null);

    const [lists, setLists] = useState<Lists>({ offers: [], myOffers: [], myRequests: [] });
    const [openQrOfferId, setOpenQrOfferId] = useState<string | null>(null);
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");

    useEffect(() => {
        loadLists().then(setLists, (err) => setError(errorText(err)));
    }, []);

    // Bütün butonlar buradan geçer: işlemi yap, sonucu göster, listeleri yenile.
    async function run(action: () => Promise<unknown>, successMessage: string) {
        setBusy(true);
        setMessage("");
        setError("");

        try {
            await action();
            setMessage(successMessage);
        } catch (err) {
            setError(errorText(err));
        }

        try {
            setLists(await loadLists());
        } catch (err) {
            setError(errorText(err));
        }
        setBusy(false);
    }

    function toggleQr(offerId: string) {
        setOpenQrOfferId(openQrOfferId === offerId ? null : offerId);
    }

    function handleCreate(e: React.FormEvent) {
        e.preventDefault();
        if (!qrImage) return setError("Önce QR görseli seç.");
        run(() => createFoodQrOffer({ mealDate, mealPeriod, qrImage }), "İlan yayınlandı.");
    }

    function handleApprove(requestId: string, requesterName: string) {
        if (!window.confirm(`Yemeğin ${requesterName} adlı kişiye devredilsin mi? Bu işlem geri alınamaz.`)) return;
        run(() => approveFoodQrRequest(requestId), `Yemek ${requesterName} adlı kişiye devredildi.`);
    }

    function handleCancel(offerId: string) {
        if (!window.confirm("İlan iptal edilsin mi? Bekleyen talepler reddedilir.")) return;
        run(() => cancelFoodQrOffer(offerId), "İlan iptal edildi.");
    }

    function handleComplaint(offerId: string, sellerName: string, reason: ComplaintReason) {
        if (!window.confirm(`${sellerName} şikayet edilsin mi? Şikayet geri alınamaz.`)) return;
        run(() => createFoodQrComplaint(offerId, reason), "Şikayetin alındı.");
    }

    return (
        <div style={{ maxWidth: 720, margin: "2rem auto", display: "grid", gap: 20 }}>
            <h1>CampusBite — Yemek QR Devri</h1>

            {message && <p style={{ color: "green" }}>{message}</p>}
            {error && <p style={{ color: "crimson" }}>{error}</p>}

            <form onSubmit={handleCreate} style={{ display: "grid", gap: 10 }}>
                <h2>İlan ver</h2>
                <input type="date" value={mealDate} onChange={(e) => setMealDate(e.target.value)} />
                <select value={mealPeriod} onChange={(e) => setMealPeriod(e.target.value as MealPeriod)}>
                    <option value="Lunch">{PERIOD_LABELS.Lunch}</option>
                    <option value="Dinner">{PERIOD_LABELS.Dinner}</option>
                </select>
                <input
                    type="file"
                    accept=".png,.jpg,.jpeg,.webp,image/png,image/jpeg,image/webp"
                    onChange={(e) => setQrImage(e.target.files?.[0] ?? null)}
                />
                <button type="submit" disabled={busy}>
                    İlanı yayınla
                </button>
            </form>

            <button type="button" disabled={busy} onClick={() => run(async () => {}, "")}>
                Listeleri yenile
            </button>

            <section>
                <h2>Aktif ilanlar ({lists.offers.length})</h2>
                <ul>
                    {lists.offers.map((o) => (
                        <li key={o.id}>
                            {mealText(o)} — {o.sellerName} <SellerTrust offer={o} />{" "}
                            {o.sellerUserId === userId ? (
                                <em>(senin ilanın)</em>
                            ) : (
                                <button
                                    type="button"
                                    disabled={busy}
                                    onClick={() => run(() => createFoodQrRequest(o.id), "Talebin gönderildi.")}
                                >
                                    Talep et
                                </button>
                            )}
                        </li>
                    ))}
                </ul>
            </section>

            <section>
                <h2>İlanlarım ({lists.myOffers.length})</h2>
                <ul>
                    {lists.myOffers.map((o) => (
                        <li key={o.id}>
                            {mealText(o)} — <strong>{offerLabel(o)}</strong>{" "}
                            <button type="button" onClick={() => toggleQr(o.id)}>
                                {openQrOfferId === o.id ? "QR'ı gizle" : "QR'ı göster"}
                            </button>{" "}
                            {isOpen(o.status, o.expiresAt) && (
                                <button type="button" disabled={busy} onClick={() => handleCancel(o.id)}>
                                    İlanı iptal et
                                </button>
                            )}
                            {openQrOfferId === o.id && <QrImage offerId={o.id} />}
                            <ul>
                                {o.requests.map((r) => (
                                    <li key={r.id}>
                                        {r.requesterName} — {REQUEST_LABELS[r.status]}{" "}
                                        {r.status === "Pending" && isOpen(o.status, o.expiresAt) && (
                                            <>
                                                <button
                                                    type="button"
                                                    disabled={busy}
                                                    onClick={() => handleApprove(r.id, r.requesterName)}
                                                >
                                                    Onayla
                                                </button>{" "}
                                                <button
                                                    type="button"
                                                    disabled={busy}
                                                    onClick={() =>
                                                        run(() => rejectFoodQrRequest(r.id), "Talep reddedildi.")
                                                    }
                                                >
                                                    Reddet
                                                </button>
                                            </>
                                        )}
                                    </li>
                                ))}
                            </ul>
                        </li>
                    ))}
                </ul>
            </section>

            <section>
                <h2>Taleplerim ({lists.myRequests.length})</h2>
                <ul>
                    {lists.myRequests.map((r) => (
                        <li key={r.id}>
                            {mealText(r)} — {r.sellerName} — <strong>{requestLabel(r)}</strong>{" "}
                            {r.status === "Pending" && (
                                <button
                                    type="button"
                                    disabled={busy}
                                    onClick={() => run(() => withdrawFoodQrRequest(r.id), "Talebin geri çekildi.")}
                                >
                                    Geri çek
                                </button>
                            )}
                            {r.status === "Approved" && (
                                <button type="button" onClick={() => toggleQr(r.offerId)}>
                                    {openQrOfferId === r.offerId ? "QR'ı gizle" : "QR'ı göster"}
                                </button>
                            )}
                            {r.status === "Approved" && openQrOfferId === r.offerId && <QrImage offerId={r.offerId} />}
                            {r.hasComplaint && <em> Şikayetin alındı</em>}
                            {r.canComplain && (
                                <ComplaintForm
                                    busy={busy}
                                    onSubmit={(reason) => handleComplaint(r.offerId, r.sellerName, reason)}
                                />
                            )}
                        </li>
                    ))}
                </ul>
            </section>
        </div>
    );
}
