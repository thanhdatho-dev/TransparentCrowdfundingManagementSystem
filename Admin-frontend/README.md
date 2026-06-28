# Cairn Admin

Admin / moderation console for the Cairn crowdfunding platform (Sepolia). Separate
app from the donor/creator client; consumes only `/api/admin/*` plus shared SIWE auth.

## Access
Admin is **not** self-service. The wallet that deployed the `CrowdFundingPlatform`
(its on-chain `owner()`) is auto-granted the `Admin` role by the backend on SIWE
sign-in. Connect that wallet and sign in — any other wallet is shown a "not an admin"
gate. The server enforces this on every call; the UI gate is cosmetic.

## Stack
Vite + React + TypeScript, wagmi/viem + SIWE, TanStack Query, Tailwind v4. Shares the
donor client's design tokens (Geist, single emerald accent, zinc neutrals, dual theme).

## Run
```bash
npm install
npm run dev        # http://localhost:5174  (Vite proxies /api -> VITE_API_BASE)
```
Set `VITE_API_BASE` in `.env` (default `https://localhost:7135`). In dev the app calls
relative URLs proxied to the backend — no CORS, self-signed cert accepted, refresh
cookie rewritten to survive the HTTP dev origin.

## Surfaces
- **Overview** — live counts (pending / reports / appeals).
- **Approval queue** — review submitted campaigns, approve or reject with a reason.
- **Campaign review** — full detail + moderation actions.
- **Reports** — donor complaints.
- **Appeals** — creator responses with deadlines.
- **Moderation** — open appeal window, ban / unban (web2), suspend on-chain (owner-signed, refunds donors).
