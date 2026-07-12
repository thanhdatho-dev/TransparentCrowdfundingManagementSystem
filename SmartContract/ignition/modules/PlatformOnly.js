const { buildModule } = require("@nomicfoundation/hardhat-ignition/modules");

/**
 * Redeploy ONLY the CrowdFundingPlatform against an already-deployed MockUSDT.
 *
 * Use this when a Campaign-logic fix needs to ship but the test token should stay put (so existing
 * wallets keep their USDT balances/approvals). The platform's constructor deploys a fresh Campaign
 * implementation, so a new platform = the patched Campaign bytecode for every campaign cloned from
 * it. Existing platforms/clones keep their old bytecode (immutable).
 *
 * Pass the existing MockUSDT address per chain via a parameters file, e.g.:
 *   npx hardhat ignition deploy ignition/modules/PlatformOnly.js \
 *     --network sepolia --parameters ignition/params.sepolia.json
 *
 * For a clean-slate deploy (new MockUSDT + platform) use CrowdFundingTestnet.js instead.
 */
module.exports = buildModule("PlatformOnlyModule", (m) => {
  const quorumPercent = m.getParameter("quorumPercent", 60);
  // Required: the existing MockUSDT address on the target chain.
  const usdtAddress = m.getParameter("usdtAddress");

  const usdt = m.contractAt("MockUSDT", usdtAddress);
  const platform = m.contract("CrowdFundingPlatform", [usdtAddress, quorumPercent]);

  const campaignImplementation = m.staticCall(platform, "campaignImplementation");

  return { usdt, platform, campaignImplementation };
});
