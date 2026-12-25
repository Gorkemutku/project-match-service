import { useEffect, useRef, useState } from "react";
import { getPhoto } from "../api/sharingApi";

// Elimizdeki bir dosyayı gösterir; bileşen kapanınca geçici adres silinir.
export function BlobImage({ blob, alt, className }: { blob: Blob; alt: string; className: string }) {
    const image = useRef<HTMLImageElement>(null);

    useEffect(() => {
        const url = URL.createObjectURL(blob);
        image.current!.src = url;
        return () => URL.revokeObjectURL(url);
    }, [blob]);

    return <img ref={image} alt={alt} className={className} />;
}

// <img src> token gönderemez; fotoğrafı biz indirip gösteriyoruz.
export function ListingPhoto({ photoId, alt, className }: { photoId: string; alt: string; className: string }) {
    const [loaded, setLoaded] = useState<{ photoId: string; blob: Blob } | null>(null);
    const [failed, setFailed] = useState(false);

    useEffect(() => {
        let closed = false;
        getPhoto(photoId).then(
            (blob) => {
                if (closed) return;
                setLoaded({ photoId, blob });
                setFailed(false);
            },
            () => {
                if (!closed) setFailed(true);
            }
        );
        return () => {
            closed = true;
        };
    }, [photoId]);

    if (failed) return <div className={`${className} muted`}>Fotoğraf açılamadı</div>;
    if (loaded?.photoId !== photoId) return <div className={className} />;
    return <BlobImage blob={loaded.blob} alt={alt} className={className} />;
}
