import { useCallback, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { getSession } from "../api/authApi";
import { getEvent, removeEvent, setEventStatus, updateEvent, type EventInput } from "../api/eventsApi";
import { EventForm } from "../components/EventForm";
import { Badge, Messages } from "../components/ui";
import { formatEventTime } from "../eventText";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";

async function loadDetail(eventId: string) {
    const event = await getEvent(eventId);
    return { event, isOver: new Date(event.endsAt) <= new Date() };
}

export function EventDetailPage() {
    const { eventId = "" } = useParams();
    const navigate = useNavigate();
    const load = useCallback(() => loadDetail(eventId), [eventId]);
    const { data, busy, message, error, run, refresh } = usePageData(load);
    useAutoRefresh(refresh);
    const [editing, setEditing] = useState(false);
    const [linkMessage, setLinkMessage] = useState("");
    const [removeError, setRemoveError] = useState("");

    if (!data) {
        return (
            <div className="page">
                {error ? <Messages error={error} /> : <p>Yükleniyor…</p>}
                <Link to="/etkinlikler">Etkinliklere dön</Link>
            </div>
        );
    }

    const { event, isOver } = data;
    const { id, title } = event;
    const isCancelled = event.status === "Cancelled";
    const canChange = event.canManage && !isOver;

    async function copyLink() {
        try {
            await navigator.clipboard.writeText(window.location.href);
            setLinkMessage("Link kopyalandı.");
        } catch {
            setLinkMessage(window.location.href); // Tarayıcı izin vermezse elle kopyalansın
        }
    }

    // Hata olursa form açık kalır ve mesajı kendisi gösterir.
    async function handleUpdate(input: EventInput) {
        await updateEvent(id, input);
        setEditing(false);
        await run(async () => {}, "Etkinlik güncellendi.");
    }

    function handleCancel() {
        if (!window.confirm(`${title} iptal edilsin mi? Listede "İptal edildi" diye görünür.`)) return;
        run(() => setEventStatus(id, "Cancelled"), "Etkinlik iptal edildi.");
    }

    // Kaldırılan etkinlik yeniden yüklenemeyeceği için "run" yerine listeye dönüyoruz.
    async function handleRemove() {
        if (!window.confirm(`${title} tamamen kaldırılsın mı? Geri alınamaz.`)) return;
        try {
            await removeEvent(id);
            navigate("/etkinlikler");
        } catch (err) {
            setRemoveError(err instanceof Error ? err.message : "Etkinlik kaldırılamadı.");
        }
    }

    return (
        <div className="page">
            <Link to="/etkinlikler">← Etkinlikler</Link>
            <div className="row between">
                <h1>{title}</h1>
                {isCancelled && <Badge tone="bad">İptal edildi</Badge>}
                {!isCancelled && isOver && <Badge tone="off">Bitti</Badge>}
            </div>
            <div>
                <p>{formatEventTime(event.startsAt, event.endsAt)}</p>
                <p className="muted">
                    {event.location} · {event.clubName}
                </p>
                {event.createdByName && <p className="muted">Açan: {event.createdByName}</p>}
            </div>
            <p className="user-text">{event.description}</p>

            {event.formUrl && !isCancelled && !isOver && (
                // noopener: açılan site bizim sekmemize erişemesin.
                <a className="button primary start" href={event.formUrl} target="_blank" rel="noopener noreferrer">
                    Formu doldur
                </a>
            )}

            <div className="row">
                <button type="button" onClick={copyLink}>
                    Linki kopyala
                </button>
                {canChange && !isCancelled && (
                    <>
                        <button type="button" disabled={busy} onClick={() => setEditing(!editing)}>
                            {editing ? "Vazgeç" : "Düzenle"}
                        </button>
                        <button type="button" className="danger" disabled={busy} onClick={handleCancel}>
                            Etkinliği iptal et
                        </button>
                    </>
                )}
                {canChange && isCancelled && (
                    <button
                        type="button"
                        disabled={busy}
                        onClick={() => run(() => setEventStatus(id, "Active"), "Etkinlik yeniden açıldı.")}
                    >
                        İptali geri al
                    </button>
                )}
                {getSession()?.isAdmin && (
                    <button type="button" className="danger" disabled={busy} onClick={handleRemove}>
                        Etkinliği kaldır
                    </button>
                )}
                {linkMessage && <span role="status">{linkMessage}</span>}
            </div>

            <Messages message={message} error={error || removeError} />

            {editing && canChange && !isCancelled && (
                <section className="card">
                    <EventForm initial={event} submitLabel="Değişiklikleri kaydet" onSubmit={handleUpdate} />
                </section>
            )}
        </div>
    );
}
