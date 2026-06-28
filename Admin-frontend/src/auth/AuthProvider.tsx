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
  /** True only when the signed-in wallet is the platform owner (Admin role in JWT). */
  isAdmin: boolean;
  signingIn: boolean;
  signIn: () => Promise<void>;
  signOut: () => Promise<void>;
}

const AuthContext = createContext<AuthState | null>(null);

export function AuthProvider({ children }: { children: ReactNode }) {
  const { address, isConnected } = useAccount();
  const { signMessageAsync } = useSignMessage();

  const [token, setToken] = useState<string | null>(null);
  const [me, setMe] = useState<MeResponse | null>(null);
  const [status, setStatus] = useState<Status>("loading");
  const [signingIn, setSigningIn] = useState(false);

  const tokenRef = useRef<string | null>(null);
  const refreshTimer = useRef<ReturnType<typeof setTimeout> | null>(null);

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

  const refresh = useCallback(async (): Promise<string | null> => {
    try {
      const res = await fetch(`${API_BASE}/api/auth/refresh`, {
        method: "GET",
        credentials: "include",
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

  useEffect(() => {
    setAuthHooks({ getToken: () => tokenRef.current, refresh });
  }, [refresh]);

  // Proactive refresh ~45s before expiry.
  useEffect(() => {
    clearRefreshTimer();
    if (!claims?.exp) return;
    const msUntil = claims.exp * 1000 - Date.now() - 45_000;
    refreshTimer.current = setTimeout(() => void refresh(), Math.max(5_000, msUntil));
    return clearRefreshTimer;
  }, [claims?.exp, refresh]);

  const loadMe = useCallback(async () => {
    try {
      setMe(await api.get<MeResponse>("/auth/me"));
    } catch {
      setMe(null);
    }
  }, []);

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
        statement: "Đăng nhập vào Cairn Admin",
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

  // The token is bound to a wallet; drop the session if the wallet changes/disconnects.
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
    signingIn,
    signIn,
    signOut,
  };

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuth(): AuthState {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within <AuthProvider>");
  return ctx;
}
