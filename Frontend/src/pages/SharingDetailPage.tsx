import { useCallback, useState } from "react";
import { Link, useLocation, useNavigate, useParams } from "react-router-dom";
import { getSession } from "../api/authApi";
import {
    createRequest,
    deleteListing,
    deletePhoto,
    getListing,
    listListingRequests,
    listMyRequests,
    removeListing,
    setListingStatus,
    setRequestStatus,
    updateListing,
    uploadPhoto,
    withdrawRequest,
    type IncomingRequest,
    type Listing,
    type ListingInput,
    type MyRequest,
} from "../api/sharingApi";
import { ListingForm, type PhotoChange } from "../components/ListingForm";
import { ListingPhoto } from "../components/ListingPhoto";
import { Badge, Messages } from "../components/ui";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";
import { CATEGORY_LABELS, REQUEST_LABELS, REQUEST_TONES, TYPE_LABELS, TYPE_TONES } from "../sharingText";

interface Detail {
    listing: Listing;
    isOwner: boolean;
    requests: IncomingRequest[]; // İlan sahibiysem gelen istekler
    myRequest?: MyRequest; // Değilsem benim isteğim
}

async function loadDetail(listingId: string): Promise<Detail> {
    const listing = await getListing(listingId);
    const isOwner = listing.ownerUserId === getSession()?.userId;

    // İstekleri API yalnızca ilan sahibine verir (başkasına 403).
    if (isOwner) return { listing, isOwner, requests: await listListingRequests(listingId) };

    const mine = await listMyRequests();
    return { listing, isOwner, requests: [], myRequest: mine.find((request) => request.listingId === listingId) };
}

type Run = (action: () => Promise<unknown>, successMessage: string) => Promise<boolean>;

function RequestForm({ listing, busy, run }: { listing: Listing; busy: boolean; run: Run }) {
    const [message, setMessage] = useState("");
    const [contactEmail, setContactEmail] = useState("");
    const isOffer = listing.type === "Offer";

    return (
        <form
            className="card stack"
            onSubmit={(e) => {
                e.preventDefault();
                run(() => createRequest(listing.id, { message, contactEmail }), "İsteğin gönderildi.");
            }}
        >
            <h2>{isOffer ? "Bu eşyayı istiyor musun?" : "Bu eşya sende var mı?"}</h2>
            <label>
                {isOffer ? "Neden lazım?" : "Sendeki nasıl, durumu ne?"}
                <textarea
                    required
                    rows={3}
                    maxLength={1000}
                    value={message}
                    onChange={(e) => setMessage(e.target.value)}
                />
                <span className="muted">Yazdığını yalnızca {listing.ownerName} görür.</span>
            </label>
            <label>
                İletişim e-postan (yalnızca seçilirsen görünür)
                <input
                    type="email"
                    required
                    maxLength={254}
                    value={contactEmail}
                    onChange={(e) => setContactEmail(e.target.value)}
                />
            </label>
            <button type="submit" disabled={busy}>
                {isOffer ? "İstiyorum" : "Bende var"}
            </button>
        </form>
    );
}

function OwnerRequest({
    request,
    canDecide,
    busy,
    run,
}: {
    request: IncomingRequest;
    canDecide: boolean;
    busy: boolean;
    run: Run;
}) {
    const { id, requesterName, status } = request;

    function handleAccept() {
        if (!window.confirm(`${requesterName} seçilsin mi? Birbirinizin e-postasını göreceksiniz.`)) return;
        run(() => setRequestStatus(id, "Accepted"), `${requesterName} seçildi.`);
    }

    return (
        <li>
            <div className="row">
                <Link to={`/profil/${request.requesterUserId}`}>{requesterName}</Link>
                <Badge tone={REQUEST_TONES[status]}>{REQUEST_LABELS[status]}</Badge>
            </div>
            <p className="user-text">{request.message}</p>
            {request.contactEmail && (
                <p>
                    İletişim: <a href={`mailto:${request.contactEmail}`}>{request.contactEmail}</a>
                </p>
            )}
            {canDecide && status === "Pending" && (
                <div className="row">
                    <button type="button" className="primary" disabled={busy} onClick={handleAccept}>
                        Bu kişiyi seç
                    </button>
                    <button
                        type="button"
                        disabled={busy}
                        onClick={() => run(() => setRequestStatus(id, "Rejected"), "İstek reddedildi.")}
                    >
                        Reddet
                    </button>
                </div>
            )}
            {canDecide && status !== "Pending" && (
                <button
                    type="button"
                    className="start"
                    disabled={busy}
                    onClick={() => run(() => setRequestStatus(id, "Pending"), "Karar geri alındı.")}
                >
                    Kararı geri al
                </button>
            )}
        </li>
    );
}

export function SharingDetailPage() {
    const { listingId = "" } = useParams();
    const navigate = useNavigate();
    const location = useLocation();
    const load = useCallback(() => loadDetail(listingId), [listingId]);
    const { data, busy, message, error, run, refresh } = usePageData(load);
    useAutoRefresh(refresh);
    const [editing, setEditing] = useState(false);
    const [linkMessage, setLinkMessage] = useState("");
    const [deleteError, setDeleteError] = useState("");

    if (!data) {
        return (
            <div className="page">
                {error ? <Messages error={error} /> : <p>Yükleniyor…</p>}
                <Link to="/paylasim">İlanlara dön</Link>
            </div>
        );
    }

    const { listing, isOwner, requests, myRequest } = data;
    const isOpen = listing.status === "Open";
    const photoFailed = Boolean(location.state?.photoFailed) && isOwner && !listing.photoId;

    async function copyLink() {
        try {
            await navigator.clipboard.writeText(window.location.href);
            setLinkMessage("Link kopyalandı.");
        } catch {
            setLinkMessage(window.location.href); // Tarayıcı izin vermezse elle kopyalansın
        }
    }

    // Hata olursa form açık kalır ve mesajı kendisi gösterir.
    async function handleUpdate(input: ListingInput, photo: PhotoChange) {
        await updateListing(listing.id, input);
        if (photo) await uploadPhoto(listing.id, photo);
        if (photo === null) await deletePhoto(listing.id);
        setEditing(false);
        await run(async () => {}, "İlan güncellendi.");
    }

    // Silinen ilan yeniden yüklenemeyeceği için "run" yerine listeye dönüyoruz.
    async function handleDelete(question: string, action: (id: string) => Promise<void>) {
        if (!window.confirm(question)) return;
        try {
            await action(listing.id);
            navigate("/paylasim");
        } catch (err) {
            setDeleteError(err instanceof Error ? err.message : "İlan silinemedi.");
        }
    }

    return (
        <div className="page">
            <Link to="/paylasim">← İlanlar</Link>
            <div className="row between">
                <h1>{listing.title}</h1>
                <div className="row">
                    {!isOpen && <Badge tone="off">Kapandı</Badge>}
                    <Badge tone={TYPE_TONES[listing.type]}>{TYPE_LABELS[listing.type]}</Badge>
                </div>
            </div>
            <p className="muted">
                {CATEGORY_LABELS[listing.category]} ·{" "}
                <Link to={`/profil/${listing.ownerUserId}`}>{listing.ownerName}</Link>
            </p>
            {listing.photoId && <ListingPhoto photoId={listing.photoId} alt={listing.title} className="photo" />}
            <p className="user-text">{listing.description}</p>

            <div className="row">
                <button type="button" onClick={copyLink}>
                    Linki kopyala
                </button>
                {isOwner && (
                    <>
                        {isOpen && (
                            <button type="button" disabled={busy} onClick={() => setEditing(!editing)}>
                                {editing ? "Vazgeç" : "Düzenle"}
                            </button>
                        )}
                        <button
                            type="button"
                            disabled={busy}
                            onClick={() =>
                                isOpen
                                    ? run(() => setListingStatus(listing.id, "Closed"), "İlan kapatıldı.")
                                    : run(() => setListingStatus(listing.id, "Open"), "İlan yeniden açıldı.")
                            }
                        >
                            {!isOpen ? "İlanı yeniden aç" : listing.type === "Offer" ? "Verdim, kapat" : "Buldum, kapat"}
                        </button>
                        <button
                            type="button"
                            className="danger"
                            disabled={busy}
                            onClick={() =>
                                handleDelete("İlan silinsin mi? Gelen istekler de silinir, geri alınamaz.", deleteListing)
                            }
                        >
                            İlanı sil
                        </button>
                    </>
                )}
                {!isOwner && getSession()?.isAdmin && (
                    <button
                        type="button"
                        className="danger"
                        disabled={busy}
                        onClick={() =>
                            handleDelete(`${listing.ownerName} adlı kişinin ilanı kaldırılsın mı? Geri alınamaz.`, removeListing)
                        }
                    >
                        İlanı kaldır
                    </button>
                )}
                {linkMessage && <span role="status">{linkMessage}</span>}
            </div>

            <Messages
                message={message}
                error={
                    error ||
                    deleteError ||
                    (photoFailed ? "İlan açıldı ama fotoğraf yüklenemedi. Düzenle'den yeniden ekleyebilirsin." : "")
                }
            />

            {editing && isOwner && isOpen && (
                <ListingForm initial={listing} submitLabel="Değişiklikleri kaydet" onSubmit={handleUpdate} />
            )}

            {isOwner && (
                <section className="card stack">
                    <h2>Gelen istekler ({requests.length})</h2>
                    {requests.length === 0 && <p className="muted">Henüz istek yok.</p>}
                    <ul className="sublist">
                        {requests.map((request) => (
                            <OwnerRequest key={request.id} request={request} canDecide={isOpen} busy={busy} run={run} />
                        ))}
                    </ul>
                </section>
            )}

            {myRequest && (
                <section className="card stack">
                    <div className="row between">
                        <h2>İsteğin</h2>
                        <Badge tone={REQUEST_TONES[myRequest.status]}>{REQUEST_LABELS[myRequest.status]}</Badge>
                    </div>
                    <p className="user-text">{myRequest.message}</p>
                    {myRequest.ownerContactEmail && (
                        <p>
                            {myRequest.ownerName} ile iletişim:{" "}
                            <a href={`mailto:${myRequest.ownerContactEmail}`}>{myRequest.ownerContactEmail}</a>
                        </p>
                    )}
                    {myRequest.status === "Pending" && (
                        <button
                            type="button"
                            className="start"
                            disabled={busy}
                            onClick={() => run(() => withdrawRequest(myRequest.id), "İsteğin geri çekildi.")}
                        >
                            Geri çek
                        </button>
                    )}
                </section>
            )}

            {!isOwner && !myRequest && listing.acceptsRequests && <RequestForm listing={listing} busy={busy} run={run} />}
            {!isOwner && !myRequest && !listing.acceptsRequests && (
                <p className="muted">Bu ilan artık istek almıyor.</p>
            )}
        </div>
    );
}
