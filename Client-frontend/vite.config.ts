import { defineConfig, loadEnv } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import path from "node:path";

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "");
  // Backend origin to proxy to in dev. Defaults to the HTTPS dev endpoint.
  const target = (env.VITE_API_BASE || "https://localhost:7135").replace(/\/$/, "");

  // Proxy API/hub/upload traffic so the browser talks to the Vite origin only:
  // sidesteps CORS, accepts the self-signed dev cert (secure:false), and keeps
  // the HttpOnly refresh cookie same-origin.
  const proxyCommon = { target, changeOrigin: true, secure: false };

  // The HTTPS backend sets the refresh cookie as Secure (+ maybe SameSite=None),
  // which the browser drops on the HTTP dev origin. Rewrite it so the cookie
  // survives locally and session refresh works. Dev-only; prod is unaffected.
  // eslint-disable-next-line @typescript-eslint/no-explicit-any
  const apiProxy: any = {
    ...proxyCommon,
    configure: (proxy: any) => {
      proxy.on("proxyRes", (proxyRes: any) => {
        const sc = proxyRes.headers["set-cookie"];
        if (Array.isArray(sc)) {
          proxyRes.headers["set-cookie"] = sc.map((c: string) =>
            c.replace(/;\s*Secure/gi, "").replace(/;\s*SameSite=None/gi, "; SameSite=Lax"),
          );
        }
      });
    },
  };

  return {
    plugins: [react(), tailwindcss()],
    resolve: {
      alias: {
        "@": path.resolve(__dirname, "./src"),
      },
    },
    server: {
      port: 5173,
      proxy: {
        "/api": apiProxy,
        "/uploads": proxyCommon,
        "/hubs": { ...proxyCommon, ws: true },
      },
    },
    build: {
      rollupOptions: {
        output: {
          manualChunks: {
            // Wallet stack is the heaviest dependency; isolate it for caching.
            wallet: ["wagmi", "viem", "@tanstack/react-query"],
            signalr: ["@microsoft/signalr"],
          },
        },
      },
      chunkSizeWarningLimit: 900,
    },
  };
});
