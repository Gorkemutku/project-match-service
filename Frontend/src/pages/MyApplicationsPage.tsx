import { Link } from "react-router-dom";
import { listMyApplications, withdrawOrLeave, type MyApplication } from "../api/projectApi";
import { usePageData } from "../hooks/usePageData";
import { APPLICATION_LABELS } from "../projectText";

export function MyApplicationsPage() {
    const { data: applications, busy, message, error, run } = usePageData(listMyApplications);

    function handleWithdraw(application: MyApplication) {
        const leaving = application.status === "Accepted";
        if (leaving && !window.confirm("Projeden ayrılmak istiyor musun?")) return;
        run(() => withdrawOrLeave(application.id), leaving ? "Projeden ayrıldın." : "Başvurun geri çekildi.");
    }

    return (
        <div style={{ maxWidth: 720, margin: "2rem auto", display: "grid", gap: 16 }}>
            <h1>Başvurularım</h1>
            {message && <p style={{ color: "green" }}>{message}</p>}
            {error && <p style={{ color: "crimson" }}>{error}</p>}
            {!applications && !error && <p>Yükleniyor…</p>}
            {applications?.length === 0 && (
                <p>
                    Henüz başvurun yok. <Link to="/projeler">İlanlara göz at.</Link>
                </p>
            )}

            <ul>
                {applications?.map((a) => (
                    <li key={a.id} style={{ marginBottom: 12 }}>
                        <Link to={`/projeler/${a.postId}`}>{a.postTitle}</Link> — {a.roleTitle} — {a.ownerName} —{" "}
                        <strong>{APPLICATION_LABELS[a.status]}</strong>{" "}
                        {(a.status === "Pending" || a.status === "Accepted") && (
                            <button type="button" disabled={busy} onClick={() => handleWithdraw(a)}>
                                {a.status === "Accepted" ? "Projeden ayrıl" : "Geri çek"}
                            </button>
                        )}
                        {a.ownerContactEmail && (
                            <>
                                <br />
                                İletişim: <a href={`mailto:${a.ownerContactEmail}`}>{a.ownerContactEmail}</a>
                            </>
                        )}
                    </li>
                ))}
            </ul>
        </div>
    );
}
