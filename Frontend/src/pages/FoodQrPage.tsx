import { useEffect, useState } from "react";
import { getSession } from "../api/authApi";
import { Badge, Messages, type Tone } from "../components/ui";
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

const REQUEST_TONES: Record<RequestStatus, Tone> = {
    Pending: "wait",
    Approved: "ok",
    Rejected: "bad",
};

const COMPLAINT_LABELS: Record<ComplaintReason, string> = {
    AlreadyUsed: "QR daha önce kullanılmış",
    InvalidQr: "QR geçersiz ya da sahte",
};

interface MealSummary {
    mealDate: string;
    mealPeriod: MealPeriod;
    diningHall: string;
}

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

function MealInfo({ meal, seller }: { meal: MealSummary; seller?: string }) {
    const [year, month, day] = meal.mealDate.split("-");
    return (
        <div>
            <h3>
                {day}.{month}.{year} · {PERIOD_LABELS[meal.mealPeriod]}
            </h3>
            <p className="muted">
                {meal.diningHall}
                {seller && <> · {seller}</>}
            </p>
        </div>
    );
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

function requestTone(request: MyFoodQrRequestDto): Tone {
    if (request.status === "Pending" && !isOpen(request.offerStatus, request.expiresAt)) return "off";
    return REQUEST_TONES[request.status];
}

// Yayında: yeşil, devredildi: sarı, kapanmış ilanlar: gri
function offerTone(offer: MyFoodQrOfferDto): Tone {
    if (isOpen(offer.status, offer.expiresAt)) return "ok";
    return offer.status === "Transferred" ? "wait" : "off";
}

function SellerTrust({ offer }: { offer: FoodQrOfferListItemDto }) {
    if (offer.sellerComplaintCount === 0) return null;
    if (offer.sellerIsUntrusted) {
        return <Badge tone="bad">Güvensiz ({offer.sellerComplaintCount} kişi şikayet etti)</Badge>;
    }
    return <Badge tone="wait">{offer.sellerComplaintCount} kişi şikayet etti</Badge>;
}

function ComplaintForm({ busy, onSubmit }: { busy: boolean; onSubmit: (reason: ComplaintReason) => void }) {
    const [reason, setReason] = useState<ComplaintReason>("AlreadyUsed");

    return (
        <div className="stack">
            <select
                aria-label="Şikayet nedeni"
                value={reason}
                onChange={(e) => setReason(e.target.value as ComplaintReason)}
            >
                <option value="AlreadyUsed">{COMPLAINT_LABELS.AlreadyUsed}</option>
                <option value="InvalidQr">{COMPLAINT_LABELS.InvalidQr}</option>
            </select>
            <button type="button" className="danger start" disabled={busy} onClick={() => onSubmit(reason)}>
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

    if (error) return <Messages error={error} />;
    if (!url) return <p>QR yükleniyor…</p>;
    return <img src={url} alt="Yemek QR kodu" className="qr" />;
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
        <div className="page">
            <div className="row between">
                <h1>Yemek QR Devri</h1>
                <button type="button" disabled={busy} onClick={() => run(async () => {}, "")}>
                    Listeleri yenile
                </button>
            </div>

            <Messages message={message} error={error} />

            <form onSubmit={handleCreate} className="card stack">
                <h2>İlan ver</h2>
                <div className="columns">
                    <label>
                        Yemek günü
                        <input type="date" value={mealDate} onChange={(e) => setMealDate(e.target.value)} />
                    </label>
                    <label>
                        Öğün
                        <select value={mealPeriod} onChange={(e) => setMealPeriod(e.target.value as MealPeriod)}>
                            <option value="Lunch">{PERIOD_LABELS.Lunch}</option>
                            <option value="Dinner">{PERIOD_LABELS.Dinner}</option>
                        </select>
                    </label>
                </div>
                <label>
                    QR görseli
                    <input
                        type="file"
                        accept=".png,.jpg,.jpeg,.webp,image/png,image/jpeg,image/webp"
                        onChange={(e) => setQrImage(e.target.files?.[0] ?? null)}
                    />
                </label>
                <button type="submit" disabled={busy}>
                    İlanı yayınla
                </button>
            </form>

            <section className="stack">
                <h2>Aktif ilanlar ({lists.offers.length})</h2>
                {lists.offers.length === 0 && <p className="muted">Şu an açık ilan yok.</p>}
                <ul className="list">
                    {lists.offers.map((o) => (
                        <li key={o.id}>
                            <div className="row between">
                                <MealInfo meal={o} seller={o.sellerName} />
                                {o.sellerUserId === userId ? (
                                    <em className="muted">(senin ilanın)</em>
                                ) : (
                                    <button
                                        type="button"
                                        className="primary"
                                        disabled={busy}
                                        onClick={() => run(() => createFoodQrRequest(o.id), "Talebin gönderildi.")}
                                    >
                                        Talep et
                                    </button>
                                )}
                            </div>
                            {o.sellerComplaintCount > 0 && (
                                <div className="row">
                                    <SellerTrust offer={o} />
                                </div>
                            )}
                        </li>
                    ))}
                </ul>
            </section>

            <section className="stack">
                <h2>İlanlarım ({lists.myOffers.length})</h2>
                {lists.myOffers.length === 0 && <p className="muted">Henüz ilan vermedin.</p>}
                <ul className="list">
                    {lists.myOffers.map((o) => (
                        <li key={o.id}>
                            <div className="row between">
                                <MealInfo meal={o} />
                                <Badge tone={offerTone(o)}>{offerLabel(o)}</Badge>
                            </div>
                            <div className="row">
                                <button type="button" onClick={() => toggleQr(o.id)}>
                                    {openQrOfferId === o.id ? "QR'ı gizle" : "QR'ı göster"}
                                </button>
                                {isOpen(o.status, o.expiresAt) && (
                                    <button
                                        type="button"
                                        className="danger"
                                        disabled={busy}
                                        onClick={() => handleCancel(o.id)}
                                    >
                                        İlanı iptal et
                                    </button>
                                )}
                            </div>
                            {openQrOfferId === o.id && <QrImage offerId={o.id} />}
                            {o.requests.length > 0 && (
                                <ul className="sublist">
                                    {o.requests.map((r) => (
                                        <li key={r.id}>
                                            <div className="row">
                                                {r.requesterName}
                                                <Badge tone={REQUEST_TONES[r.status]}>{REQUEST_LABELS[r.status]}</Badge>
                                            </div>
                                            {r.status === "Pending" && isOpen(o.status, o.expiresAt) && (
                                                <div className="row">
                                                    <button
                                                        type="button"
                                                        className="primary"
                                                        disabled={busy}
                                                        onClick={() => handleApprove(r.id, r.requesterName)}
                                                    >
                                                        Onayla
                                                    </button>
                                                    <button
                                                        type="button"
                                                        disabled={busy}
                                                        onClick={() =>
                                                            run(() => rejectFoodQrRequest(r.id), "Talep reddedildi.")
                                                        }
                                                    >
                                                        Reddet
                                                    </button>
                                                </div>
                                            )}
                                        </li>
                                    ))}
                                </ul>
                            )}
                        </li>
                    ))}
                </ul>
            </section>

            <section className="stack">
                <h2>Taleplerim ({lists.myRequests.length})</h2>
                {lists.myRequests.length === 0 && <p className="muted">Henüz talebin yok.</p>}
                <ul className="list">
                    {lists.myRequests.map((r) => (
                        <li key={r.id}>
                            <div className="row between">
                                <MealInfo meal={r} seller={r.sellerName} />
                                <Badge tone={requestTone(r)}>{requestLabel(r)}</Badge>
                            </div>
                            {r.status === "Pending" && (
                                <button
                                    type="button"
                                    className="start"
                                    disabled={busy}
                                    onClick={() => run(() => withdrawFoodQrRequest(r.id), "Talebin geri çekildi.")}
                                >
                                    Geri çek
                                </button>
                            )}
                            {r.status === "Approved" && (
                                <button type="button" className="primary start" onClick={() => toggleQr(r.offerId)}>
                                    {openQrOfferId === r.offerId ? "QR'ı gizle" : "QR'ı göster"}
                                </button>
                            )}
                            {r.status === "Approved" && openQrOfferId === r.offerId && <QrImage offerId={r.offerId} />}
                            {r.hasComplaint && <em className="muted">Şikayetin alındı</em>}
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
