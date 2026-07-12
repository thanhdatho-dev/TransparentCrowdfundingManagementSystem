import { API_BASE } from "./constants";
import type { ApiErrorBody } from "./types";

export class ApiError extends Error {
  statusCode: number;
  errorCode: string;
  details: unknown;
  constructor(body: Partial<ApiErrorBody> & { message: string }, statusCode: number) {
    super(body.message);
    this.name = "ApiError";
    this.statusCode = body.statusCode ?? statusCode;
    this.errorCode = body.errorCode ?? "UNKNOWN";
    this.details = body.details;
  }
}

// Auth hooks are registered by AuthProvider so the client can read the token
// and transparently refresh on a 401 once. Keeps api.ts free of React deps.
type AuthHooks = {
  getToken: () => string | null;
  refresh: () => Promise<string | null>;
};
let authHooks: AuthHooks = {
  getToken: () => null,
  refresh: async () => null,
};
export function setAuthHooks(hooks: AuthHooks) {
  authHooks = hooks;
}

interface RequestOptions {
  /** Send the HttpOnly refresh cookie (auth endpoints only). */
  withCredentials?: boolean;
  /** Skip the automatic 401 -> refresh -> retry (used by refresh itself). */
  noRetry?: boolean;
  signal?: AbortSignal;
  headers?: Record<string, string>;
}

async function request<T>(
  method: string,
  path: string,
  body?: unknown,
  opts: RequestOptions = {},
): Promise<T> {
  // Cookie/session auth endpoints: always send the refresh cookie and never run the
  // 401 -> refresh -> retry dance (refreshing in response to their own 401 is pointless,
  // and `refresh` would recurse). Note: `/auth/me` is intentionally excluded so it keeps
  // the transparent refresh-and-retry. (Was `/Auth` — capital, so it never matched.)
  const isAuthPath = /^\/auth\/(nonce|verify|refresh|logout)\b/i.test(path);
  const url = `${API_BASE}/api${path}`;

  const doFetch = async (): Promise<Response> => {
    const headers: Record<string, string> = { ...opts.headers };
    const token = authHooks.getToken();
    if (token) headers.Authorization = `Bearer ${token}`;

    let payload: BodyInit | undefined;
    if (body instanceof FormData) {
      payload = body; // browser sets multipart boundary
    } else if (body !== undefined) {
      headers["Content-Type"] = "application/json";
      payload = JSON.stringify(body);
    }

    return fetch(url, {
      method,
      headers,
      body: payload,
      credentials: opts.withCredentials || isAuthPath ? "include" : "same-origin",
      signal: opts.signal,
    });
  };

  let res = await doFetch();

  // Transparent single refresh-and-retry on auth failure for protected calls.
  if (res.status === 401 && !opts.noRetry && !isAuthPath) {
    const fresh = await authHooks.refresh();
    if (fresh) res = await doFetch();
  }

  // 204 = no content. Return null (NOT undefined): TanStack Query rejects an undefined queryFn result
  // ("Query data cannot be undefined") and keeps the query pending/refetching, which e.g. hides the
  // "create first proposal" form (proposals/current returns 204 when a campaign has no proposal yet).
  if (res.status === 204) return null as T;

  const text = await res.text();
  const data = text ? safeJson(text) : null;

  if (!res.ok) {
    const errBody =
      data && typeof data === "object"
        ? (data as ApiErrorBody)
        : { message: text || res.statusText, statusCode: res.status, errorCode: "HTTP_ERROR" };
    throw new ApiError(errBody, res.status);
  }

  return data as T;
}

function safeJson(text: string): unknown {
  try {
    return JSON.parse(text);
  } catch {
    return text;
  }
}

export const api = {
  get: <T>(path: string, opts?: RequestOptions) => request<T>("GET", path, undefined, opts),
  post: <T>(path: string, body?: unknown, opts?: RequestOptions) =>
    request<T>("POST", path, body, opts),
  patch: <T>(path: string, body?: unknown, opts?: RequestOptions) =>
    request<T>("PATCH", path, body, opts),
  delete: <T>(path: string, opts?: RequestOptions) => request<T>("DELETE", path, undefined, opts),
};

/** Human-friendly message for any thrown error (ApiError or network). */
export function errorMessage(err: unknown): string {
  if (err instanceof ApiError) return err.message;
  if (err instanceof Error) {
    if (err.name === "AbortError") return "Yêu cầu đã bị hủy";
    if (err.message.includes("Failed to fetch"))
      return "Không thể kết nối tới API. Backend đã chạy chưa?";
    return err.message;
  }
  return "Đã xảy ra lỗi";
}

export function errorCode(err: unknown): string | null {
  return err instanceof ApiError ? err.errorCode : null;
}
