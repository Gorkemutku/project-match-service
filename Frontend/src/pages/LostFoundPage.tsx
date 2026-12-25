import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import {
    createItem,
    listItems,
    listMyClaims,
    listMyItems,
    type Item,
    type ItemType,
    type NewItem,
} from "../api/lostFoundApi";
import { ItemForm } from "../components/ItemForm";
import { Badge, Messages } from "../components/ui";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";
import { CLAIM_LABELS, CLAIM_TONES, TYPE_LABELS, TYPE_TONES } from "../lostFoundText";
import { formatDate } from "../projectText";

// Üç liste birbirini beklemez, aynı anda istenir.
async function loadPage() {
    const [items, myItems, myClaims] = await Promise.all([listItems(), listMyItems(), listMyClaims()]);
    return { items, myItems, myClaims };
}

const FILTERS: { value: ItemType | "All"; label: string }[] = [
    { value: "All", label: "Hepsi" },
    { value: "Lost", label: "Kayıplar" },
    { value: "Found", label: "Bulunanlar" },
];

function ItemCard({ item }: { item: Item }) {
    return (
        <li>
            <div className="row between">
                <h3>
                    <Link to={`/kayip-esya/${item.id}`}>{item.title}</Link>
                </h3>
                <div className="row">
                    {item.status === "Returned" && <Badge tone="off">Sahibine ulaştı</Badge>}
                    <Badge tone={TYPE_TONES[item.type]}>{TYPE_LABELS[item.type]}</Badge>
                </div>
            </div>
            <p className="muted">
                {item.location} · {formatDate(item.eventDate)} · {item.ownerName}
            </p>
        </li>
    );
}

export function LostFoundPage() {
    const navigate = useNavigate();
    const { data, error, refresh } = usePageData(loadPage);
    useAutoRefresh(refresh);
    const [showForm, setShowForm] = useState(false);
    const [filter, setFilter] = useState<ItemType | "All">("All");

    async function handleCreate(item: NewItem) {
        const created = await createItem(item);
        navigate(`/kayip-esya/${created.id}`);
    }

    const items = data?.items.filter((item) => filter === "All" || item.type === filter) ?? [];

    return (
        <div className="page">
            <div className="row between">
                <h1>Kayıp eşya</h1>
                <button type="button" className={showForm ? "" : "primary"} onClick={() => setShowForm(!showForm)}>
                    {showForm ? "Vazgeç" : "Yeni ilan aç"}
                </button>
            </div>
            {showForm && <ItemForm onSubmit={handleCreate} />}

            <Messages error={error} />
            {!data && !error && <p>Yükleniyor…</p>}
            {data && (
                <>
                    <section className="stack">
                        <h2>Açık ilanlar ({items.length})</h2>
                        <div className="row">
                            {FILTERS.map(({ value, label }) => (
                                <button
                                    key={value}
                                    type="button"
                                    className={filter === value ? "primary" : ""}
                                    aria-pressed={filter === value}
                                    onClick={() => setFilter(value)}
                                >
                                    {label}
                                </button>
                            ))}
                        </div>
                        {items.length === 0 && <p className="muted">Burada açık ilan yok.</p>}
                        <ul className="list">
                            {items.map((item) => (
                                <ItemCard key={item.id} item={item} />
                            ))}
                        </ul>
                    </section>

                    <section className="stack">
                        <h2>İlanlarım ({data.myItems.length})</h2>
                        {data.myItems.length === 0 && <p className="muted">Henüz ilan açmadın.</p>}
                        <ul className="list">
                            {data.myItems.map((item) => (
                                <ItemCard key={item.id} item={item} />
                            ))}
                        </ul>
                    </section>

                    <section className="stack">
                        <h2>Yanıtlarım ({data.myClaims.length})</h2>
                        {data.myClaims.length === 0 && <p className="muted">Henüz bir ilana yanıt vermedin.</p>}
                        <ul className="list">
                            {data.myClaims.map((claim) => (
                                <li key={claim.id}>
                                    <div className="row between">
                                        <h3>
                                            <Link to={`/kayip-esya/${claim.itemId}`}>{claim.itemTitle}</Link>
                                        </h3>
                                        <Badge tone={CLAIM_TONES[claim.status]}>{CLAIM_LABELS[claim.status]}</Badge>
                                    </div>
                                    <p className="muted">
                                        {TYPE_LABELS[claim.itemType]} · {claim.ownerName}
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
