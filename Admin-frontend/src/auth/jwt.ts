// Minimal JWT payload reader. We only read non-sensitive claims to drive UI
// (admin gate). The server is always the real guard.

export interface TokenClaims {
  wallet?: string;
  roles: string[];
  exp?: number; // seconds since epoch
}

const MS_ROLE = "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";

function base64UrlDecode(segment: string): string {
  const padded = segment.replace(/-/g, "+").replace(/_/g, "/");
  const pad = padded.length % 4 ? "=".repeat(4 - (padded.length % 4)) : "";
  return atob(padded + pad);
}

function collectRoles(payload: Record<string, unknown>): string[] {
  const out = new Set<string>();
  for (const key of ["role", "roles", MS_ROLE]) {
    const val = payload[key];
    if (typeof val === "string") out.add(val);
    else if (Array.isArray(val)) val.forEach((r) => typeof r === "string" && out.add(r));
  }
  return [...out];
}

export function decodeClaims(token: string | null): TokenClaims | null {
  if (!token) return null;
  const parts = token.split(".");
  if (parts.length < 2) return null;
  try {
    const payload = JSON.parse(base64UrlDecode(parts[1])) as Record<string, unknown>;
    return {
      wallet: typeof payload.wallet === "string" ? payload.wallet : undefined,
      roles: collectRoles(payload),
      exp: typeof payload.exp === "number" ? payload.exp : undefined,
    };
  } catch {
    return null;
  }
}

export function hasRole(claims: TokenClaims | null, role: string): boolean {
  if (!claims) return false;
  return claims.roles.some((r) => r.toLowerCase() === role.toLowerCase());
}
