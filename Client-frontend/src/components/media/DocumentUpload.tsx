import { useRef, useState } from "react";
import { FileArrowUp, FilePdf, FileImage, X, Spinner as SpinnerIcon } from "@phosphor-icons/react";
import { Media } from "@/lib/endpoints";
import { errorMessage } from "@/lib/api";
import { mediaUrl } from "@/lib/format";
import { useToast } from "@/components/ui/Toast";
import { cn } from "@/lib/cn";

const MAX_MB = 10;
const ACCEPT = "application/pdf,image/jpeg,image/png,image/webp,image/gif";

// Last path segment of a media URL/CID, for display.
function fileLabel(url: string): string {
  const clean = url.split("?")[0].replace(/\/$/, "");
  const seg = clean.substring(clean.lastIndexOf("/") + 1);
  return seg || url;
}

const isPdf = (url: string) => /\.pdf$/i.test(url.split("?")[0]);

/** Upload supporting documents (PDF or image) to /media/upload and manage the resulting URL list. */
export function DocumentUpload({
  urls,
  onChange,
  max = 10,
  disabled = false,
}: {
  urls: string[];
  onChange: (urls: string[]) => void;
  max?: number;
  disabled?: boolean;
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
        const res = await Media.upload(file);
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
      {urls.length > 0 && (
        <ul className="mb-3 space-y-2">
          {urls.map((url) => {
            const Icon = isPdf(url) ? FilePdf : FileImage;
            return (
              <li
                key={url}
                className="flex items-center gap-2.5 rounded-xl border border-line bg-surface-2 px-3 py-2"
              >
                <Icon size={18} weight="duotone" className="shrink-0 text-muted" />
                <a
                  href={mediaUrl(url) ?? url}
                  target="_blank"
                  rel="noreferrer"
                  className="min-w-0 flex-1 truncate text-sm text-accent-text hover:underline"
                >
                  {fileLabel(url)}
                </a>
                {!disabled && (
                  <button
                    type="button"
                    onClick={() => remove(url)}
                    className="grid size-7 shrink-0 place-items-center rounded-lg text-muted transition-colors hover:bg-danger-soft hover:text-danger"
                    aria-label="Xóa tài liệu"
                  >
                    <X size={14} weight="bold" />
                  </button>
                )}
              </li>
            );
          })}
        </ul>
      )}

      {!disabled && !full && (
        <button
          type="button"
          onClick={() => inputRef.current?.click()}
          disabled={uploading}
          className={cn(
            "flex w-full items-center justify-center gap-2 rounded-xl border border-dashed border-line-strong px-4 py-3 text-sm text-muted transition-colors hover:border-accent hover:text-accent-text disabled:opacity-60",
          )}
        >
          {uploading ? (
            <SpinnerIcon size={18} className="animate-spin" />
          ) : (
            <FileArrowUp size={18} weight="bold" />
          )}
          <span>{uploading ? "Đang tải lên" : "Thêm tài liệu minh chứng"}</span>
        </button>
      )}

      <input
        ref={inputRef}
        type="file"
        accept={ACCEPT}
        multiple
        className="hidden"
        onChange={(e) => handleFiles(e.target.files)}
      />
      {!disabled && (
        <p className="mt-2 text-xs text-muted">
          PDF hoặc ảnh tối đa {MAX_MB}MB. Đã đính kèm {urls.length}/{max}.
        </p>
      )}
    </div>
  );
}
