require("@nomicfoundation/hardhat-toolbox");
require("dotenv").config();

const PRIVATE_KEY = process.env.PRIVATE_KEY;
const ETHERSCAN_API_KEY = process.env.ETHERSCAN_API_KEY || "";
// Amoy is the current Polygon PoS testnet (Mumbai was deprecated in April 2024).
const AMOY_RPC_URL =
  process.env.AMOY_RPC_URL || "https://rpc-amoy.polygon.technology";
const SEPOLIA_RPC_URL =
  process.env.SEPOLIA_RPC_URL || "https://ethereum-sepolia-rpc.publicnode.com";

// Only attach a signer when a key is actually configured (keeps `hardhat test`
// working without a .env file). Normalize: trim whitespace and ensure the 0x
// prefix Hardhat requires (MetaMask exports keys without it).
function normalizeKey(key) {
  if (!key) return undefined;
  const trimmed = key.trim();
  return trimmed.startsWith("0x") ? trimmed : `0x${trimmed}`;
}
const deployerKey = normalizeKey(PRIVATE_KEY);
const accounts = deployerKey ? [deployerKey] : [];

/** @type import('hardhat/config').HardhatUserConfig */
module.exports = {
  solidity: {
    version: "0.8.20",
    settings: {
      optimizer: {
        enabled: true,
        runs: 200,
      },
    },
  },
  networks: {
    hardhat: {},
    amoy: {
      url: AMOY_RPC_URL,
      chainId: 80002,
      accounts,
    },
    sepolia: {
      url: SEPOLIA_RPC_URL,
      chainId: 11155111,
      accounts,
    },
  },
  // Etherscan API V2: a single etherscan.io API key now verifies across all
  // supported chains (Sepolia, Polygon, Amoy, ...). Get one at etherscan.io.
  etherscan: {
    apiKey: ETHERSCAN_API_KEY,
  },
  gasReporter: {
    enabled: process.env.REPORT_GAS === "true",
    currency: "USD",
    token: "MATIC",
  },
  sourcify: {
    enabled: false,
  },
};
