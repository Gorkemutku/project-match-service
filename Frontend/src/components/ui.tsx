import type { ReactNode } from "react";

// ok: yeşil, wait: sarı, bad: kırmızı, off: gri (renkler index.css içinde)
export type Tone = "ok" | "wait" | "bad" | "off";

export function Badge({ tone, children }: { tone: Tone; children: ReactNode }) {
    return <strong className={`badge ${tone}`}>{children}</strong>;
}

// İşlem sonucu mesajı; role sayesinde ekran okuyucu da duyurur.
export function Messages({ message, error }: { message?: string; error?: string }) {
    return (
        <>
            {message && <p className="alert ok" role="status">{message}</p>}
            {error && <p className="alert bad" role="alert">{error}</p>}
        </>
    );
}

export function Skills({ skills }: { skills: string[] }) {
    if (skills.length === 0) return null;
    return (
        <div className="row">
            {skills.map((skill) => (
                <span key={skill} className="skill">{skill}</span>
            ))}
        </div>
    );
}
