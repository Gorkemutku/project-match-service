import { Link } from "react-router-dom";
import { listMyApplications, withdrawOrLeave, type MyApplication } from "../api/projectApi";
import { Badge, Messages } from "../components/ui";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";
import { APPLICATION_LABELS, APPLICATION_TONES } from "../projectText";

export function MyApplicationsPage() {
    const { data: applications, busy, message, error, run, refresh } = usePageData(listMyApplications);
    useAutoRefresh(refresh);

    function handleWithdraw(application: MyApplication) {
        const leaving = application.status === "Accepted";
        if (leaving && !window.confirm("Projeden ayrılmak istiyor musun?")) return;
        run(() => withdrawOrLeave(application.id), leaving ? "Projeden ayrıldın." : "Başvurun geri çekildi.");
    }

    return (
        <div className="page">
            <h1>Başvurularım</h1>
            <Messages message={message} error={error} />
            {!applications && !error && <p>Yükleniyor…</p>}
            {applications?.length === 0 && (
                <p>
                    Henüz başvurun yok. <Link to="/projeler">İlanlara göz at.</Link>
                </p>
            )}

            <ul className="list">
                {applications?.map((a) => (
                    <li key={a.id}>
                        <div className="row between">
                            <h2>
                                <Link to={`/projeler/${a.postId}`}>{a.postTitle}</Link>
                            </h2>
                            <Badge tone={APPLICATION_TONES[a.status]}>{APPLICATION_LABELS[a.status]}</Badge>
                        </div>
                        <p className="muted">
                            {a.roleTitle} · {a.ownerName}
                        </p>
                        {a.ownerContactEmail && (
                            <p>
                                İletişim: <a href={`mailto:${a.ownerContactEmail}`}>{a.ownerContactEmail}</a>
                            </p>
                        )}
                        {(a.status === "Pending" || a.status === "Accepted") && (
                            <button type="button" className="start" disabled={busy} onClick={() => handleWithdraw(a)}>
                                {a.status === "Accepted" ? "Projeden ayrıl" : "Geri çek"}
                            </button>
                        )}
                    </li>
                ))}
            </ul>
        </div>
    );
}
