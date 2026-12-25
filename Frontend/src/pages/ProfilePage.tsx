import { useCallback, useState } from "react";
import { useParams } from "react-router-dom";
import { getMyProfile, getProfile, updateMyProfile, type Profile } from "../api/projectApi";
import { ChangePasswordForm } from "../components/ChangePasswordForm";
import { Messages, Skills } from "../components/ui";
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
            className="card stack"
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
                />
            </label>
            <label>
                Yetenekler (virgülle ayır)
                <input
                    placeholder="React, C#, pazar analizi"
                    value={skills}
                    onChange={(e) => setSkills(e.target.value)}
                />
            </label>
            <label>
                Hakkında
                <textarea
                    rows={5}
                    maxLength={1000}
                    value={about}
                    onChange={(e) => setAbout(e.target.value)}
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
        <div className="page">
            <h1>Profilim</h1>
            <Messages message={message} error={error} />
            {!profile && !error && <p>Yükleniyor…</p>}
            {profile && (
                <>
                    <p className="muted">
                        <strong>{profile.fullName}</strong> · Başvurduğun ilanların sahipleri bu bilgileri görür.
                    </p>
                    <ProfileForm
                        profile={profile}
                        busy={busy}
                        onSave={(changes) => run(() => updateMyProfile(changes), "Profilin kaydedildi.")}
                    />
                </>
            )}
            <ChangePasswordForm />
        </div>
    );
}

export function StudentProfilePage() {
    const { userId = "" } = useParams();
    const load = useCallback(() => getProfile(userId), [userId]);
    const { data: profile, error } = usePageData(load);

    return (
        <div className="page">
            <Messages error={error} />
            {!profile && !error && <p>Yükleniyor…</p>}
            {profile && (
                <div className="card stack">
                    <h1>{profile.fullName}</h1>
                    <p className="muted">Bölüm: {profile.department || "Belirtilmemiş"}</p>
                    {profile.skills.length > 0 ? (
                        <Skills skills={profile.skills} />
                    ) : (
                        <p className="muted">Yetenekler: Belirtilmemiş</p>
                    )}
                    <p className="user-text">{profile.about}</p>
                </div>
            )}
        </div>
    );
}
