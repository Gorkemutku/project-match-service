import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { createProject, listProjects, type ProjectInput } from "../api/projectApi";
import { ProjectForm } from "../components/ProjectForm";
import { Badge, Messages } from "../components/ui";
import { useAutoRefresh } from "../hooks/useAutoRefresh";
import { usePageData } from "../hooks/usePageData";
import { formatDate } from "../projectText";

export function ProjectsPage() {
    const { data: projects, error, refresh } = usePageData(listProjects);
    useAutoRefresh(refresh);
    const [showForm, setShowForm] = useState(false);
    const navigate = useNavigate();

    async function handleCreate(values: ProjectInput) {
        const created = await createProject(values);
        navigate(`/projeler/${created.id}`);
    }

    return (
        <div className="page">
            <div className="row between">
                <h1>Proje ilanları</h1>
                <button type="button" className={showForm ? "" : "primary"} onClick={() => setShowForm(!showForm)}>
                    {showForm ? "Vazgeç" : "Yeni ilan aç"}
                </button>
            </div>
            {showForm && <ProjectForm submitLabel="İlanı yayınla" onSubmit={handleCreate} />}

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
