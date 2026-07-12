import { Media } from "@/lib/endpoints";
import type { MediaUploadResult } from "@/lib/types";

/**
 * Pin picked files to IPFS in order, returning their upload results. This is called only at the
 * moment the user commits to a major action (submits a report/appeal, signs a proposal) — never on
 * mere file selection — so a picked-then-abandoned file never reaches IPFS.
 */
export async function uploadFiles(files: File[]): Promise<MediaUploadResult[]> {
  const out: MediaUploadResult[] = [];
  for (const file of files) {
    out.push(await Media.upload(file));
  }
  return out;
}
