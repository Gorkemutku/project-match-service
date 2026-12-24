import { listComplaints, setComplaintDismissed, type AdminComplaint } from "../api/foodQrApi";
import { Badge, Messages } from "../components/ui";
import { COMPLAINT_LABELS, PERIOD_LABELS } from "../foodText";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";
import { formatDate } from "../projectText";

function formatTime(value: string) {
    return new Date(value).toLocaleString("tr-TR", { dateStyle: "short", timeStyle: "short" });
}

export function AdminPage() {
    const { data: complaints, busy, message, error, run, refresh } = usePageData(listComplaints);
    useAutoRefresh(refresh);

    function handleToggle(complaint: AdminComplaint) {
        const dismiss = !complaint.dismissedAt;
        const question = dismiss
            ? `${complaint.sellerName} hakkındaki şikayet geçersiz sayılsın mı?`
            : `${complaint.sellerName} hakkındaki şikayet yeniden geçerli olsun mu?`;
        if (!window.confirm(question)) return;
        run(
            () => setComplaintDismissed(complaint.id, dismiss),
            dismiss ? "Şikayet geçersiz sayıldı." : "Şikayet yeniden geçerli."
        );
    }

    return (
        <div className="page">
            <h1>Şikayetler</h1>
            <Messages message={message} error={error} />
            {!complaints && !error && <p>Yükleniyor…</p>}
            {complaints?.length === 0 && <p className="muted">Hiç şikayet yok.</p>}

            <ul className="list">
                {complaints?.map((c) => (
                    <li key={c.id}>
                        <div className="row between">
                            <h2>{c.sellerName}</h2>
                            {c.sellerIsUntrusted ? (
                                <Badge tone="bad">Güvensiz ({c.sellerComplaintCount} kişi)</Badge>
                            ) : (
                                <Badge tone="ok">İlan açabilir</Badge>
                            )}
                        </div>
                        <p>{COMPLAINT_LABELS[c.reason]}</p>
                        <p className="muted">
                            Şikayet eden: {c.reporterName} · {formatTime(c.createdAt)}
                            <br />
                            Yemek: {formatDate(c.mealDate)} · {PERIOD_LABELS[c.mealPeriod]}
                        </p>
                        {c.dismissedAt && (
                            <div className="row">
                                <Badge tone="off">Geçersiz</Badge>
                                <span className="muted">
                                    {c.dismissedByName} · {formatTime(c.dismissedAt)}
                                </span>
                            </div>
                        )}
                        <button
                            type="button"
                            className={c.dismissedAt ? "start" : "danger start"}
                            disabled={busy}
                            onClick={() => handleToggle(c)}
                        >
                            {c.dismissedAt ? "Yeniden geçerli say" : "Geçersiz say"}
                        </button>
                    </li>
                ))}
            </ul>
        </div>
    );
}
