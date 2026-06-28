const { buildModule } = require("@nomicfoundation/hardhat-ignition/modules");

/**
 * Testnet deployment (Amoy). Polygon's Amoy testnet has no canonical USDT, so we
 * deploy a MockUSDT (6 decimals, open mint) and wire the platform to it. Anyone can
 * mint test USDT to exercise the full donate/vote/withdraw flow.
 *
 * For mainnet use ignition/modules/CrowdFunding.js with the real USDT address instead.
 */
module.exports = buildModule("CrowdFundingTestnetModule", (m) => {
  const quorumPercent = m.getParameter("quorumPercent", 60);

  const usdt = m.contract("MockUSDT", []);
  const platform = m.contract("CrowdFundingPlatform", [usdt, quorumPercent]);

  const campaignImplementation = m.staticCall(
    platform,
    "campaignImplementation"
  );

  return { usdt, platform, campaignImplementation };
});
