import { useState } from "react";
import { login, register, verifyRegistration, type Session } from "../api/authApi";
import { Messages } from "../components/ui";

// login: giriş, register: kayıt bilgileri, code: maile gelen kodu yazma
type Step = "login" | "register" | "code";

export function LoginPage({ onLogin }: { onLogin: (session: Session) => void }) {
    const [step, setStep] = useState<Step>("login");
    const [email, setEmail] = useState("");
    const [fullName, setFullName] = useState("");
    const [password, setPassword] = useState("");
    const [registrationId, setRegistrationId] = useState("");
    const [code, setCode] = useState("");
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");
    const [busy, setBusy] = useState(false);

    const isRegister = step === "register";

    function goTo(next: Step) {
        setStep(next);
        setMessage("");
        setError("");
    }

    async function run(action: () => Promise<void>) {
        setMessage("");
        setError("");
        setBusy(true);
        try {
            await action();
        } catch (err) {
            setError(err instanceof Error ? err.message : "İşlem başarısız.");
        } finally {
            setBusy(false);
        }
    }

    // Hem ilk kod hem "yeniden gönder" buradan geçer; her seferinde yeni bir kayıt numarası gelir.
    async function sendCode() {
        const started = await register({ email, fullName, password });
        setRegistrationId(started.registrationId);
        setCode("");
        setStep("code");
    }

    function handleSubmit(e: React.FormEvent) {
        e.preventDefault();
        run(async () => {
            if (isRegister) await sendCode();
            else onLogin(await login({ email, password }));
        });
    }

    function handleVerify(e: React.FormEvent) {
        e.preventDefault();
        run(async () => onLogin(await verifyRegistration({ registrationId, code })));
    }

    function handleResend() {
        run(async () => {
            await sendCode();
            setMessage("Yeni kod gönderildi. Önceki kodu kullanma.");
        });
    }

    return (
        <div className="page narrow">
            <h1 className="brand">CampusBite</h1>
            <p className="muted">Yemek hakkını devret, projene ekip bul.</p>

            {step === "code" ? (
                <form onSubmit={handleVerify} className="card stack">
                    <h2>Mailini doğrula</h2>
                    <p>
                        <strong>{email}</strong> adresine 6 haneli bir kod gönderdik. Kod 10 dakika geçerli.
                    </p>
                    <label>
                        Doğrulama kodu
                        <input
                            required
                            autoFocus
                            inputMode="numeric"
                            autoComplete="one-time-code"
                            pattern="[0-9]{6}"
                            title="6 rakam"
                            placeholder="123456"
                            value={code}
                            onChange={(e) => setCode(e.target.value.replace(/\D/g, "").slice(0, 6))}
                        />
                        <span className="muted">Gelmediyse gereksiz (spam) klasörüne de bak.</span>
                    </label>
                    <button type="submit" disabled={busy}>
                        Doğrula ve hesabı aç
                    </button>
                    <Messages message={message} error={error} />
                    <button type="button" disabled={busy} onClick={handleResend}>
                        Kodu yeniden gönder
                    </button>
                </form>
            ) : (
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
                        {isRegister && <span className="muted">Bu adrese bir doğrulama kodu göndereceğiz.</span>}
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
            )}

            <button type="button" disabled={busy} onClick={() => goTo(step === "login" || step === "code" ? "register" : "login")}>
                {step === "login" && "Hesabım yok, kayıt ol"}
                {step === "register" && "Hesabım var, giriş yap"}
                {step === "code" && "Bilgileri düzelt"}
            </button>
        </div>
    );
}
