import { useState } from "react";
import type { Listing, ListingCategory, ListingInput, ListingType } from "../api/sharingApi";
import { CATEGORIES, CATEGORY_LABELS } from "../sharingText";
import { shrinkPhoto } from "../shrinkPhoto";
import { BlobImage, ListingPhoto } from "./ListingPhoto";
import { Messages } from "./ui";

// undefined: fotoğrafa dokunma, null: kaldır, Blob: yeni fotoğraf
export type PhotoChange = Blob | null | undefined;

interface Props {
    initial?: Listing; // Varsa düzenleme, yoksa yeni ilan
    submitLabel: string;
    onSubmit: (listing: ListingInput, photo: PhotoChange) => Promise<void>;
}

export function ListingForm({ initial, submitLabel, onSubmit }: Props) {
    const [type, setType] = useState<ListingType>(initial?.type ?? "Offer");
    const [category, setCategory] = useState<ListingCategory>(initial?.category ?? "Book");
    const [title, setTitle] = useState(initial?.title ?? "");
    const [description, setDescription] = useState(initial?.description ?? "");
    const [contactEmail, setContactEmail] = useState(initial?.contactEmail ?? "");
    const [photo, setPhoto] = useState<PhotoChange>(undefined);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");

    const isOffer = type === "Offer";
    const savedPhotoId = photo === undefined ? initial?.photoId : null;
    const hasPhoto = Boolean(photo || savedPhotoId);

    async function handlePhoto(e: React.ChangeEvent<HTMLInputElement>) {
        const file = e.target.files?.[0];
        if (!file) return;

        setBusy(true);
        setError("");
        try {
            setPhoto(await shrinkPhoto(file));
        } catch (err) {
            setError(err instanceof Error ? err.message : "Fotoğraf hazırlanamadı.");
        } finally {
            setBusy(false);
        }
    }

    async function handleSubmit(e: React.FormEvent) {
        e.preventDefault();
        setBusy(true);
        setError("");
        try {
            await onSubmit({ type, category, title, description, contactEmail }, photo);
        } catch (err) {
            setError(err instanceof Error ? err.message : "İlan kaydedilemedi.");
        } finally {
            setBusy(false);
        }
    }

    return (
        <form onSubmit={handleSubmit} className="card stack">
            <div className="columns">
                {!initial && (
                    <label>
                        Ne yapmak istiyorsun?
                        <select value={type} onChange={(e) => setType(e.target.value as ListingType)}>
                            <option value="Offer">Eşya veriyorum</option>
                            <option value="Wanted">Eşya arıyorum</option>
                        </select>
                    </label>
                )}
                <label>
                    Kategori
                    <select value={category} onChange={(e) => setCategory(e.target.value as ListingCategory)}>
                        {CATEGORIES.map((value) => (
                            <option key={value} value={value}>{CATEGORY_LABELS[value]}</option>
                        ))}
                    </select>
                </label>
            </div>
            <label>
                Başlık
                <input
                    required
                    minLength={3}
                    maxLength={150}
                    placeholder="Hazırlık B1 İngilizce kitap seti"
                    value={title}
                    onChange={(e) => setTitle(e.target.value)}
                />
            </label>
            <label>
                Açıklama
                <textarea
                    required
                    rows={3}
                    maxLength={2000}
                    placeholder={isOffer ? "Durumu nasıl, eksik parçası var mı?" : "Ne için lazım, hangi sürüm olmalı?"}
                    value={description}
                    onChange={(e) => setDescription(e.target.value)}
                />
            </label>
            {!hasPhoto && (
                <label>
                    Fotoğraf (isteğe bağlı)
                    <input type="file" accept="image/*" disabled={busy} onChange={handlePhoto} />
                </label>
            )}
            {photo && <BlobImage blob={photo} alt="Seçtiğin fotoğraf" className="photo" />}
            {savedPhotoId && <ListingPhoto photoId={savedPhotoId} alt="İlanın fotoğrafı" className="photo" />}
            {hasPhoto && (
                <button type="button" className="start" disabled={busy} onClick={() => setPhoto(null)}>
                    Fotoğrafı kaldır
                </button>
            )}
            <label>
                İletişim e-postan (yalnızca seçtiğin kişi görür)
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
                {submitLabel}
            </button>
        </form>
    );
}
