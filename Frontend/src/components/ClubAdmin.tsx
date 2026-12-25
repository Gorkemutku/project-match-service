import { useState } from "react";
import {
    createClub,
    deleteClub,
    listAdminClubs,
    renameClub,
    setManagerStatus,
    type AdminClub,
    type ClubManager,
} from "../api/eventsApi";
import { MANAGER_LABELS, MANAGER_TONES } from "../eventText";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";
import { Badge, Messages } from "./ui";

// Yönetim sayfasının kulüp bölümü: kulüp ekleme ve başkan onayı.
export function ClubAdmin() {
    const { data: clubs, busy, message, error, run, refresh } = usePageData(listAdminClubs);
    useAutoRefresh(refresh);
    const [name, setName] = useState("");

    async function handleCreate(e: React.FormEvent) {
        e.preventDefault();
        if (await run(() => createClub(name), "Kulüp eklendi.")) setName("");
    }

    function handleRename(club: AdminClub) {
        const newName = window.prompt("Kulübün yeni adı", club.name);
        if (newName === null || newName === club.name) return;
        run(() => renameClub(club.id, newName), "Kulübün adı değişti.");
    }

    function handleDelete(club: AdminClub) {
        if (!window.confirm(`${club.name} silinsin mi? Yetkilileri de silinir.`)) return;
        run(() => deleteClub(club.id), "Kulüp silindi.");
    }

    function handleApprove(club: AdminClub, manager: ClubManager) {
        const question = `${manager.userName} (${manager.userEmail}), ${club.name} adına etkinlik açabilsin mi?`;
        if (!window.confirm(question)) return;
        run(() => setManagerStatus(manager.id, "Approved"), `${manager.userName} onaylandı.`);
    }

    function handleReject(manager: ClubManager) {
        const approved = manager.status === "Approved";
        if (approved && !window.confirm(`${manager.userName} yetkisini kaybetsin mi?`)) return;
        run(() => setManagerStatus(manager.id, "Rejected"), approved ? "Yetki alındı." : "İstek reddedildi.");
    }

    return (
        <section className="stack" aria-label="Kulüpler">
            <h2>Kulüpler</h2>
            <form className="card stack" onSubmit={handleCreate}>
                <label>
                    Yeni kulüp
                    <input
                        required
                        minLength={3}
                        maxLength={100}
                        placeholder="Tiyatro Kulübü"
                        value={name}
                        onChange={(e) => setName(e.target.value)}
                    />
                </label>
                <button type="submit" className="start" disabled={busy}>
                    Kulüp ekle
                </button>
            </form>

            <Messages message={message} error={error} />
            {!clubs && !error && <p>Yükleniyor…</p>}
            {clubs?.length === 0 && <p className="muted">Henüz kulüp yok.</p>}

            <ul className="list">
                {clubs?.map((club) => (
                    <li key={club.id}>
                        <div className="row between">
                            <h3>{club.name}</h3>
                            <div className="row">
                                <button type="button" disabled={busy} onClick={() => handleRename(club)}>
                                    Adını değiştir
                                </button>
                                <button type="button" className="danger" disabled={busy} onClick={() => handleDelete(club)}>
                                    Sil
                                </button>
                            </div>
                        </div>
                        {club.managers.length === 0 && <p className="muted">Yetkilisi yok.</p>}
                        <ul className="sublist">
                            {club.managers.map((manager) => (
                                <li key={manager.id}>
                                    <div className="row">
                                        <span>{manager.userName}</span>
                                        <Badge tone={MANAGER_TONES[manager.status]}>{MANAGER_LABELS[manager.status]}</Badge>
                                    </div>
                                    <p className="muted">{manager.userEmail}</p>
                                    <div className="row">
                                        {manager.status !== "Approved" && (
                                            <button
                                                type="button"
                                                className="primary"
                                                disabled={busy}
                                                onClick={() => handleApprove(club, manager)}
                                            >
                                                Onayla
                                            </button>
                                        )}
                                        {manager.status !== "Rejected" && (
                                            <button type="button" disabled={busy} onClick={() => handleReject(manager)}>
                                                {manager.status === "Approved" ? "Yetkiyi al" : "Reddet"}
                                            </button>
                                        )}
                                    </div>
                                </li>
                            ))}
                        </ul>
                    </li>
                ))}
            </ul>
        </section>
    );
}
