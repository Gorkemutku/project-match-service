import { useState } from "react";
import { changePassword } from "../api/accountApi";
import { Messages } from "./ui";

export function ChangePasswordForm() {
    const [currentPassword, setCurrentPassword] = useState("");
    const [newPassword, setNewPassword] = useState("");
    const [repeat, setRepeat] = useState("");
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");

    async function handleSubmit(e: React.FormEvent) {
        e.preventDefault();
        setMessage("");
        setError("");
        if (newPassword !== repeat) return setError("Yeni şifreler birbirini tutmuyor.");

        setBusy(true);
        try {
            await changePassword({ currentPassword, newPassword });
            setMessage("Şifren değiştirildi.");
            setCurrentPassword("");
            setNewPassword("");
            setRepeat("");
        } catch (err) {
            setError(err instanceof Error ? err.message : "Şifre değiştirilemedi.");
        } finally {
            setBusy(false);
        }
    }

    return (
        <form onSubmit={handleSubmit} className="card stack">
            <h2>Şifremi değiştir</h2>
            <label>
                Mevcut şifre
                <input
                    type="password"
                    required
                    maxLength={128}
                    autoComplete="current-password"
                    value={currentPassword}
                    onChange={(e) => setCurrentPassword(e.target.value)}
                />
            </label>
            <label>
                Yeni şifre (en az 8 karakter)
                <input
                    type="password"
                    required
                    minLength={8}
                    maxLength={128}
                    autoComplete="new-password"
                    value={newPassword}
                    onChange={(e) => setNewPassword(e.target.value)}
                />
            </label>
            <label>
                Yeni şifre tekrar
                <input
                    type="password"
                    required
                    maxLength={128}
                    autoComplete="new-password"
                    value={repeat}
                    onChange={(e) => setRepeat(e.target.value)}
                />
            </label>
            <Messages message={message} error={error} />
            <button type="submit" disabled={busy}>
                Şifreyi değiştir
            </button>
        </form>
    );
}
