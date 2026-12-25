import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import {
    createListing,
    listListings,
    listMyListings,
    listMyRequests,
    uploadPhoto,
    type Listing,
    type ListingCategory,
    type ListingInput,
    type ListingType,
} from "../api/sharingApi";
import { ListingForm, type PhotoChange } from "../components/ListingForm";
import { ListingPhoto } from "../components/ListingPhoto";
import { Badge, Messages } from "../components/ui";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";
import { CATEGORIES, CATEGORY_LABELS, REQUEST_LABELS, REQUEST_TONES, TYPE_LABELS, TYPE_TONES } from "../sharingText";

// Üç liste birbirini beklemez, aynı anda istenir.
async function loadPage() {
    const [listings, myListings, myRequests] = await Promise.all([listListings(), listMyListings(), listMyRequests()]);
    return { listings, myListings, myRequests };
}

const TYPE_FILTERS: { value: ListingType | "All"; label: string }[] = [
    { value: "All", label: "Hepsi" },
    { value: "Offer", label: "Verilenler" },
    { value: "Wanted", label: "Arananlar" },
];

function ListingCard({ listing }: { listing: Listing }) {
    return (
        <li className={listing.photoId ? "with-photo" : ""}>
            {listing.photoId && <ListingPhoto photoId={listing.photoId} alt="" className="thumb" />}
            <div className="stack">
                <div className="row between">
                    <h3>
                        <Link to={`/paylasim/${listing.id}`}>{listing.title}</Link>
                    </h3>
                    <div className="row">
                        {listing.status === "Closed" && <Badge tone="off">Kapandı</Badge>}
                        {listing.status === "Open" && !listing.acceptsRequests && <Badge tone="off">Kişi seçildi</Badge>}
                        <Badge tone={TYPE_TONES[listing.type]}>{TYPE_LABELS[listing.type]}</Badge>
                    </div>
                </div>
                <p className="muted">
                    {CATEGORY_LABELS[listing.category]} · {listing.ownerName}
                </p>
            </div>
        </li>
    );
}

export function SharingPage() {
    const navigate = useNavigate();
    const { data, error, refresh } = usePageData(loadPage);
    useAutoRefresh(refresh);
    const [showForm, setShowForm] = useState(false);
    const [type, setType] = useState<ListingType | "All">("All");
    const [category, setCategory] = useState<ListingCategory | "All">("All");

    // İlan açıldıktan sonra fotoğraf yüklenemezse ilan kaybolmaz; detay sayfası durumu söyler.
    async function handleCreate(input: ListingInput, photo: PhotoChange) {
        const created = await createListing(input);
        const photoFailed = photo
            ? await uploadPhoto(created.id, photo).then(
                  () => false,
                  () => true
              )
            : false;
        navigate(`/paylasim/${created.id}`, { state: { photoFailed } });
    }

    const listings =
        data?.listings.filter(
            (listing) => (type === "All" || listing.type === type) && (category === "All" || listing.category === category)
        ) ?? [];

    return (
        <div className="page">
            <div className="row between">
                <h1>Eşya paylaşımı</h1>
                <button type="button" className={showForm ? "" : "primary"} onClick={() => setShowForm(!showForm)}>
                    {showForm ? "Vazgeç" : "Yeni ilan aç"}
                </button>
            </div>
            <p className="muted">İşi biten kitabını, Arduino'nu, ders malzemeni ihtiyacı olan bir arkadaşına ver.</p>
            {showForm && <ListingForm submitLabel="İlanı yayınla" onSubmit={handleCreate} />}

            <Messages error={error} />
            {!data && !error && <p>Yükleniyor…</p>}
            {data && (
                <>
                    <section className="stack">
                        <h2>Açık ilanlar ({listings.length})</h2>
                        <div className="row">
                            {TYPE_FILTERS.map(({ value, label }) => (
                                <button
                                    key={value}
                                    type="button"
                                    className={type === value ? "primary" : ""}
                                    aria-pressed={type === value}
                                    onClick={() => setType(value)}
                                >
                                    {label}
                                </button>
                            ))}
                        </div>
                        <label>
                            Kategori
                            <select
                                value={category}
                                onChange={(e) => setCategory(e.target.value as ListingCategory | "All")}
                            >
                                <option value="All">Bütün kategoriler</option>
                                {CATEGORIES.map((value) => (
                                    <option key={value} value={value}>{CATEGORY_LABELS[value]}</option>
                                ))}
                            </select>
                        </label>
                        {listings.length === 0 && <p className="muted">Burada açık ilan yok.</p>}
                        <ul className="list">
                            {listings.map((listing) => (
                                <ListingCard key={listing.id} listing={listing} />
                            ))}
                        </ul>
                    </section>

                    <section className="stack">
                        <h2>İlanlarım ({data.myListings.length})</h2>
                        {data.myListings.length === 0 && <p className="muted">Henüz ilan açmadın.</p>}
                        <ul className="list">
                            {data.myListings.map((listing) => (
                                <ListingCard key={listing.id} listing={listing} />
                            ))}
                        </ul>
                    </section>

                    <section className="stack">
                        <h2>İsteklerim ({data.myRequests.length})</h2>
                        {data.myRequests.length === 0 && <p className="muted">Henüz bir ilana istek göndermedin.</p>}
                        <ul className="list">
                            {data.myRequests.map((request) => (
                                <li key={request.id}>
                                    <div className="row between">
                                        <h3>
                                            <Link to={`/paylasim/${request.listingId}`}>{request.listingTitle}</Link>
                                        </h3>
                                        <Badge tone={REQUEST_TONES[request.status]}>{REQUEST_LABELS[request.status]}</Badge>
                                    </div>
                                    <p className="muted">
                                        {TYPE_LABELS[request.listingType]} · {request.ownerName}
                                    </p>
                                </li>
                            ))}
                        </ul>
                    </section>
                </>
            )}
        </div>
    );
}
