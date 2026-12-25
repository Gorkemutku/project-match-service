import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import {
    createEvent,
    leaveClubManagement,
    listClubs,
    listEvents,
    requestClubManagement,
    type Club,
    type EventInput,
} from "../api/eventsApi";
import { EventForm } from "../components/EventForm";
import { Badge, Messages } from "../components/ui";
import { formatEventTime, MANAGER_LABELS, MANAGER_TONES } from "../eventText";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";

async function loadPage() {
    const [events, clubs] = await Promise.all([listEvents(), listClubs()]);
    return { events, clubs };
}

function NewEvent({ clubs }: { clubs: Club[] }) {
    const navigate = useNavigate();
    const [clubId, setClubId] = useState(clubs[0].id);

    async function handleCreate(event: EventInput) {
        const created = await createEvent(clubId, event);
        navigate(`/etkinlikler/${created.id}`);
    }

    return (
        <section className="card stack">
            <label>
                Hangi kulüp adına?
                <select value={clubId} onChange={(e) => setClubId(e.target.value)}>
                    {clubs.map((club) => (
                        <option key={club.id} value={club.id}>{club.name}</option>
                    ))}
                </select>
            </label>
            <EventForm submitLabel="Etkinliği yayınla" onSubmit={handleCreate} />
        </section>
    );
}

export function EventsPage() {
    const { data, busy, message, error, run, refresh } = usePageData(loadPage);
    useAutoRefresh(refresh);
    const [showForm, setShowForm] = useState(false);
    const [filter, setFilter] = useState(""); // Kulüp id'si; boşsa hepsi
    const [requestedClubId, setRequestedClubId] = useState("");

    const clubs = data?.clubs ?? [];
    const events = data?.events.filter((event) => !filter || event.clubId === filter) ?? [];
    const managedClubs = clubs.filter((club) => club.myStatus === "Approved");
    const myRequests = clubs.filter((club) => club.myStatus !== null);
    const otherClubs = clubs.filter((club) => club.myStatus === null);
    const canCreate = managedClubs.length > 0;

    async function handleRequest(e: React.FormEvent) {
        e.preventDefault();
        const sent = await run(() => requestClubManagement(requestedClubId), "İsteğin yöneticiye gönderildi.");
        if (sent) setRequestedClubId("");
    }

    function handleLeave(club: Club) {
        const approved = club.myStatus === "Approved";
        const question = approved
            ? `${club.name} yetkisini bırakmak istiyor musun? Artık bu kulüp adına etkinlik açamazsın.`
            : `${club.name} için gönderdiğin istek geri çekilsin mi?`;
        if (!window.confirm(question)) return;
        run(() => leaveClubManagement(club.id), approved ? "Yetkini bıraktın." : "İsteğin geri çekildi.");
    }

    return (
        <div className="page">
            <div className="row between">
                <h1>Etkinlikler</h1>
                {canCreate && (
                    <button type="button" className={showForm ? "" : "primary"} onClick={() => setShowForm(!showForm)}>
                        {showForm ? "Vazgeç" : "Yeni etkinlik aç"}
                    </button>
                )}
            </div>
            {canCreate && showForm && <NewEvent clubs={managedClubs} />}

            <Messages message={message} error={error} />
            {!data && !error && <p>Yükleniyor…</p>}
            {data && (
                <>
                    <section className="stack">
                        <h2>Yaklaşan etkinlikler ({events.length})</h2>
                        <label>
                            Kulüp
                            <select value={filter} onChange={(e) => setFilter(e.target.value)}>
                                <option value="">Bütün kulüpler</option>
                                {clubs.map((club) => (
                                    <option key={club.id} value={club.id}>{club.name}</option>
                                ))}
                            </select>
                        </label>
                        {events.length === 0 && <p className="muted">Yaklaşan etkinlik yok.</p>}
                        <ul className="list">
                            {events.map((event) => (
                                <li key={event.id}>
                                    <div className="row between">
                                        <h3>
                                            <Link to={`/etkinlikler/${event.id}`}>{event.title}</Link>
                                        </h3>
                                        {event.status === "Cancelled" && <Badge tone="bad">İptal edildi</Badge>}
                                    </div>
                                    <p>{formatEventTime(event.startsAt, event.endsAt)}</p>
                                    <p className="muted">
                                        {event.location} · {event.clubName}
                                    </p>
                                </li>
                            ))}
                        </ul>
                    </section>

                    <section className="card stack">
                        <h2>Kulüp başkanı mısın?</h2>
                        <p className="muted">
                            Kulübünü seçip istek gönder. Yönetici onaylayınca kulüp adına etkinlik açabilirsin.
                        </p>
                        {myRequests.length > 0 && (
                            <ul className="sublist">
                                {myRequests.map((club) => (
                                    <li key={club.id}>
                                        <div className="row between">
                                            <span>{club.name}</span>
                                            <div className="row">
                                                <Badge tone={MANAGER_TONES[club.myStatus!]}>
                                                    {MANAGER_LABELS[club.myStatus!]}
                                                </Badge>
                                                {club.myStatus !== "Rejected" && (
                                                    <button type="button" disabled={busy} onClick={() => handleLeave(club)}>
                                                        {club.myStatus === "Approved" ? "Yetkiyi bırak" : "Geri çek"}
                                                    </button>
                                                )}
                                            </div>
                                        </div>
                                    </li>
                                ))}
                            </ul>
                        )}
                        {clubs.length === 0 && <p className="muted">Henüz kulüp eklenmedi.</p>}
                        {otherClubs.length > 0 && (
                            <form className="stack" onSubmit={handleRequest}>
                                <label>
                                    Kulübün
                                    <select
                                        required
                                        value={requestedClubId}
                                        onChange={(e) => setRequestedClubId(e.target.value)}
                                    >
                                        <option value="">Seç</option>
                                        {otherClubs.map((club) => (
                                            <option key={club.id} value={club.id}>{club.name}</option>
                                        ))}
                                    </select>
                                </label>
                                <button type="submit" className="start" disabled={busy}>
                                    Bu kulübün başkanıyım
                                </button>
                            </form>
                        )}
                    </section>
                </>
            )}
        </div>
    );
}
