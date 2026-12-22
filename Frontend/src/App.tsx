import { useEffect, useState } from "react";
import { clearSession, getSession } from "./api/authApi";
import { FoodQrPage } from "./pages/FoodQrPage";
import { LoginPage } from "./pages/LoginPage";

export default function App() {
    const [session, setSession] = useState(getSession);

    useEffect(() => {
        const handleLogout = () => setSession(null);
        window.addEventListener("campusbite:logout", handleLogout);
        return () => window.removeEventListener("campusbite:logout", handleLogout);
    }, []);

    if (!session) return <LoginPage onLogin={setSession} />;

    return (
        <>
            <header style={{ display: "flex", justifyContent: "flex-end", gap: 12, padding: 12 }}>
                <span>{session.fullName}</span>
                <button type="button" onClick={clearSession}>
                    Çıkış
                </button>
            </header>
            <FoodQrPage />
        </>
    );
}
