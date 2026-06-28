import { useRef, useState } from "react";
import { ImageSquare, X, Spinner as SpinnerIcon, UploadSimple } from "@phosphor-icons/react";
import { Media } from "@/lib/endpoints";
import { errorMessage } from "@/lib/api";
import { mediaUrl } from "@/lib/format";
import { useToast } from "@/components/ui/Toast";
import { cn } from "@/lib/cn";

const MAX_MB = 10;
const ACCEPT = "image/jpeg,image/png,image/webp,image/gif";

/** Stage campaign draft images (temporary, not pinned to IPFS until publish) and manage the URL list. */
export function MediaUpload({
  urls,
  onChange,
  max = 6,
}: {
  urls: string[];
  onChange: (urls: string[]) => void;
  max?: number;
}) {
  const toast = useToast();
  const inputRef = useRef<HTMLInputElement>(null);
  const [uploading, setUploading] = useState(false);

  const handleFiles = async (files: FileList | null) => {
    if (!files?.length) return;
    const room = max - urls.length;
    const picked = Array.from(files).slice(0, room);
    setUploading(true);
    const added: string[] = [];
    for (const file of picked) {
      if (file.size > MAX_MB * 1024 * 1024) {
        toast.error("Tệp quá lớn", `${file.name} vượt quá ${MAX_MB}MB.`);
        continue;
      }
      try {
        const res = await Media.uploadTemp(file);
        added.push(res.url);
      } catch (e) {
        toast.error("Tải lên thất bại", errorMessage(e));
      }
    }
    if (added.length) onChange([...urls, ...added]);
    setUploading(false);
    if (inputRef.current) inputRef.current.value = "";
  };

  const remove = (url: string) => onChange(urls.filter((u) => u !== url));
  const full = urls.length >= max;

  return (
    <div>
      <div className="grid grid-cols-3 gap-3 sm:grid-cols-4">
        {urls.map((url) => (
          <div key={url} className="group relative aspect-square overflow-hidden rounded-xl border border-line">
            <img src={mediaUrl(url) ?? url} alt="" className="size-full object-cover" />
            <button
              type="button"
              onClick={() => remove(url)}
              className="absolute right-1.5 top-1.5 grid size-7 place-items-center rounded-lg bg-zinc-950/70 text-white opacity-0 transition-opacity group-hover:opacity-100"
              aria-label="Xóa ảnh"
            >
              <X size={14} weight="bold" />
            </button>
          </div>
        ))}

        {!full && (
          <button
            type="button"
            onClick={() => inputRef.current?.click()}
            disabled={uploading}
            className={cn(
              "flex aspect-square flex-col items-center justify-center gap-1.5 rounded-xl border border-dashed border-line-strong text-muted transition-colors hover:border-accent hover:text-accent-text disabled:opacity-60",
            )}
          >
            {uploading ? (
              <SpinnerIcon size={22} className="animate-spin" />
            ) : (
              <UploadSimple size={22} weight="bold" />
            )}
            <span className="text-xs">{uploading ? "Đang tải lên" : "Thêm ảnh"}</span>
          </button>
        )}
      </div>

      <input
        ref={inputRef}
        type="file"
        accept={ACCEPT}
        multiple
        className="hidden"
        onChange={(e) => handleFiles(e.target.files)}
      />
      <p className="mt-2 flex items-center gap-1.5 text-xs text-muted">
        <ImageSquare size={13} /> JPG, PNG, WebP hoặc GIF tối đa {MAX_MB}MB. Ảnh đầu tiên là ảnh bìa.
        Ảnh chỉ được lưu tạm và sẽ ghim lên IPFS khi bạn phát hành chiến dịch.
      </p>
    </div>
  );
}
