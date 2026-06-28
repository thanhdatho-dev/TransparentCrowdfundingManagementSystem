import { createConfig, http } from "wagmi";
import { sepolia, polygonAmoy } from "wagmi/chains";
import { injected } from "wagmi/connectors";

// Both testnets registered (Sepolia + Polygon Amoy); the active chain is picked by
// VITE_CHAIN_ID (see constants.ts). Injected wallets (MetaMask et al.). The admin signs
// in with the platform deployer/owner wallet — same SIWE flow as the donor client.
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
