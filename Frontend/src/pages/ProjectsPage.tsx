import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { createProject, listProjects } from "../api/projectApi";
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
        <form onSubmit={handleSubmit} style={{ display: "grid", gap: 10 }}>
            <label>
                Başlık
                <input
                    required
                    maxLength={150}
                    placeholder="Turkcell yarışması için ekip arıyorum"
                    value={title}
                    onChange={(e) => setTitle(e.target.value)}
                    style={{ width: "100%" }}
                />
            </label>
            <label>
                Yarışma veya konu
                <input
                    required
                    maxLength={150}
                    value={topic}
                    onChange={(e) => setTopic(e.target.value)}
                    style={{ width: "100%" }}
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
                    style={{ width: "100%" }}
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
                    style={{ width: "100%" }}
                />
            </label>
            <label>
                Son başvuru tarihi (isteğe bağlı){" "}
                <input type="date" value={deadline} onChange={(e) => setDeadline(e.target.value)} />
            </label>

            <h3>Aranan roller</h3>
            {roles.map((role, index) => (
                <fieldset key={role.key} style={{ display: "grid", gap: 8 }}>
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
                        Kaç kişi:{" "}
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
                        <button type="button" onClick={() => setRoles(roles.filter((r) => r.key !== role.key))}>
                            Bu rolü çıkar
                        </button>
                    )}
                </fieldset>
            ))}
            {roles.length < 10 && (
                <button type="button" onClick={addRole}>
                    Rol ekle
                </button>
            )}

            {error && <p style={{ color: "crimson" }}>{error}</p>}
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
        <div style={{ maxWidth: 720, margin: "2rem auto", display: "grid", gap: 20 }}>
            <h1>Proje ilanları</h1>

            <button type="button" onClick={() => setShowForm(!showForm)}>
                {showForm ? "Vazgeç" : "Yeni ilan aç"}
            </button>
            {showForm && <NewProjectForm />}

            {error && <p style={{ color: "crimson" }}>{error}</p>}
            {!projects && !error && <p>Yükleniyor…</p>}
            {projects?.length === 0 && <p>Henüz ilan yok. İlk ilanı sen aç.</p>}

            <ul>
                {projects?.map((project) => (
                    <li key={project.id} style={{ marginBottom: 12 }}>
                        <Link to={`/projeler/${project.id}`}>
                            <strong>{project.title}</strong>
                        </Link>{" "}
                        — {project.competitionOrTopic} — {project.ownerName}
                        {!project.acceptsApplications && <em> (başvuruya kapalı)</em>}
                        <br />
                        Aranan:{" "}
                        {project.roles
                            .map((role) => (role.isClosed ? `${role.title} (bulundu)` : `${role.title} (${role.capacity})`))
                            .join(", ")}
                        {project.applicationDeadline && <> — Son başvuru: {formatDate(project.applicationDeadline)}</>}
                    </li>
                ))}
            </ul>
        </div>
    );
}
