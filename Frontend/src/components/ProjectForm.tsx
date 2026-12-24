import { useState } from "react";
import type { ProjectInput, ProjectPost } from "../api/projectApi";
import { splitSkills } from "../projectText";
import { Messages } from "./ui";

interface RoleDraft {
    id?: string; // Yalnızca kayıtlı rolde var; API rolü bununla tanır.
    memberCount: number;
    key: number; // React'in satırları karıştırmaması için; API'ye gönderilmez.
    title: string;
    skills: string;
    capacity: number;
}

// "project" verilirse form dolu açılır (düzenleme), verilmezse boş açılır (yeni ilan).
export function ProjectForm({
    project,
    submitLabel,
    onSubmit,
}: {
    project?: ProjectPost;
    submitLabel: string;
    onSubmit: (values: ProjectInput) => Promise<void>;
}) {
    const [title, setTitle] = useState(project?.title ?? "");
    const [topic, setTopic] = useState(project?.competitionOrTopic ?? "");
    const [description, setDescription] = useState(project?.description ?? "");
    const [contactEmail, setContactEmail] = useState(project?.contactEmail ?? "");
    const [deadline, setDeadline] = useState(project?.applicationDeadline ?? "");
    const [roles, setRoles] = useState<RoleDraft[]>(
        () =>
            project?.roles.map((role, index) => ({
                id: role.id,
                key: index,
                title: role.title,
                skills: role.requiredSkills.join(", "),
                capacity: role.capacity,
                memberCount: role.acceptedCount,
            })) ?? [{ key: 0, title: "", skills: "", capacity: 1, memberCount: 0 }]
    );
    const [nextKey, setNextKey] = useState(roles.length);
    const [busy, setBusy] = useState(false);
    const [error, setError] = useState("");

    function updateRole(key: number, change: Partial<RoleDraft>) {
        setRoles(roles.map((role) => (role.key === key ? { ...role, ...change } : role)));
    }

    function addRole() {
        setRoles([...roles, { key: nextKey, title: "", skills: "", capacity: 1, memberCount: 0 }]);
        setNextKey(nextKey + 1);
    }

    async function handleSubmit(e: React.FormEvent) {
        e.preventDefault();
        setBusy(true);
        setError("");

        try {
            await onSubmit({
                title,
                competitionOrTopic: topic,
                description,
                contactEmail,
                applicationDeadline: deadline || null,
                roles: roles.map((role) => ({
                    id: role.id,
                    title: role.title,
                    requiredSkills: splitSkills(role.skills),
                    capacity: role.capacity,
                })),
            });
        } catch (err) {
            setError(err instanceof Error ? err.message : "İlan kaydedilemedi.");
        } finally {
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
                    {role.memberCount > 0 && (
                        <p className="muted">Ekipte üyesi olduğu için bu rol çıkarılamaz.</p>
                    )}
                    {roles.length > 1 && role.memberCount === 0 && (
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
                {submitLabel}
            </button>
        </form>
    );
}
