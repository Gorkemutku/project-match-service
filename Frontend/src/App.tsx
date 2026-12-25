import { useEffect, useState } from "react";
import { Link, NavLink, Route, Routes } from "react-router-dom";
import { clearSession, getSession } from "./api/authApi";
import { AdminPage } from "./pages/AdminPage";
import { EventDetailPage } from "./pages/EventDetailPage";
import { EventsPage } from "./pages/EventsPage";
import { FoodQrPage } from "./pages/FoodQrPage";
import { LoginPage } from "./pages/LoginPage";
import { LostFoundDetailPage } from "./pages/LostFoundDetailPage";
import { LostFoundPage } from "./pages/LostFoundPage";
import { MyApplicationsPage } from "./pages/MyApplicationsPage";
import { MyProfilePage, StudentProfilePage } from "./pages/ProfilePage";
import { ProjectDetailPage } from "./pages/ProjectDetailPage";
import { ProjectsPage } from "./pages/ProjectsPage";
import { SharingDetailPage } from "./pages/SharingDetailPage";
import { SharingPage } from "./pages/SharingPage";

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
            <header className="topbar">
                <span className="brand">CampusBite</span>
                <nav>
                    <NavLink to="/">Yemek QR</NavLink>
                    <NavLink to="/projeler">Projeler</NavLink>
                    <NavLink to="/basvurularim">Başvurularım</NavLink>
                    <NavLink to="/kayip-esya">Kayıp eşya</NavLink>
                    <NavLink to="/paylasim">Paylaşım</NavLink>
                    <NavLink to="/etkinlikler">Etkinlikler</NavLink>
                    <NavLink to="/profil" end>
                        Profilim
                    </NavLink>
                    {session.isAdmin && <NavLink to="/yonetim">Yönetim</NavLink>}
                </nav>
                <span className="muted">{session.fullName}</span>
                <button type="button" onClick={clearSession}>
                    Çıkış
                </button>
            </header>
            <Routes>
                <Route path="/" element={<FoodQrPage />} />
                <Route path="/projeler" element={<ProjectsPage />} />
                <Route path="/projeler/:postId" element={<ProjectDetailPage />} />
                <Route path="/basvurularim" element={<MyApplicationsPage />} />
                <Route path="/kayip-esya" element={<LostFoundPage />} />
                <Route path="/kayip-esya/:itemId" element={<LostFoundDetailPage />} />
                <Route path="/paylasim" element={<SharingPage />} />
                <Route path="/paylasim/:listingId" element={<SharingDetailPage />} />
                <Route path="/etkinlikler" element={<EventsPage />} />
                <Route path="/etkinlikler/:eventId" element={<EventDetailPage />} />
                <Route path="/profil" element={<MyProfilePage />} />
                <Route path="/profil/:userId" element={<StudentProfilePage />} />
                {session.isAdmin && <Route path="/yonetim" element={<AdminPage />} />}
                <Route
                    path="*"
                    element={
                        <div className="page">
                            <p>
                                Sayfa bulunamadı. <Link to="/">Ana sayfa</Link>
                            </p>
                        </div>
                    }
                />
            </Routes>
        </>
    );
}
