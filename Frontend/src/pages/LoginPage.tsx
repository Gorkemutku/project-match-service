import { useState } from "react";
import { login, register, type Session } from "../api/authApi";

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
        <div style={{ maxWidth: 400, margin: "4rem auto", display: "grid", gap: 16 }}>
            <h1>CampusBite</h1>
            <h2>{isRegister ? "Kayıt ol" : "Giriş yap"}</h2>

            <form onSubmit={handleSubmit} style={{ display: "grid", gap: 10 }}>
                <label>
                    Okul e-postası
                    <input
                        type="email"
                        required
                        autoComplete="email"
                        placeholder="ad@posta.mu.edu.tr"
                        value={email}
                        onChange={(e) => setEmail(e.target.value)}
                        style={{ width: "100%" }}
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
                            style={{ width: "100%" }}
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
                        style={{ width: "100%" }}
                    />
                </label>
                <button type="submit" disabled={busy}>
                    {isRegister ? "Kayıt ol" : "Giriş yap"}
                </button>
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

            {error && <p style={{ color: "crimson" }}>{error}</p>}
        </div>
    );
}
