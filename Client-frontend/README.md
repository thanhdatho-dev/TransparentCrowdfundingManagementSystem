# Cairn — on-chain crowdfunding client

The user-facing web client for a Web3 crowdfunding platform on Ethereum **Sepolia**. Donors discover
and back campaigns; creators draft, get verified, publish on-chain, and run donor-governed spending.
The backend is an indexed cache + transaction builder; **money-moving actions are unsigned txs the
wallet signs locally** (see `FRONTEND_API.md`).

> Admin / moderation lives in a separate web app and is intentionally not part of this client.

## Stack

- **Vite + React 18 + TypeScript**
- **Tailwind v4** (CSS-variable tokens, light/dark, single emerald accent)
- **wagmi v2 + viem** for wallet + on-chain sends
- **TanStack Query** for server state
- **siwe** for Sign-In with Ethereum
- **@microsoft/signalr** for live campaign updates
- **Geist / Geist Mono** type, **Phosphor** icons, **Motion** for restrained animation

## Run it

```bash
npm install
cp .env.example .env   # then set VITE_API_BASE to your backend
npm run dev            # http://localhost:5173
```

| Script | Does |
|---|---|
| `npm run dev` | Vite dev server |
| `npm run build` | typecheck (`tsc -b`) + production build |
| `npm run preview` | serve the production build |
| `npm run typecheck` | types only |

### Environment

```
VITE_API_BASE=http://localhost:5038      # backend origin (no trailing slash needed)
```

- For **cookie-based refresh** to work cross-origin, add this client's origin to the backend's
  `Cors:AllowedOrigins` (it switches to `AllowCredentials`). Otherwise only the bearer token flows.
- If you point at the **HTTPS** backend (`https://localhost:7135`), accept the dev certificate in
  your browser first or `fetch` will fail.

## Structure

```
src/
  lib/         types, api client (auth refresh + error envelope), endpoints, format, constants, wagmi
  auth/        SIWE AuthProvider (nonce -> sign -> verify), JWT claim reader
  hooks/       react-query hooks, useTxRunner (prepare -> sign -> track), SignalR, useClickOutside
  components/
    ui/        Button, Card, Badge, Field, Modal, Toast, Progress, Skeleton, States, Identity, Pagination
    layout/    Navbar, Footer, ThemeToggle, Logo, shell
    wallet/    ConnectButton (connect + SIWE + account menu)
    campaign/  CampaignCard, badges, DonatePanel, ProposalPanel, DonationsList, ReportDialog, TxModal
    media/     MediaUpload
    auth/      RequireAuth, EmailVerifyDialog
  pages/       Home, Explore, Categories, HowItWorks, CampaignDetail, Profile, NotFound, creator/*
```

### Money & data conventions

- USDT amounts are **6-decimal base-unit strings**, handled with `BigInt` in `lib/format.ts`
  (`toBaseUnits` / `formatUsdt`). Never parsed as JS numbers.
- The on-chain write pattern is centralized in `hooks/useTxRunner.ts`: optional ERC20 approve →
  sign + wait → main tx → sign + wait → `POST /transactions/track`, with phase reporting for the UI.
- Render `state` (effective), not `chainState` (raw last-indexed), per the API guide.

## Notes for the backend (assumptions to confirm)

Two endpoints weren't fully specified; the client makes reasonable assumptions, easy to adjust:

1. **Email verify message** (`EmailVerifyDialog`): the client signs a plaintext message
   `Cairn email verification\nWallet: <addr>\nEmail: <email>` and posts `{ email, walletAddress,
   message, signature }`. If the backend expects a specific message format, update that string.
2. **Publish → clone address** (`DraftDetail` publish step): after `prepare-publish` is signed, the
   client reads the tx receipt and auto-detects the new campaign clone address (the first log emitter
   that isn't the factory or USDT), then calls `POST /campaigns/link`. The creator can verify/paste
   the address manually before linking. If the factory emits a `CampaignPublished` event with a known
   ABI, decoding that would be more robust.

Also: **WalletConnect** is omitted from `lib/wagmi.ts` to keep the bundle lean (injected wallets
only). Add the `walletConnect` connector + a project id there to enable mobile/QR wallets.
