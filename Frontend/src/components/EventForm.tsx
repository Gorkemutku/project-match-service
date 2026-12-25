import { useState } from "react";
import type { CampusEvent, EventInput } from "../api/eventsApi";
import { fromTimeInput, toTimeInput } from "../eventText";
import { Messages } from "./ui";

interface Props {
    initial?: CampusEvent; // Varsa düzenleme, yoksa yeni etkinlik
    submitLabel: string;
    onSubmit: (event: EventInput) => Promise<void>;
}

export function EventForm({ initial, submitLabel, onSubmit }: Props) {
    const [initialStart] = useState(() => (initial ? toTimeInput(initial.startsAt) : ""));
    const [title, setTitle] = useState(initial?.title ?? "");
    const [description, setDescription] = useState(initial?.description ?? "");
    const [location, setLocation] = useState(initial?.location ?? "");
    const [start, setStart] = useState(initialStart);
    const [end, setEnd] = useState(() => (initial ? toTimeInput(initial.endsAt) : ""));
    const [formUrl, setFormUrl] = useState(initial?.formUrl ?? "");
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");

    async function handleSubmit(e: React.FormEvent) {
        e.preventDefault();
        setBusy(true);
        setError("");
        try {
            await onSubmit({
                title,
                description,
                location,
                // Değişmeyen başlangıç aynen gider; sunucu başlamış etkinlikte buna bakar.
                startsAt: initial && start === initialStart ? initial.startsAt : fromTimeInput(start),
                endsAt: fromTimeInput(end),
                formUrl: formUrl.trim() || null,
            });
        } catch (err) {
            setError(err instanceof Error ? err.message : "Etkinlik kaydedilemedi.");
        } finally {
            setBusy(false);
        }
    }

    return (
        <form onSubmit={handleSubmit} className="stack">
            <label>
                Başlık
                <input
                    required
                    minLength={3}
                    maxLength={150}
                    placeholder="Tanışma toplantısı"
                    value={title}
                    onChange={(e) => setTitle(e.target.value)}
                />
            </label>
            <label>
                Yer
                <input
                    required
                    maxLength={150}
                    placeholder="Atatürk Kültür Merkezi"
                    value={location}
                    onChange={(e) => setLocation(e.target.value)}
                />
            </label>
            <div className="columns">
                <label>
                    Başlangıç
                    <input
                        type="datetime-local"
                        required
                        max="9999-12-30T23:59"
                        value={start}
                        onChange={(e) => setStart(e.target.value)}
                    />
                </label>
                <label>
                    Bitiş
                    <input
                        type="datetime-local"
                        required
                        min={start}
                        max="9999-12-30T23:59"
                        value={end}
                        onChange={(e) => setEnd(e.target.value)}
                    />
                </label>
            </div>
            <label>
                Açıklama
                <textarea
                    required
                    rows={4}
                    maxLength={3000}
                    value={description}
                    onChange={(e) => setDescription(e.target.value)}
                />
            </label>
            <label>
                Form linki (isteğe bağlı)
                <input
                    type="url"
                    maxLength={2000}
                    placeholder="https://forms.gle/..."
                    value={formUrl}
                    onChange={(e) => setFormUrl(e.target.value)}
                />
                <span className="muted">Google Forms gibi. Öğrenciler "Formu doldur" ile bu adrese gider.</span>
            </label>
            <Messages error={error} />
            <button type="submit" disabled={busy}>
                {submitLabel}
            </button>
        </form>
    );
}
