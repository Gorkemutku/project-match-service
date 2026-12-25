import { useState } from "react";
import type { ItemType, NewItem } from "../api/lostFoundApi";
import { Messages } from "./ui";

function today() {
    return new Date().toLocaleDateString("sv-SE", { timeZone: "Europe/Istanbul" }); // YYYY-MM-DD
}

export function ItemForm({ onSubmit }: { onSubmit: (item: NewItem) => Promise<void> }) {
    const [type, setType] = useState<ItemType>("Lost");
    const [title, setTitle] = useState("");
    const [description, setDescription] = useState("");
    const [location, setLocation] = useState("");
    const [eventDate, setEventDate] = useState(today);
    const [question, setQuestion] = useState("");
    const [contactEmail, setContactEmail] = useState("");
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");

    const isFound = type === "Found";

    async function handleSubmit(e: React.FormEvent) {
        e.preventDefault();
        setBusy(true);
        setError("");
        try {
            await onSubmit({
                type,
                title,
                description,
                location,
                eventDate,
                question: isFound ? question : null,
                contactEmail,
            });
        } catch (err) {
            setError(err instanceof Error ? err.message : "İlan açılamadı.");
        } finally {
            setBusy(false);
        }
    }

    return (
        <form onSubmit={handleSubmit} className="card stack">
            <label>
                Ne oldu?
                <select value={type} onChange={(e) => setType(e.target.value as ItemType)}>
                    <option value="Lost">Eşyamı kaybettim</option>
                    <option value="Found">Bir eşya buldum</option>
                </select>
            </label>
            <label>
                Başlık
                <input
                    required
                    minLength={3}
                    maxLength={150}
                    placeholder="Siyah cüzdan"
                    value={title}
                    onChange={(e) => setTitle(e.target.value)}
                />
            </label>
            <div className="columns">
                <label>
                    {isFound ? "Nerede buldun?" : "Nerede kaybettin?"}
                    <input
                        required
                        maxLength={150}
                        placeholder="Kütüphane 2. kat"
                        value={location}
                        onChange={(e) => setLocation(e.target.value)}
                    />
                </label>
                <label>
                    Hangi gün?
                    <input
                        type="date"
                        required
                        max={today()}
                        value={eventDate}
                        onChange={(e) => setEventDate(e.target.value)}
                    />
                </label>
            </div>
            <label>
                Açıklama
                <textarea
                    required
                    rows={3}
                    maxLength={2000}
                    value={description}
                    onChange={(e) => setDescription(e.target.value)}
                />
            </label>
            {isFound && (
                <label>
                    Sahibine soracağın soru
                    <input
                        required
                        maxLength={300}
                        placeholder="İçinde hangi kart vardı?"
                        value={question}
                        onChange={(e) => setQuestion(e.target.value)}
                    />
                    <span className="muted">Cevabını yalnızca gerçek sahibi bilmeli. Cevabı ilana yazma.</span>
                </label>
            )}
            <label>
                İletişim e-postan (yalnızca onayladığın kişi görür)
                <input
                    type="email"
                    required
                    maxLength={254}
                    value={contactEmail}
                    onChange={(e) => setContactEmail(e.target.value)}
                />
            </label>
            <Messages error={error} />
            <button type="submit" disabled={busy}>
                İlanı yayınla
            </button>
        </form>
    );
}
