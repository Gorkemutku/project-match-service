export const IDENTITY_URL = import.meta.env.VITE_IDENTITY_URL ?? "http://localhost:5101";
const STORAGE_KEY = "campusbite.session";

export interface Session {
    accessToken: string;
    expiresAt: string;
    userId: string;
    email: string;
    fullName: string;
    isAdmin: boolean; // Yalnızca menüyü göstermek için; asıl kontrol sunucuda, token'daki role bakılarak yapılır.
}

// --- Oturum: token tarayıcı sekmesinde saklanır, sekme kapanınca silinir. ---

export function getSession(): Session | null {
    const raw = sessionStorage.getItem(STORAGE_KEY);
    if (!raw) return null;

    const session = JSON.parse(raw) as Session;
    return new Date(session.expiresAt).getTime() > Date.now() ? session : null;
}

export function clearSession() {
    sessionStorage.removeItem(STORAGE_KEY);
    // App bu olayı dinler ve giriş ekranına döner.
    window.dispatchEvent(new Event("campusbite:logout"));
}

// --- Identity.Service istekleri ---

export async function login(params: { email: string; password: string }): Promise<Session> {
    return saveSession(await post("login", params));
}

// Hesap hemen açılmaz: okul e-postasına kod gider. Dönen id, kod doğrulanırken gerekir.
export function register(params: {
    email: string;
    fullName: string;
    password: string;
}): Promise<{ registrationId: string; expiresAt: string }> {
    return post("register", params);
}

export async function verifyRegistration(params: { registrationId: string; code: string }): Promise<Session> {
    return saveSession(await post("verify", params));
}

async function post<T>(path: "login" | "register" | "verify", body: object): Promise<T> {
    const res = await fetch(`${IDENTITY_URL}/api/auth/${path}`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
    });
    if (!res.ok) throw new Error(await readError(res));
    return res.json();
}

function saveSession(session: Session): Session {
    sessionStorage.setItem(STORAGE_KEY, JSON.stringify(session));
    return session;
}

// API bazen düz metin, doğrulama hatalarında ise { errors: { Alan: ["mesaj"] } } döndürür.
export async function readError(res: Response): Promise<string> {
    if (res.status === 403) return (await res.text()) || "Bu işlem için yetkiniz yok.";

    const text = await res.text();
    try {
        const problem = JSON.parse(text) as { title?: string; errors?: Record<string, string[]> };
        if (problem.errors) return Object.values(problem.errors).flat().join(" ");
        if (res.status === 404) return "Kayıt bulunamadı.";
        return problem.title ?? text;
    } catch {
        return text || `İstek başarısız (${res.status}).`;
    }
}
