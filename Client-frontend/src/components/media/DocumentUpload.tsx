import { useRef } from "react";
import { FileArrowUp, FilePdf, FileImage, X } from "@phosphor-icons/react";
import { useToast } from "@/components/ui/Toast";
import { cn } from "@/lib/cn";

const MAX_MB = 10;
const ACCEPT = "application/pdf,image/jpeg,image/png,image/webp,image/gif";
const isPdf = (name: string) => /\.pdf$/i.test(name);

/**
 * Collect supporting documents (PDF or image) as in-browser File objects. They are intentionally NOT
 * uploaded here — the parent pins them to IPFS only when the user confirms the action (submit / sign),
 * so a file that's picked and then abandoned never reaches IPFS. Use {@link uploadFiles} at submit.
 */
export function DocumentUpload({
  files,
  onChange,
  max = 10,
  disabled = false,
}: {
  files: File[];
  onChange: (files: File[]) => void;
  max?: number;
  disabled?: boolean;
}) {
  const toast = useToast();
  const inputRef = useRef<HTMLInputElement>(null);

  const handleFiles = (picked: FileList | null) => {
    if (!picked?.length) return;
    const room = max - files.length;
    const accepted: File[] = [];
    for (const file of Array.from(picked).slice(0, room)) {
      if (file.size > MAX_MB * 1024 * 1024) {
        toast.error("Tệp quá lớn", `${file.name} vượt quá ${MAX_MB}MB.`);
        continue;
      }
      accepted.push(file);
    }
    if (accepted.length) onChange([...files, ...accepted]);
    if (inputRef.current) inputRef.current.value = "";
  };

  const remove = (idx: number) => onChange(files.filter((_, i) => i !== idx));
  const full = files.length >= max;

  return (
    <div>
      {files.length > 0 && (
        <ul className="mb-3 space-y-2">
          {files.map((file, idx) => {
            const Icon = isPdf(file.name) ? FilePdf : FileImage;
            return (
              <li
                key={`${file.name}-${file.size}-${idx}`}
                className="flex items-center gap-2.5 rounded-xl border border-line bg-surface-2 px-3 py-2"
              >
                <Icon size={18} weight="duotone" className="shrink-0 text-muted" />
                <span className="min-w-0 flex-1 truncate text-sm text-fg">{file.name}</span>
                {!disabled && (
                  <button
                    type="button"
                    onClick={() => remove(idx)}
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
          className={cn(
            "flex w-full items-center justify-center gap-2 rounded-xl border border-dashed border-line-strong px-4 py-3 text-sm text-muted transition-colors hover:border-accent hover:text-accent-text",
          )}
        >
          <FileArrowUp size={18} weight="bold" />
          <span>Thêm tài liệu minh chứng</span>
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
          PDF hoặc ảnh tối đa {MAX_MB}MB. Đã chọn {files.length}/{max}. Tài liệu chỉ được tải lên IPFS
          khi bạn xác nhận gửi.
        </p>
      )}
    </div>
  );
}
