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
    updateProject,
    withdrawOrLeave,
    type IncomingApplication,
    type MyApplication,
    type ProjectInput,
    type ProjectPost,
} from "../api/projectApi";
import { ProjectForm } from "../components/ProjectForm";
import { Badge, Messages, Skills } from "../components/ui";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";
import { APPLICATION_LABELS, APPLICATION_TONES, formatDate } from "../projectText";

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
            className="stack"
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
            <div className="row">
                <Link to={`/profil/${application.applicantUserId}`}>{applicantName}</Link>
                <Badge tone={APPLICATION_TONES[status]}>{APPLICATION_LABELS[status]}</Badge>
            </div>
            <p className="user-text">{application.message}</p>
            {application.contactEmail && (
                <p>
                    İletişim: <a href={`mailto:${application.contactEmail}`}>{application.contactEmail}</a>
                </p>
            )}
            {status === "Pending" && (
                <div className="row">
                    <button
                        type="button"
                        className="primary"
                        disabled={busy}
                        onClick={() => run(() => acceptApplication(id), `${applicantName} ekibe katıldı.`)}
                    >
                        Kabul et
                    </button>
                    <button
                        type="button"
                        disabled={busy}
                        onClick={() => run(() => rejectApplication(id), "Başvuru reddedildi.")}
                    >
                        Reddet
                    </button>
                </div>
            )}
            {status === "Accepted" && (
                <button type="button" className="danger start" disabled={busy} onClick={handleRemove}>
                    Ekipten çıkar
                </button>
            )}
        </li>
    );
}

export function ProjectDetailPage() {
    const { postId = "" } = useParams();
    const navigate = useNavigate();
    const load = useCallback(() => loadDetail(postId), [postId]);
    const { data, busy, message, error, run, refresh } = usePageData(load);
    useAutoRefresh(refresh);
    const [contactEmail, setContactEmail] = useState(""); // İkinci role başvururken tekrar yazılmasın
    const [linkMessage, setLinkMessage] = useState("");
    const [deleteError, setDeleteError] = useState("");
    const [editing, setEditing] = useState(false);

    if (!data) {
        return (
            <div className="page">
                {error ? <Messages error={error} /> : <p>Yükleniyor…</p>}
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

    // Hata olursa form açık kalır ve mesajı kendisi gösterir; yazılanlar kaybolmaz.
    async function handleEdit(values: ProjectInput) {
        const removedRoles = project.roles.filter(
            (role) => !values.roles.some((r) => r.id === role.id) && incoming.some((a) => a.roleId === role.id)
        );
        if (removedRoles.length > 0) {
            const names = removedRoles.map((role) => role.title).join(", ");
            if (!window.confirm(`Şu rollere gelen başvurular da silinecek: ${names}. Devam edilsin mi?`)) return;
        }

        await updateProject(project, values);
        await run(async () => {}, "İlan güncellendi.");
        setEditing(false);
    }

    function handleWithdraw(application: MyApplication) {
        const leaving = application.status === "Accepted";
        if (leaving && !window.confirm("Projeden ayrılmak istiyor musun?")) return;
        run(() => withdrawOrLeave(application.id), leaving ? "Projeden ayrıldın." : "Başvurun geri çekildi.");
    }

    if (editing) {
        return (
            <div className="page">
                <div className="row between">
                    <h1>İlanı düzenle</h1>
                    <button type="button" onClick={() => setEditing(false)}>
                        Vazgeç
                    </button>
                </div>
                <ProjectForm project={project} submitLabel="Değişiklikleri kaydet" onSubmit={handleEdit} />
            </div>
        );
    }

    return (
        <div className="page">
            <Link to="/projeler">← İlanlar</Link>
            <div className="row between">
                <h1>{project.title}</h1>
                {!project.acceptsApplications && <Badge tone="off">Başvuruya kapalı</Badge>}
            </div>
            <p className="muted">
                {project.competitionOrTopic} ·{" "}
                <Link to={`/profil/${project.ownerUserId}`}>{project.ownerName}</Link>
                {project.applicationDeadline && <> · Son başvuru: {formatDate(project.applicationDeadline)}</>}
            </p>
            <p className="user-text">{project.description}</p>

            <div className="row">
                <button type="button" onClick={copyLink}>
                    Linki kopyala
                </button>
                {isOwner && (
                    <>
                        <button type="button" disabled={busy} onClick={() => setEditing(true)}>
                            İlanı düzenle
                        </button>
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
                        <button type="button" className="danger" disabled={busy} onClick={handleDelete}>
                            İlanı sil
                        </button>
                    </>
                )}
                {linkMessage && <span role="status">{linkMessage}</span>}
            </div>

            <Messages message={message} error={error || deleteError} />

            {project.roles.map((role) => {
                const myApplication = mine.find((a) => a.roleId === role.id);
                const roleApplications = incoming.filter((a) => a.roleId === role.id);

                return (
                    <section key={role.id} aria-label={role.title} className="card stack">
                        <div className="row between">
                            <h2>{role.title}</h2>
                            {role.isClosed && <Badge tone="off">Bulundu</Badge>}
                        </div>
                        <Skills skills={role.requiredSkills} />
                        <p className="muted">
                            Aranan: {role.capacity} kişi · Ekipte: {role.acceptedCount}
                        </p>

                        {isOwner && (
                            <>
                                <button
                                    type="button"
                                    className="start"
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
                                <ul className="sublist">
                                    {roleApplications.map((a) => (
                                        <OwnerApplication key={a.id} application={a} busy={busy} run={run} />
                                    ))}
                                </ul>
                            </>
                        )}

                        {myApplication && (
                            <div className="row">
                                Başvurun:
                                <Badge tone={APPLICATION_TONES[myApplication.status]}>
                                    {APPLICATION_LABELS[myApplication.status]}
                                </Badge>
                                {(myApplication.status === "Pending" || myApplication.status === "Accepted") && (
                                    <button type="button" disabled={busy} onClick={() => handleWithdraw(myApplication)}>
                                        {myApplication.status === "Accepted" ? "Projeden ayrıl" : "Geri çek"}
                                    </button>
                                )}
                            </div>
                        )}
                        {myApplication?.ownerContactEmail && (
                            <p>
                                İlan sahibine ulaş:{" "}
                                <a href={`mailto:${myApplication.ownerContactEmail}`}>
                                    {myApplication.ownerContactEmail}
                                </a>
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
