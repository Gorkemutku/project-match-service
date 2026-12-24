import { useCallback, useEffect, useRef, useState } from "react";

function errorText(err: unknown) {
    return err instanceof Error ? err.message : "İşlem başarısız.";
}

// Sayfaların ortak işi: veriyi yükle, işlem yap, sonucu göster, veriyi yenile.
// "load" her çizimde değişmemeli: ya bileşen dışında tanımlanır ya da useCallback ile sarılır.
export function usePageData<T>(load: () => Promise<T>) {
    const [data, setData] = useState<T | null>(null);
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState("");
    const [actionError, setActionError] = useState("");
    const [loadError, setLoadError] = useState(""); // Sonraki başarılı yüklemede kendiliğinden silinir.
    const lastRequest = useRef(0);

    // Yalnızca en son başlatılan yüklemenin cevabı kullanılır; geç gelen eski cevap yeni veriyi ezemez.
    const refresh = useCallback(() => {
        const request = ++lastRequest.current;
        const isLatest = () => request === lastRequest.current;

        return load().then(
            (loaded) => {
                if (!isLatest()) return;
                setData(loaded);
                setLoadError("");
            },
            (err) => {
                if (isLatest()) setLoadError(errorText(err));
            }
        );
    }, [load]);

    useEffect(() => {
        const requests = lastRequest;
        refresh();
        return () => {
            requests.current++; // Sayfadan çıkıldıysa geç gelen cevabı yok say.
        };
    }, [refresh]);

    // İşlem başarılıysa true döner; form buna bakıp kendini temizler.
    async function run(action: () => Promise<unknown>, successMessage: string): Promise<boolean> {
        setBusy(true);
        setMessage("");
        setActionError("");

        let succeeded = false;
        try {
            await action();
            succeeded = true;
            setMessage(successMessage);
        } catch (err) {
            setActionError(errorText(err));
        }

        await refresh();
        setBusy(false);
        return succeeded;
    }

    return { data, busy, message, error: actionError || loadError, run, refresh };
}
