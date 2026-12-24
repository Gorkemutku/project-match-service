import { useState } from "react";
import { login, register, type Session } from "../api/authApi";
import { Messages } from "../components/ui";

export function LoginPage({ onLogin }: { onLogin: (session: Session) => void }) {
    const [isRegister, setIsRegister] = useState(false);
    const [email, setEmail] = useState("");
    const [fullName, setFullName] = useState("");
    const [password, setPassword] = useState("");
    const [error, setError] = useState("");
    const [busy, setBusy] = useState(false);

    async function handleSubmit(e: React.FormEvent) {
        e.preventDefault();
        setError("");
        setBusy(true);

        try {
            const session = isRegister
                ? await register({ email, fullName, password })
                : await login({ email, password });
            onLogin(session);
        } catch (err) {
            setError(err instanceof Error ? err.message : "İşlem başarısız.");
            setBusy(false);
        }
    }

    return (
        <div className="page narrow">
            <h1 className="brand">CampusBite</h1>
            <p className="muted">Yemek hakkını devret, projene ekip bul.</p>

            <form onSubmit={handleSubmit} className="card stack">
                <h2>{isRegister ? "Kayıt ol" : "Giriş yap"}</h2>
                <label>
                    Okul e-postası
                    <input
                        type="email"
                        required
                        autoComplete="email"
                        placeholder="ad@posta.mu.edu.tr"
                        value={email}
                        onChange={(e) => setEmail(e.target.value)}
                    />
                </label>
                {isRegister && (
                    <label>
                        Ad soyad
                        <input
                            required
                            minLength={2}
                            maxLength={100}
                            autoComplete="name"
                            value={fullName}
                            onChange={(e) => setFullName(e.target.value)}
                        />
                    </label>
                )}
                <label>
                    Şifre
                    <input
                        type="password"
                        required
                        minLength={isRegister ? 8 : undefined}
                        maxLength={128}
                        autoComplete={isRegister ? "new-password" : "current-password"}
                        value={password}
                        onChange={(e) => setPassword(e.target.value)}
                    />
                </label>
                <button type="submit" disabled={busy}>
                    {isRegister ? "Kayıt ol" : "Giriş yap"}
                </button>
                <Messages error={error} />
            </form>

            <button
                type="button"
                onClick={() => {
                    setIsRegister(!isRegister);
                    setError("");
                }}
            >
                {isRegister ? "Hesabım var, giriş yap" : "Hesabım yok, kayıt ol"}
            </button>
        </div>
    );
}
