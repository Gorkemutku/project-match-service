import { useEffect } from "react";

const INTERVAL_MS = 20_000;

// Polling: sayfa açıkken veriyi 20 saniyede bir yeniden ister.
// Sekme arka plandayken istek atmaz, sekmeye dönülünce hemen yeniler.
export function useAutoRefresh(refresh: () => Promise<void>) {
    useEffect(() => {
        const refreshIfVisible = () => {
            if (!document.hidden) refresh();
        };

        const timer = setInterval(refreshIfVisible, INTERVAL_MS);
        document.addEventListener("visibilitychange", refreshIfVisible);
        return () => {
            clearInterval(timer);
            document.removeEventListener("visibilitychange", refreshIfVisible);
        };
    }, [refresh]);
}
