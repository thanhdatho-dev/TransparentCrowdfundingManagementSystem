import { defineConfig, loadEnv } from "vite";
import react from "@vitejs/plugin-react";
import tailwindcss from "@tailwindcss/vite";
import path from "node:path";

// Admin console. Runs on its own port (5174) so it can sit alongside the donor
// client (5173) in dev. Same Vite-proxy trick: the browser only talks to this
// origin, sidestepping CORS, accepting the self-signed dev cert, and rewriting
// the refresh cookie so it survives on the HTTP dev origin.
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "");
  const target = (env.VITE_API_BASE || "https://localhost:7135").replace(/\/$/, "");
  const proxyCommon = { target, changeOrigin: true, secure: false };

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
    resolve: { alias: { "@": path.resolve(__dirname, "./src") } },
    server: {
      port: 5174,
      proxy: {
        "/api": apiProxy,
        "/uploads": proxyCommon,
      },
    },
    build: {
      rollupOptions: {
        output: {
          manualChunks: {
            // Wallet stack is the heaviest dependency; isolate it for caching.
            wallet: ["wagmi", "viem", "@tanstack/react-query"],
          },
        },
      },
      // viem/siwe are inherently large; this is an internal tool, not size-critical.
      chunkSizeWarningLimit: 1100,
    },
  };
});
