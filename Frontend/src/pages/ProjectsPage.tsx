import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { createProject, listProjects } from "../api/projectApi";
import { Badge, Messages } from "../components/ui";
import { usePageData } from "../hooks/usePageData";
import { formatDate, splitSkills } from "../projectText";

interface RoleDraft {
    key: number; // React'in satırları karıştırmaması için; API'ye gönderilmez.
    title: string;
    skills: string;
    capacity: number;
}

function NewProjectForm() {
    const navigate = useNavigate();
    const [title, setTitle] = useState("");
    const [topic, setTopic] = useState("");
    const [description, setDescription] = useState("");
    const [contactEmail, setContactEmail] = useState("");
    const [deadline, setDeadline] = useState("");
    const [roles, setRoles] = useState<RoleDraft[]>([{ key: 0, title: "", skills: "", capacity: 1 }]);
    const [nextKey, setNextKey] = useState(1);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");

    function updateRole(key: number, change: Partial<RoleDraft>) {
        setRoles(roles.map((role) => (role.key === key ? { ...role, ...change } : role)));
    }

    function addRole() {
        setRoles([...roles, { key: nextKey, title: "", skills: "", capacity: 1 }]);
        setNextKey(nextKey + 1);
    }

    async function handleSubmit(e: React.FormEvent) {
        e.preventDefault();
        setBusy(true);
        setError("");

        try {
            const created = await createProject({
                title,
                competitionOrTopic: topic,
                description,
                contactEmail,
                applicationDeadline: deadline || null,
                roles: roles.map((role) => ({
                    title: role.title,
                    requiredSkills: splitSkills(role.skills),
                    capacity: role.capacity,
                })),
            });
            navigate(`/projeler/${created.id}`);
        } catch (err) {
            setError(err instanceof Error ? err.message : "İlan açılamadı.");
            setBusy(false);
        }
    }

    return (
        <form onSubmit={handleSubmit} className="card stack">
            <label>
                Başlık
                <input
                    required
                    maxLength={150}
                    placeholder="Turkcell yarışması için ekip arıyorum"
                    value={title}
                    onChange={(e) => setTitle(e.target.value)}
                />
            </label>
            <label>
                Yarışma veya konu
                <input
                    required
                    maxLength={150}
                    value={topic}
                    onChange={(e) => setTopic(e.target.value)}
                />
            </label>
            <label>
                Açıklama
                <textarea
                    required
                    rows={4}
                    maxLength={4000}
                    value={description}
                    onChange={(e) => setDescription(e.target.value)}
                />
            </label>
            <label>
                İletişim e-postan (yalnızca ekibe kabul ettiklerin görür)
                <input
                    type="email"
                    required
                    maxLength={254}
                    value={contactEmail}
                    onChange={(e) => setContactEmail(e.target.value)}
                />
            </label>
            <label>
                Son başvuru tarihi (isteğe bağlı)
                <input type="date" value={deadline} onChange={(e) => setDeadline(e.target.value)} />
            </label>

            <h3>Aranan roller</h3>
            {roles.map((role, index) => (
                <fieldset key={role.key}>
                    <legend>{index + 1}. rol</legend>
                    <input
                        required
                        minLength={2}
                        maxLength={100}
                        aria-label="Rol adı"
                        placeholder="Rol adı: Frontend geliştirici, İktisat…"
                        value={role.title}
                        onChange={(e) => updateRole(role.key, { title: e.target.value })}
                    />
                    <input
                        aria-label="İstenen yetenekler"
                        placeholder="Yetenekler, virgülle ayır: React, CSS"
                        value={role.skills}
                        onChange={(e) => updateRole(role.key, { skills: e.target.value })}
                    />
                    <label>
                        Kaç kişi
                        <input
                            type="number"
                            required
                            min={1}
                            max={20}
                            value={role.capacity}
                            onChange={(e) => updateRole(role.key, { capacity: Number(e.target.value) })}
                        />
                    </label>
                    {roles.length > 1 && (
                        <button
                            type="button"
                            className="danger start"
                            onClick={() => setRoles(roles.filter((r) => r.key !== role.key))}
                        >
                            Bu rolü çıkar
                        </button>
                    )}
                </fieldset>
            ))}
            {roles.length < 10 && (
                <button type="button" className="start" onClick={addRole}>
                    Rol ekle
                </button>
            )}

            <Messages error={error} />
            <button type="submit" disabled={busy}>
                İlanı yayınla
            </button>
        </form>
    );
}

export function ProjectsPage() {
    const { data: projects, error } = usePageData(listProjects);
    const [showForm, setShowForm] = useState(false);

    return (
        <div className="page">
            <div className="row between">
                <h1>Proje ilanları</h1>
                <button type="button" className={showForm ? "" : "primary"} onClick={() => setShowForm(!showForm)}>
                    {showForm ? "Vazgeç" : "Yeni ilan aç"}
                </button>
            </div>
            {showForm && <NewProjectForm />}

            <Messages error={error} />
            {!projects && !error && <p>Yükleniyor…</p>}
            {projects?.length === 0 && <p>Henüz ilan yok. İlk ilanı sen aç.</p>}

            <ul className="list">
                {projects?.map((project) => (
                    <li key={project.id}>
                        <div className="row between">
                            <h2>
                                <Link to={`/projeler/${project.id}`}>{project.title}</Link>
                            </h2>
                            {!project.acceptsApplications && <Badge tone="off">Başvuruya kapalı</Badge>}
                        </div>
                        <p className="muted">
                            {project.competitionOrTopic} · {project.ownerName}
                            {project.applicationDeadline && <> · Son başvuru: {formatDate(project.applicationDeadline)}</>}
                        </p>
                        <div className="row">
                            {project.roles.map((role) => (
                                <Badge key={role.id} tone={role.isClosed ? "off" : "ok"}>
                                    {role.isClosed ? `${role.title}: bulundu` : `${role.title}: ${role.capacity} kişi`}
                                </Badge>
                            ))}
                        </div>
                    </li>
                ))}
            </ul>
        </div>
    );
}
