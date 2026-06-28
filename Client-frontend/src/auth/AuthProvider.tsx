import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useRef,
  useState,
  type ReactNode,
} from "react";
import { useAccount, useSignMessage } from "wagmi";
import { SiweMessage } from "siwe";
import { api, setAuthHooks } from "@/lib/api";
import { API_BASE, CHAIN_ID } from "@/lib/constants";
import { isAddressEqual } from "@/lib/format";
import type { MeResponse, NonceResponse, VerifyResponse } from "@/lib/types";
import { decodeClaims, hasRole, type TokenClaims } from "./jwt";

type Status = "loading" | "unauthenticated" | "authenticated";

interface AuthState {
  status: Status;
  token: string | null;
  me: MeResponse | null;
  claims: TokenClaims | null;
  address?: `0x${string}`;
  isConnected: boolean;
  isAdmin: boolean;
  isCreator: boolean;
  emailVerified: boolean;
  signingIn: boolean;
  signIn: () => Promise<void>;
  signOut: () => Promise<void>;
  refreshMe: () => Promise<void>;
  /** Re-pull a fresh token + /auth/me (e.g. after email verification). */
  recheckSession: () => Promise<void>;
}

const AuthContext = createContext<AuthState | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const { address, isConnected } = useAccount();
  const { signMessageAsync } = useSignMessage();

  const [token, setToken] = useState<string | null>(null);
  const [me, setMe] = useState<MeResponse | null>(null);
  const [status, setStatus] = useState<Status>("loading");
  const [signingIn, setSigningIn] = useState(false);

  // Keep a ref for the api client's getToken hook (avoids stale closures).
  const tokenRef = useRef<string | null>(null);
  const refreshTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

  // Set the token in state AND synchronously in the ref, so any request made
  // before the next render (e.g. loadMe() right after sign-in) carries it.
  // Without this, /auth/me would go out with the previous token and 401.
  const applyToken = useCallback((t: string | null) => {
    tokenRef.current = t;
    setToken(t);
  }, []);

  const claims = useMemo(() => decodeClaims(token), [token]);

  const clearRefreshTimer = () => {
    if (refreshTimer.current) {
      clearTimeout(refreshTimer.current);
      refreshTimer.current = null;
    }
  };

  // GET /auth/refresh — uses the HttpOnly cookie, returns a fresh short-lived token.
  const refresh = useCallback(async (): Promise<string | null> => {
    try {
      // Cookie-only refresh works on reload / after expiry. If we still hold a live token, pass it
      // as Bearer so the server can rotate (blacklist) its jti — optional, never required.
      const current = tokenRef.current;
      const res = await fetch(`${API_BASE}/api/auth/refresh`, {
        method: "GET",
        credentials: "include",
        headers: current ? { Authorization: `Bearer ${current}` } : undefined,
      });
      if (!res.ok) throw new Error("refresh failed");
      const data = (await res.json()) as { accessToken: string };
      applyToken(data.accessToken);
      return data.accessToken;
    } catch {
      applyToken(null);
      setMe(null);
      setStatus("unauthenticated");
      return null;
    }
  }, [applyToken]);

  // Register hooks so api.ts can read the token and auto-refresh on 401.
  useEffect(() => {
    setAuthHooks({ getToken: () => tokenRef.current, refresh });
  }, [refresh]);

  // Schedule a proactive refresh ~45s before token expiry.
  useEffect(() => {
    clearRefreshTimer();
    if (!claims?.exp) return;
    const msUntil = claims.exp * 1000 - Date.now() - 45_000;
    refreshTimer.current = setTimeout(() => void refresh(), Math.max(5_000, msUntil));
    return clearRefreshTimer;
  }, [claims?.exp, refresh]);

  const loadMe = useCallback(async () => {
    try {
      const data = await api.get<MeResponse>("/auth/me");
      setMe(data);
    } catch {
      setMe(null);
    }
  }, []);

  // Refresh both the token and the /auth/me snapshot. Used after email
  // verification so the new status lands without forcing a re-login.
  const recheckSession = useCallback(async () => {
    await refresh();
    await loadMe();
  }, [refresh, loadMe]);

  // On mount: try to restore a session from the refresh cookie.
  useEffect(() => {
    let active = true;
    (async () => {
      const t = await refresh();
      if (!active) return;
      if (t) {
        await loadMe();
        setStatus("authenticated");
      } else {
        setStatus("unauthenticated");
      }
    })();
    return () => {
      active = false;
    };
  }, [refresh, loadMe]);

  // SIWE: nonce -> message -> personal_sign -> verify.
  const signIn = useCallback(async () => {
    if (!address) throw new Error("Vui lòng kết nối ví trước");
    setSigningIn(true);
    try {
      const { nonce } = await api.post<NonceResponse>("/auth/nonce", undefined, {
        withCredentials: true,
      });
      const message = new SiweMessage({
        domain: window.location.host,
        address,
        statement: "Đăng nhập vào Cairn",
        uri: window.location.origin,
        version: "1",
        chainId: CHAIN_ID,
        nonce,
      }).prepareMessage();

      const signature = await signMessageAsync({ message });

      const verify = await api.post<VerifyResponse>(
        "/auth/verify",
        { message, signature },
        { withCredentials: true },
      );
      applyToken(verify.accessToken);
      await loadMe();
      setStatus("authenticated");
    } finally {
      setSigningIn(false);
    }
  }, [address, signMessageAsync, loadMe, applyToken]);

  const signOut = useCallback(async () => {
    clearRefreshTimer();
    try {
      await api.delete("/auth/logout", { withCredentials: true });
    } catch {
      /* best effort */
    }
    applyToken(null);
    setMe(null);
    setStatus("unauthenticated");
  }, [applyToken]);

  // If the connected wallet changes or disconnects, drop the session — the token
  // is bound to a specific wallet.
  const lastAddress = useRef<string | undefined>(undefined);
  useEffect(() => {
    if (status === "loading") return;
    const prev = lastAddress.current;
    lastAddress.current = address;
    if (prev && !isAddressEqual(prev, address) && status === "authenticated") {
      void signOut();
    }
  }, [address, status, signOut]);

  const value: AuthState = {
    status,
    token,
    me,
    claims,
    address,
    isConnected,
    isAdmin: hasRole(claims, "Admin"),
    isCreator: hasRole(claims, "Creator") || hasRole(claims, "Admin"),
    // Trust either source: a fresh /auth/me (server truth) OR the JWT claim. Using
    // OR (not ??) so a still-false claim on an old token can't mask a verified email.
    emailVerified: (claims?.emailVerified ?? false) || (me?.emailConfirmed ?? false),
    signingIn,
    signIn,
    signOut,
    refreshMe: loadMe,
    recheckSession,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth(): AuthState {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within <AuthProvider>");
  return ctx;
}
