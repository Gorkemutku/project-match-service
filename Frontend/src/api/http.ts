import { clearSession, getSession, readError } from "./authApi";

// Bütün servis istekleri buradan geçer: token'ı ekler, 401'de oturumu kapatır.
export async function send(url: string, init: RequestInit = {}): Promise<Response> {
    const headers = new Headers(init.headers);
    const session = getSession();
    if (session) headers.set("Authorization", `Bearer ${session.accessToken}`);

    const res = await fetch(url, { ...init, headers });

    if (res.status === 401) {
        clearSession();
        throw new Error("Oturumunuz sona erdi, tekrar giriş yapın.");
    }
    if (!res.ok) throw new Error(await readError(res));
    return res;
}

export async function request<T>(url: string, init?: RequestInit): Promise<T> {
    const res = await send(url, init);
    // 204 No Content: işlem başarılı, gövde yok.
    return res.status === 204 ? (undefined as T) : res.json();
}

// JSON gövdeli istekler için kısayol.
export function sendJson<T>(url: string, method: "POST" | "PUT" | "PATCH", body: object): Promise<T> {
    return request(url, {
        method,
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify(body),
    });
}
