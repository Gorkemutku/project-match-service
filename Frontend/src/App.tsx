import { useEffect, useState } from "react";
import { Link, NavLink, Route, Routes } from "react-router-dom";
import { clearSession, getSession } from "./api/authApi";
import { FoodQrPage } from "./pages/FoodQrPage";
import { LoginPage } from "./pages/LoginPage";
import { MyApplicationsPage } from "./pages/MyApplicationsPage";
import { MyProfilePage, StudentProfilePage } from "./pages/ProfilePage";
import { ProjectDetailPage } from "./pages/ProjectDetailPage";
import { ProjectsPage } from "./pages/ProjectsPage";

export default function App() {
    const [session, setSession] = useState(getSession);

    useEffect(() => {
        const handleLogout = () => setSession(null);
        window.addEventListener("campusbite:logout", handleLogout);
        return () => window.removeEventListener("campusbite:logout", handleLogout);
    }, []);

    // Adres değişmez: paylaşılan ilan linkine gelen kişi giriş yapınca o ilanı görür.
    if (!session) return <LoginPage onLogin={setSession} />;

    return (
        <>
            <header style={{ display: "flex", flexWrap: "wrap", gap: 12, padding: 12 }}>
                <nav style={{ display: "flex", gap: 12, marginRight: "auto" }}>
                    <NavLink to="/">Yemek QR</NavLink>
                    <NavLink to="/projeler">Projeler</NavLink>
                    <NavLink to="/basvurularim">Başvurularım</NavLink>
                    <NavLink to="/profil" end>
                        Profilim
                    </NavLink>
                </nav>
                <span>{session.fullName}</span>
                <button type="button" onClick={clearSession}>
                    Çıkış
                </button>
            </header>
            <Routes>
                <Route path="/" element={<FoodQrPage />} />
                <Route path="/projeler" element={<ProjectsPage />} />
                <Route path="/projeler/:postId" element={<ProjectDetailPage />} />
                <Route path="/basvurularim" element={<MyApplicationsPage />} />
                <Route path="/profil" element={<MyProfilePage />} />
                <Route path="/profil/:userId" element={<StudentProfilePage />} />
                <Route
                    path="*"
                    element={
                        <p style={{ textAlign: "center" }}>
                            Sayfa bulunamadı. <Link to="/">Ana sayfa</Link>
                        </p>
                    }
                />
            </Routes>
        </>
    );
}
