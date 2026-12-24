import { useCallback, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { getSession } from "../api/authApi";
import {
    acceptApplication,
    applyToRole,
    deleteProject,
    getProject,
    listMyApplications,
    listProjectApplications,
    rejectApplication,
    removeMember,
    setProjectStatus,
    setRoleClosed,
    withdrawOrLeave,
    type IncomingApplication,
    type MyApplication,
    type ProjectPost,
} from "../api/projectApi";
import { usePageData } from "../hooks/usePageData";
import { APPLICATION_LABELS, formatDate } from "../projectText";

interface Detail {
    project: ProjectPost;
    isOwner: boolean;
    incoming: IncomingApplication[]; // Sahibiysem gelen başvurular
    mine: MyApplication[]; // Değilsem bu ilana yaptığım başvurular
}

async function loadDetail(postId: string): Promise<Detail> {
    const project = await getProject(postId);
    const isOwner = project.ownerUserId === getSession()?.userId;

    // Gelen başvuruları API yalnızca ilan sahibine verir (başkasına 403).
    if (isOwner) return { project, isOwner, incoming: await listProjectApplications(postId), mine: [] };

    const mine = await listMyApplications();
    return { project, isOwner, incoming: [], mine: mine.filter((a) => a.postId === postId) };
}

type Run = (action: () => Promise<unknown>, successMessage: string) => Promise<boolean>;

function ApplyForm({
    busy,
    contactEmail,
    onContactEmailChange,
    onApply,
}: {
    busy: boolean;
    contactEmail: string;
    onContactEmailChange: (value: string) => void;
    onApply: (message: string) => void;
}) {
    const [message, setMessage] = useState("");

    return (
        <form
            onSubmit={(e) => {
                e.preventDefault();
                onApply(message);
            }}
            style={{ display: "grid", gap: 8, marginTop: 8 }}
        >
            <textarea
                required
                minLength={10}
                maxLength={1000}
                rows={3}
                aria-label="Başvuru mesajı"
                placeholder="Kısaca kendini tanıt (en az 10 karakter)"
                value={message}
                onChange={(e) => setMessage(e.target.value)}
            />
            <input
                type="email"
                required
                maxLength={254}
                aria-label="İletişim e-postan"
                placeholder="İletişim e-postan (yalnızca kabul edilirsen görünür)"
                value={contactEmail}
                onChange={(e) => onContactEmailChange(e.target.value)}
            />
            <button type="submit" disabled={busy}>
                Bu role başvur
            </button>
        </form>
    );
}

function OwnerApplication({ application, busy, run }: { application: IncomingApplication; busy: boolean; run: Run }) {
    const { id, applicantName, status } = application;

    function handleRemove() {
        if (!window.confirm(`${applicantName} ekipten çıkarılsın mı?`)) return;
        run(() => removeMember(id), `${applicantName} ekipten çıkarıldı.`);
    }

    return (
        <li>
            <Link to={`/profil/${application.applicantUserId}`}>{applicantName}</Link> —{" "}
            <strong>{APPLICATION_LABELS[status]}</strong>{" "}
            {status === "Pending" && (
                <>
                    <button
                        type="button"
                        disabled={busy}
                        onClick={() => run(() => acceptApplication(id), `${applicantName} ekibe katıldı.`)}
                    >
                        Kabul et
                    </button>{" "}
                    <button
                        type="button"
                        disabled={busy}
                        onClick={() => run(() => rejectApplication(id), "Başvuru reddedildi.")}
                    >
                        Reddet
                    </button>
                </>
            )}
            {status === "Accepted" && (
                <button type="button" disabled={busy} onClick={handleRemove}>
                    Ekipten çıkar
                </button>
            )}
            <p style={{ margin: "4px 0", whiteSpace: "pre-wrap" }}>{application.message}</p>
            {application.contactEmail && (
                <p style={{ margin: "4px 0" }}>
                    İletişim: <a href={`mailto:${application.contactEmail}`}>{application.contactEmail}</a>
                </p>
            )}
        </li>
    );
}

export function ProjectDetailPage() {
    const { postId = "" } = useParams();
    const navigate = useNavigate();
    const load = useCallback(() => loadDetail(postId), [postId]);
    const { data, busy, message, error, run } = usePageData(load);
    const [contactEmail, setContactEmail] = useState(""); // İkinci role başvururken tekrar yazılmasın
    const [linkMessage, setLinkMessage] = useState("");
    const [deleteError, setDeleteError] = useState("");

    if (!data) {
        return (
            <div style={{ maxWidth: 720, margin: "2rem auto" }}>
                {error ? <p style={{ color: "crimson" }}>{error}</p> : <p>Yükleniyor…</p>}
                <Link to="/projeler">İlanlara dön</Link>
            </div>
        );
    }

    const { project, isOwner, incoming, mine } = data;

    async function copyLink() {
        try {
            await navigator.clipboard.writeText(window.location.href);
            setLinkMessage("Link kopyalandı.");
        } catch {
            setLinkMessage(window.location.href); // Tarayıcı izin vermezse elle kopyalansın
        }
    }

    // Silinen ilan yeniden yüklenemeyeceği için "run" yerine listeye dönüyoruz.
    async function handleDelete() {
        if (!window.confirm("İlan silinsin mi? Bütün başvurular da silinir, geri alınamaz.")) return;
        try {
            await deleteProject(project.id);
            navigate("/projeler");
        } catch (err) {
            setDeleteError(err instanceof Error ? err.message : "İlan silinemedi.");
        }
    }

    function handleWithdraw(application: MyApplication) {
        const leaving = application.status === "Accepted";
        if (leaving && !window.confirm("Projeden ayrılmak istiyor musun?")) return;
        run(() => withdrawOrLeave(application.id), leaving ? "Projeden ayrıldın." : "Başvurun geri çekildi.");
    }

    return (
        <div style={{ maxWidth: 720, margin: "2rem auto", display: "grid", gap: 16 }}>
            <Link to="/projeler">← İlanlar</Link>
            <h1>{project.title}</h1>
            <p>
                {project.competitionOrTopic} —{" "}
                <Link to={`/profil/${project.ownerUserId}`}>{project.ownerName}</Link>
                {project.applicationDeadline && <> — Son başvuru: {formatDate(project.applicationDeadline)}</>}
                {!project.acceptsApplications && <strong> — Başvuruya kapalı</strong>}
            </p>
            <p style={{ whiteSpace: "pre-wrap" }}>{project.description}</p>

            <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                <button type="button" onClick={copyLink}>
                    Linki kopyala
                </button>
                {isOwner && (
                    <>
                        <button
                            type="button"
                            disabled={busy}
                            onClick={() =>
                                project.status === "Open"
                                    ? run(() => setProjectStatus(project.id, "Closed"), "İlan başvuruya kapatıldı.")
                                    : run(() => setProjectStatus(project.id, "Open"), "İlan yeniden açıldı.")
                            }
                        >
                            {project.status === "Open" ? "İlanı kapat" : "İlanı yeniden aç"}
                        </button>
                        <button type="button" disabled={busy} onClick={handleDelete}>
                            İlanı sil
                        </button>
                    </>
                )}
                {linkMessage && <span>{linkMessage}</span>}
            </div>

            {message && <p style={{ color: "green" }}>{message}</p>}
            {(error || deleteError) && <p style={{ color: "crimson" }}>{error || deleteError}</p>}

            {project.roles.map((role) => {
                const myApplication = mine.find((a) => a.roleId === role.id);
                const roleApplications = incoming.filter((a) => a.roleId === role.id);

                return (
                    <section key={role.id} aria-label={role.title} style={{ border: "1px solid #ccc", padding: 12 }}>
                        <h2 style={{ marginTop: 0 }}>
                            {role.title} {role.isClosed && <em>(bulundu)</em>}
                        </h2>
                        <p>
                            {role.requiredSkills.length > 0 && <>Yetenekler: {role.requiredSkills.join(", ")} — </>}
                            Aranan: {role.capacity} kişi — Ekipte: {role.acceptedCount}
                        </p>

                        {isOwner && (
                            <>
                                <button
                                    type="button"
                                    disabled={busy}
                                    onClick={() =>
                                        run(
                                            () => setRoleClosed(project.id, role.id, !role.isClosed),
                                            role.isClosed ? "Rol yeniden açıldı." : "Rol kapatıldı."
                                        )
                                    }
                                >
                                    {role.isClosed ? "Rolü yeniden aç" : "Buldum, rolü kapat"}
                                </button>
                                <h3>Başvurular ({roleApplications.length})</h3>
                                <ul>
                                    {roleApplications.map((a) => (
                                        <OwnerApplication key={a.id} application={a} busy={busy} run={run} />
                                    ))}
                                </ul>
                            </>
                        )}

                        {myApplication && (
                            <p>
                                Başvurun: <strong>{APPLICATION_LABELS[myApplication.status]}</strong>{" "}
                                {(myApplication.status === "Pending" || myApplication.status === "Accepted") && (
                                    <button type="button" disabled={busy} onClick={() => handleWithdraw(myApplication)}>
                                        {myApplication.status === "Accepted" ? "Projeden ayrıl" : "Geri çek"}
                                    </button>
                                )}
                                {myApplication.ownerContactEmail && (
                                    <>
                                        <br />
                                        İlan sahibine ulaş:{" "}
                                        <a href={`mailto:${myApplication.ownerContactEmail}`}>
                                            {myApplication.ownerContactEmail}
                                        </a>
                                    </>
                                )}
                            </p>
                        )}

                        {!isOwner && !myApplication && role.acceptsApplications && (
                            <ApplyForm
                                busy={busy}
                                contactEmail={contactEmail}
                                onContactEmailChange={setContactEmail}
                                onApply={(text) =>
                                    run(
                                        () => applyToRole(project.id, role.id, { message: text, contactEmail }),
                                        `${role.title} rolüne başvurdun.`
                                    )
                                }
                            />
                        )}
                    </section>
                );
            })}
        </div>
    );
}
