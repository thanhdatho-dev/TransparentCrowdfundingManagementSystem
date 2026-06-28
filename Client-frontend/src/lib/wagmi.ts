import { createConfig, http } from "wagmi";
import { sepolia, polygonAmoy } from "wagmi/chains";
import { injected } from "wagmi/connectors";

// Both testnets registered (Sepolia + Polygon Amoy) so the wallet is recognized on
// either network; the app's active chain is picked by VITE_CHAIN_ID (see constants.ts).
// Injected wallets (MetaMask etc.) as the primary connector. WalletConnect is omitted to
// keep the bundle lean — add `walletConnect({ projectId })` here for mobile/QR support.
export const wagmiConfig = createConfig({
  chains: [sepolia, polygonAmoy],
  connectors: [injected({ shimDisconnect: true })],
  transports: {
    [sepolia.id]: http(),
    [polygonAmoy.id]: http(),
  },
  ssr: false,
});

declare module "wagmi" {
  interface Register {
    config: typeof wagmiConfig;
  }
}
