import { createConfig, http } from "wagmi";
import { sepolia, polygonAmoy } from "wagmi/chains";
import { injected } from "wagmi/connectors";

// Both testnets registered (Sepolia + Polygon Amoy) so the wallet is recognized on
// either network; the app's active chain is picked by VITE_CHAIN_ID (see constants.ts).
// Injected wallets (MetaMask etc.) as the primary connector. WalletConnect is omitted to
// keep the bundle lean — add `walletConnect({ projectId })` here for mobile/QR support.
//
// Transports default to the chain's PUBLIC RPC, which is rate-limited and can drop `balanceOf`
// reads (leaving on-chain reads like the creator's balance undefined). Set VITE_SEPOLIA_RPC_URL /
// VITE_AMOY_RPC_URL (e.g. your Alchemy endpoint) for reliable reads. Not committed — keep keys in .env.
const sepoliaRpc = import.meta.env.VITE_SEPOLIA_RPC_URL as string | undefined;
const amoyRpc = import.meta.env.VITE_AMOY_RPC_URL as string | undefined;

export const wagmiConfig = createConfig({
  chains: [sepolia, polygonAmoy],
  connectors: [injected({ shimDisconnect: true })],
  transports: {
    [sepolia.id]: http(sepoliaRpc),
    [polygonAmoy.id]: http(amoyRpc),
  },
  ssr: false,
});

declare module "wagmi" {
  interface Register {
    config: typeof wagmiConfig;
  }
}
