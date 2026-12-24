import { useEffect, useState } from "react";

function errorText(err: unknown) {
    return err instanceof Error ? err.message : "İşlem başarısız.";
}

// Sayfaların ortak işi: veriyi yükle, işlem yap, sonucu göster, veriyi yenile.
// "load" her çizimde değişmemeli: ya bileşen dışında tanımlanır ya da useCallback ile sarılır.
export function usePageData<T>(load: () => Promise<T>) {
    const [data, setData] = useState<T | null>(null);
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");

    useEffect(() => {
        let ignore = false; // Sayfadan çıkıldıysa geç gelen cevabı yok say.
        load().then(
            (loaded) => {
                if (!ignore) setData(loaded);
            },
            (err) => {
                if (!ignore) setError(errorText(err));
            }
        );
        return () => {
            ignore = true;
        };
    }, [load]);

    // İşlem başarılıysa true döner; form buna bakıp kendini temizler.
    async function run(action: () => Promise<unknown>, successMessage: string): Promise<boolean> {
        setBusy(true);
        setMessage("");
        setError("");

        let succeeded = false;
        try {
            await action();
            succeeded = true;
            setMessage(successMessage);
        } catch (err) {
            setError(errorText(err));
        }

        try {
            setData(await load());
        } catch (err) {
            setError(errorText(err));
        }

        setBusy(false);
        return succeeded;
    }

    return { data, busy, message, error, run };
}
