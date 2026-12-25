/** Course images are often YouTube thumbnails; this reads the video they belong to. */
export function youtubeIdFromThumbnail(imageUrl: string | null | undefined): string | null {
  return imageUrl?.match(/i\.ytimg\.com\/vi\/([^/]+)\//i)?.[1] ?? null;
}

export function youtubeThumbnailSrcSet(imageUrl: string | null | undefined): string | null {
  const videoId = youtubeIdFromThumbnail(imageUrl);
  if (!videoId) return null;

  return `https://i.ytimg.com/vi/${videoId}/mqdefault.jpg 320w, https://i.ytimg.com/vi/${videoId}/hqdefault.jpg 480w`;
}
