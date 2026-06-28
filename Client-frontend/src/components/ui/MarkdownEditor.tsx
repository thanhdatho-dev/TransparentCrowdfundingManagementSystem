import { useRef, useState } from "react";
import {
  TextB,
  TextItalic,
  TextHOne,
  ListBullets,
  LinkSimple,
  ImageSquare,
  Eye,
  PencilSimple,
} from "@phosphor-icons/react";
import { Media } from "@/lib/endpoints";
import { errorMessage } from "@/lib/api";
import { useToast } from "@/components/ui/Toast";
import { Markdown } from "@/components/ui/Markdown";

/**
 * Lightweight markdown editor: a formatting toolbar over a textarea, an inline image upload, and a
 * live preview. The value is markdown (rendered with <Markdown/>), which keeps storage a plain string
 * (no backend change) while giving creators bold/italic/headings/lists/links/images.
 */
export function MarkdownEditor({
  value,
  onChange,
  placeholder,
  rows = 6,
}: {
  value: string;
  onChange: (v: string) => void;
  placeholder?: string;
  rows?: number;
}) {
  const ref = useRef<HTMLTextAreaElement>(null);
  const toast = useToast();
  const [uploading, setUploading] = useState(false);
  const [preview, setPreview] = useState(false);

  // Wrap the current selection with `before`/`after`, or insert a placeholder if nothing is selected.
  const wrap = (before: string, after = before, placeholderText = "văn bản") => {
    const el = ref.current;
    if (!el) return;
    const start = el.selectionStart;
    const end = el.selectionEnd;
    const selected = value.slice(start, end) || placeholderText;
    const next = value.slice(0, start) + before + selected + after + value.slice(end);
    onChange(next);
    requestAnimationFrame(() => {
      el.focus();
      el.setSelectionRange(start + before.length, start + before.length + selected.length);
    });
  };

  // Insert text at the start of the current line (headings / list bullets).
  const prefixLine = (prefix: string) => {
    const el = ref.current;
    if (!el) return;
    const start = el.selectionStart;
    const lineStart = value.lastIndexOf("\n", start - 1) + 1;
    const next = value.slice(0, lineStart) + prefix + value.slice(lineStart);
    onChange(next);
    requestAnimationFrame(() => el.focus());
  };

  const insertAtCursor = (text: string) => {
    const el = ref.current;
    const pos = el ? el.selectionStart : value.length;
    onChange(value.slice(0, pos) + text + value.slice(pos));
  };

  const uploadImage = async (file: File) => {
    setUploading(true);
    try {
      const res = await Media.upload(file);
      insertAtCursor(`\n![ảnh](${res.url})\n`);
    } catch (e) {
      toast.error("Tải ảnh lên thất bại", errorMessage(e));
    } finally {
      setUploading(false);
    }
  };

  return (
    <div className="rounded-xl border border-line bg-bg">
      <div className="flex flex-wrap items-center gap-0.5 border-b border-line px-1.5 py-1">
        <ToolButton title="Đậm" onClick={() => wrap("**")}>
          <TextB size={16} weight="bold" />
        </ToolButton>
        <ToolButton title="Nghiêng" onClick={() => wrap("_")}>
          <TextItalic size={16} weight="bold" />
        </ToolButton>
        <ToolButton title="Tiêu đề" onClick={() => prefixLine("## ")}>
          <TextHOne size={16} weight="bold" />
        </ToolButton>
        <ToolButton title="Danh sách" onClick={() => prefixLine("- ")}>
          <ListBullets size={16} weight="bold" />
        </ToolButton>
        <ToolButton title="Liên kết" onClick={() => wrap("[", "](https://)", "nhãn")}>
          <LinkSimple size={16} weight="bold" />
        </ToolButton>
        <label
          title="Chèn ảnh"
          className="grid size-7 cursor-pointer place-items-center rounded-lg text-muted transition-colors hover:bg-surface-2 hover:text-fg"
        >
          <ImageSquare size={16} weight="bold" />
          <input
            type="file"
            accept="image/*"
            className="hidden"
            disabled={uploading}
            onChange={(e) => {
              const f = e.target.files?.[0];
              if (f) void uploadImage(f);
              e.target.value = "";
            }}
          />
        </label>
        {uploading && <span className="ml-1 text-xs text-muted">Đang tải lên…</span>}

        <button
          type="button"
          onClick={() => setPreview((p) => !p)}
          className="ml-auto inline-flex items-center gap-1 rounded-lg px-2 py-1 text-xs font-medium text-muted hover:bg-surface-2 hover:text-fg"
        >
          {preview ? <PencilSimple size={13} weight="bold" /> : <Eye size={13} weight="bold" />}
          {preview ? "Soạn thảo" : "Xem trước"}
        </button>
      </div>

      {preview ? (
        <div className="min-h-[8rem] px-3 py-2">
          {value.trim() ? <Markdown>{value}</Markdown> : <p className="text-sm text-faint">Chưa có nội dung để xem trước.</p>}
        </div>
      ) : (
        <textarea
          ref={ref}
          value={value}
          onChange={(e) => onChange(e.target.value)}
          rows={rows}
          placeholder={placeholder}
          className="w-full resize-y bg-transparent px-3 py-2 text-sm text-fg outline-none"
        />
      )}
    </div>
  );
}

function ToolButton({
  title,
  onClick,
  children,
}: {
  title: string;
  onClick: () => void;
  children: React.ReactNode;
}) {
  return (
    <button
      type="button"
      title={title}
      onClick={onClick}
      className="grid size-7 place-items-center rounded-lg text-muted transition-colors hover:bg-surface-2 hover:text-fg"
    >
      {children}
    </button>
  );
}
