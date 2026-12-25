import { useCallback, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { getSession } from "../api/authApi";
import {
    createClaim,
    deleteItem,
    getItem,
    listItemClaims,
    listMyClaims,
    setClaimStatus,
    setItemStatus,
    withdrawClaim,
    type IncomingClaim,
    type Item,
    type MyClaim,
} from "../api/lostFoundApi";
import { Badge, Messages } from "../components/ui";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";
import { CLAIM_LABELS, CLAIM_TONES, TYPE_LABELS, TYPE_TONES } from "../lostFoundText";
import { formatDate } from "../projectText";

interface Detail {
    item: Item;
    isOwner: boolean;
    claims: IncomingClaim[]; // İlan sahibiysem gelen yanıtlar
    myClaim?: MyClaim; // Değilsem benim yanıtım
}

async function loadDetail(itemId: string): Promise<Detail> {
    const item = await getItem(itemId);
    const isOwner = item.ownerUserId === getSession()?.userId;

    // Yanıtları API yalnızca ilan sahibine verir (başkasına 403).
    if (isOwner) return { item, isOwner, claims: await listItemClaims(itemId) };

    const mine = await listMyClaims();
    return { item, isOwner, claims: [], myClaim: mine.find((claim) => claim.itemId === itemId) };
}

type Run = (action: () => Promise<unknown>, successMessage: string) => Promise<boolean>;

function ClaimForm({ item, busy, run }: { item: Item; busy: boolean; run: Run }) {
    const [message, setMessage] = useState("");
    const [contactEmail, setContactEmail] = useState("");
    const isFound = item.type === "Found";

    return (
        <form
            className="card stack"
            onSubmit={(e) => {
                e.preventDefault();
                run(() => createClaim(item.id, { message, contactEmail }), "Yanıtın gönderildi.");
            }}
        >
            <h2>{isFound ? "Bu eşya senin mi?" : "Bu eşyayı buldun mu?"}</h2>
            <label>
                {isFound ? item.question : "Nerede buldun, nasıl görünüyor?"}
                <textarea
                    required
                    rows={3}
                    maxLength={1000}
                    value={message}
                    onChange={(e) => setMessage(e.target.value)}
                />
                <span className="muted">Yazdığını yalnızca {item.ownerName} görür.</span>
            </label>
            <label>
                İletişim e-postan (yalnızca onaylanırsan görünür)
                <input
                    type="email"
                    required
                    maxLength={254}
                    value={contactEmail}
                    onChange={(e) => setContactEmail(e.target.value)}
                />
            </label>
            <button type="submit" disabled={busy}>
                {isFound ? "Bu benim" : "Ben buldum"}
            </button>
        </form>
    );
}

function OwnerClaim({ claim, canDecide, busy, run }: { claim: IncomingClaim; canDecide: boolean; busy: boolean; run: Run }) {
    const { id, claimantName, status } = claim;

    function handleAccept() {
        if (!window.confirm(`${claimantName} onaylansın mı? Birbirinizin e-postasını göreceksiniz.`)) return;
        run(() => setClaimStatus(id, "Accepted"), `${claimantName} onaylandı.`);
    }

    return (
        <li>
            <div className="row">
                <Link to={`/profil/${claim.claimantUserId}`}>{claimantName}</Link>
                <Badge tone={CLAIM_TONES[status]}>{CLAIM_LABELS[status]}</Badge>
            </div>
            <p className="user-text">{claim.message}</p>
            {claim.contactEmail && (
                <p>
                    İletişim: <a href={`mailto:${claim.contactEmail}`}>{claim.contactEmail}</a>
                </p>
            )}
            {canDecide && status === "Pending" && (
                <div className="row">
                    <button type="button" className="primary" disabled={busy} onClick={handleAccept}>
                        Onayla
                    </button>
                    <button
                        type="button"
                        disabled={busy}
                        onClick={() => run(() => setClaimStatus(id, "Rejected"), "Yanıt reddedildi.")}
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
                    onClick={() => run(() => setClaimStatus(id, "Pending"), "Karar geri alındı.")}
                >
                    Kararı geri al
                </button>
            )}
        </li>
    );
}

export function LostFoundDetailPage() {
    const { itemId = "" } = useParams();
    const navigate = useNavigate();
    const load = useCallback(() => loadDetail(itemId), [itemId]);
    const { data, busy, message, error, run, refresh } = usePageData(load);
    useAutoRefresh(refresh);
    const [linkMessage, setLinkMessage] = useState("");
    const [deleteError, setDeleteError] = useState("");

    if (!data) {
        return (
            <div className="page">
                {error ? <Messages error={error} /> : <p>Yükleniyor…</p>}
                <Link to="/kayip-esya">İlanlara dön</Link>
            </div>
        );
    }

    const { item, isOwner, claims, myClaim } = data;
    const isOpen = item.status === "Open";

    async function copyLink() {
        try {
            await navigator.clipboard.writeText(window.location.href);
            setLinkMessage("Link kopyalandı.");
        } catch {
            setLinkMessage(window.location.href); // Tarayıcı izin vermezse elle kopyalansın
        }
    }

    // Silinen ilan yeniden yüklenemeyeceği için "run" yerine listeye dönüyoruz.
    async function handleDelete() {
        if (!window.confirm("İlan silinsin mi? Gelen yanıtlar da silinir, geri alınamaz.")) return;
        try {
            await deleteItem(item.id);
            navigate("/kayip-esya");
        } catch (err) {
            setDeleteError(err instanceof Error ? err.message : "İlan silinemedi.");
        }
    }

    return (
        <div className="page">
            <Link to="/kayip-esya">← İlanlar</Link>
            <div className="row between">
                <h1>{item.title}</h1>
                <div className="row">
                    {!isOpen && <Badge tone="off">Sahibine ulaştı</Badge>}
                    <Badge tone={TYPE_TONES[item.type]}>{TYPE_LABELS[item.type]}</Badge>
                </div>
            </div>
            <p className="muted">
                {item.location} · {formatDate(item.eventDate)} ·{" "}
                <Link to={`/profil/${item.ownerUserId}`}>{item.ownerName}</Link>
            </p>
            <p className="user-text">{item.description}</p>

            <div className="row">
                <button type="button" onClick={copyLink}>
                    Linki kopyala
                </button>
                {isOwner && (
                    <>
                        <button
                            type="button"
                            disabled={busy}
                            onClick={() =>
                                isOpen
                                    ? run(() => setItemStatus(item.id, "Returned"), "İlan kapatıldı.")
                                    : run(() => setItemStatus(item.id, "Open"), "İlan yeniden açıldı.")
                            }
                        >
                            {isOpen ? "Sahibine ulaştı, kapat" : "İlanı yeniden aç"}
                        </button>
                        <button type="button" className="danger" disabled={busy} onClick={handleDelete}>
                            İlanı sil
                        </button>
                    </>
                )}
                {linkMessage && <span role="status">{linkMessage}</span>}
            </div>

            <Messages message={message} error={error || deleteError} />

            {isOwner && (
                <section className="card stack">
                    <h2>Gelen yanıtlar ({claims.length})</h2>
                    {item.question && <p className="muted">Sorun: {item.question}</p>}
                    {claims.length === 0 && <p className="muted">Henüz yanıt yok.</p>}
                    <ul className="sublist">
                        {claims.map((claim) => (
                            <OwnerClaim key={claim.id} claim={claim} canDecide={isOpen} busy={busy} run={run} />
                        ))}
                    </ul>
                </section>
            )}

            {myClaim && (
                <section className="card stack">
                    <div className="row between">
                        <h2>Yanıtın</h2>
                        <Badge tone={CLAIM_TONES[myClaim.status]}>{CLAIM_LABELS[myClaim.status]}</Badge>
                    </div>
                    <p className="user-text">{myClaim.message}</p>
                    {myClaim.ownerContactEmail && (
                        <p>
                            {myClaim.ownerName} ile iletişim:{" "}
                            <a href={`mailto:${myClaim.ownerContactEmail}`}>{myClaim.ownerContactEmail}</a>
                        </p>
                    )}
                    {myClaim.status === "Pending" && (
                        <button
                            type="button"
                            className="start"
                            disabled={busy}
                            onClick={() => run(() => withdrawClaim(myClaim.id), "Yanıtın geri çekildi.")}
                        >
                            Geri çek
                        </button>
                    )}
                </section>
            )}

            {!isOwner && !myClaim && item.acceptsClaims && <ClaimForm item={item} busy={busy} run={run} />}
            {!isOwner && !myClaim && !item.acceptsClaims && (
                <p className="muted">Bu ilan artık yanıt almıyor.</p>
            )}
        </div>
    );
}
