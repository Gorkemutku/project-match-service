const MAX_SIDE = 1280;

// Telefon fotoğrafını küçültüp JPEG yapar. Yeniden çizildiği için dosyadaki konum bilgisi de silinir.
export async function shrinkPhoto(file: File): Promise<Blob> {
    const image = await createImageBitmap(file).catch(() => {
        throw new Error("Bu fotoğraf açılamadı. JPG, PNG veya WEBP dene.");
    });

    const scale = Math.min(1, MAX_SIDE / Math.max(image.width, image.height));
    const canvas = document.createElement("canvas");
    canvas.width = Math.max(1, Math.round(image.width * scale));
    canvas.height = Math.max(1, Math.round(image.height * scale));

    const context = canvas.getContext("2d")!;
    context.fillStyle = "#fff"; // Saydam PNG'nin arkası siyah olmasın.
    context.fillRect(0, 0, canvas.width, canvas.height);
    context.drawImage(image, 0, 0, canvas.width, canvas.height);
    image.close();

    return new Promise((resolve, reject) =>
        canvas.toBlob(
            (blob) => (blob ? resolve(blob) : reject(new Error("Fotoğraf hazırlanamadı."))),
            "image/jpeg",
            0.8
        )
    );
}
