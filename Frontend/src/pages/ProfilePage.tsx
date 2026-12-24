import { useCallback, useState } from "react";
import { useParams } from "react-router-dom";
import { getMyProfile, getProfile, updateMyProfile, type Profile } from "../api/projectApi";
import { usePageData } from "../hooks/usePageData";
import { splitSkills } from "../projectText";

function ProfileForm({
    profile,
    busy,
    onSave,
}: {
    profile: Profile;
    busy: boolean;
    onSave: (changes: Pick<Profile, "department" | "skills" | "about">) => void;
}) {
    const [department, setDepartment] = useState(profile.department);
    const [skills, setSkills] = useState(profile.skills.join(", "));
    const [about, setAbout] = useState(profile.about);

    return (
        <form
            onSubmit={(e) => {
                e.preventDefault();
                onSave({ department, skills: splitSkills(skills), about });
            }}
            style={{ display: "grid", gap: 10 }}
        >
            <label>
                Bölüm
                <input
                    required
                    minLength={2}
                    maxLength={100}
                    placeholder="Bilgisayar Mühendisliği, İktisat…"
                    value={department}
                    onChange={(e) => setDepartment(e.target.value)}
                    style={{ width: "100%" }}
                />
            </label>
            <label>
                Yetenekler (virgülle ayır)
                <input
                    placeholder="React, C#, pazar analizi"
                    value={skills}
                    onChange={(e) => setSkills(e.target.value)}
                    style={{ width: "100%" }}
                />
            </label>
            <label>
                Hakkında
                <textarea
                    rows={5}
                    maxLength={1000}
                    value={about}
                    onChange={(e) => setAbout(e.target.value)}
                    style={{ width: "100%" }}
                />
            </label>
            <button type="submit" disabled={busy}>
                Kaydet
            </button>
        </form>
    );
}

export function MyProfilePage() {
    const { data: profile, busy, message, error, run } = usePageData(getMyProfile);

    return (
        <div style={{ maxWidth: 720, margin: "2rem auto", display: "grid", gap: 16 }}>
            <h1>Profilim</h1>
            {message && <p style={{ color: "green" }}>{message}</p>}
            {error && <p style={{ color: "crimson" }}>{error}</p>}
            {!profile && !error && <p>Yükleniyor…</p>}
            {profile && (
                <>
                    <p>
                        <strong>{profile.fullName}</strong> — Başvurduğun ilanların sahipleri bu bilgileri görür.
                    </p>
                    <ProfileForm
                        profile={profile}
                        busy={busy}
                        onSave={(changes) => run(() => updateMyProfile(changes), "Profilin kaydedildi.")}
                    />
                </>
            )}
        </div>
    );
}

export function StudentProfilePage() {
    const { userId = "" } = useParams();
    const load = useCallback(() => getProfile(userId), [userId]);
    const { data: profile, error } = usePageData(load);

    return (
        <div style={{ maxWidth: 720, margin: "2rem auto", display: "grid", gap: 12 }}>
            {error && <p style={{ color: "crimson" }}>{error}</p>}
            {!profile && !error && <p>Yükleniyor…</p>}
            {profile && (
                <>
                    <h1>{profile.fullName}</h1>
                    <p>Bölüm: {profile.department || "Belirtilmemiş"}</p>
                    <p>Yetenekler: {profile.skills.join(", ") || "Belirtilmemiş"}</p>
                    <p style={{ whiteSpace: "pre-wrap" }}>{profile.about}</p>
                </>
            )}
        </div>
    );
}
