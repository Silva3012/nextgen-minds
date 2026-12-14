import { maxPhotoBytes } from "./evidenceView";

export const maxLongSide = 1600;
const firstQuality = 0.8;
/** Used only when the first try is still over 2 MB. */
const smallerTry = { side: 1200, quality: 0.6 } as const;

/** Scales to fit the long side within `max`, never up. Keeps the shape. */
export function fitWithin(
    width: number,
    height: number,
    max: number = maxLongSide,
): { width: number; height: number } {
    const longSide = Math.max(width, height);
    if (longSide <= max) return { width, height };
    const scale = max / longSide;
    return {
        width: Math.max(1, Math.round(width * scale)),
        height: Math.max(1, Math.round(height * scale)),
    };
}

type Decoded = { source: CanvasImageSource; width: number; height: number };

async function decode(file: Blob): Promise<Decoded> {
    if (typeof createImageBitmap === "function") {
        const bitmap = await createImageBitmap(file);
        return { source: bitmap, width: bitmap.width, height: bitmap.height };
    }
    const url = URL.createObjectURL(file);
    try {
        const image = new Image();
        image.src = url;
        await image.decode();
        return {
            source: image,
            width: image.naturalWidth,
            height: image.naturalHeight,
        };
    } finally {
        URL.revokeObjectURL(url);
    }
}

function encode(
    { source, width, height }: Decoded,
    side: number,
    quality: number,
): Promise<Blob> {
    const size = fitWithin(width, height, side);
    const canvas = document.createElement("canvas");
    canvas.width = size.width;
    canvas.height = size.height;
    canvas.getContext("2d")?.drawImage(source, 0, 0, size.width, size.height);
    return new Promise((resolve, reject) =>
        canvas.toBlob(
            (blob) =>
                blob ? resolve(blob) : reject(new Error("Could not encode")),
            "image/jpeg",
            quality,
        ),
    );
}

/** Redraws the photo smaller as JPEG. A canvas keeps no EXIF, so the location is dropped too. */
export async function resizePhoto(file: Blob): Promise<Blob> {
    const decoded = await decode(file);
    const first = await encode(decoded, maxLongSide, firstQuality);
    if (first.size <= maxPhotoBytes) return first;
    return encode(decoded, smallerTry.side, smallerTry.quality);
}
