const { ethers, network } = require("hardhat");
const fs = require("fs");
const path = require("path");

const STATE = ["FUNDING", "FAIL", "ACTIVE", "BANNED", "COMPLETED", "EXPIRED"];

function loadAddresses() {
  const chainId = network.config.chainId;
  const file = path.join(
    __dirname,
    "..",
    "ignition",
    "deployments",
    `chain-${chainId}`,
    "deployed_addresses.json"
  );
  const json = JSON.parse(fs.readFileSync(file, "utf8"));
  return {
    usdt: json["CrowdFundingTestnetModule#MockUSDT"],
    platform: json["CrowdFundingTestnetModule#CrowdFundingPlatform"],
  };
}

async function main() {
  const { usdt: usdtAddr, platform: platformAddr } = loadAddresses();
  const platform = await ethers.getContractAt("CrowdFundingPlatform", platformAddr);
  const usdt = await ethers.getContractAt("MockUSDT", usdtAddr);

  // Which campaign + which account to inspect (defaults: latest campaign, your signer).
  const [signer] = await ethers.getSigners();
  const account = process.env.ACCOUNT || signer.address;
  let campaignAddr = process.env.CAMPAIGN;
  if (!campaignAddr) {
    const count = await platform.getCampaignCount();
    if (count === 0n) throw new Error("No campaigns published yet.");
    campaignAddr = await platform.campaignList(count - 1n);
  }

  const campaign = await ethers.getContractAt("Campaign", campaignAddr);
  const info = await campaign.getCampaignInfo();
  const balance = await usdt.balanceOf(account);
  const allowance = await usdt.allowance(account, campaignAddr);

  const f = (x) => ethers.formatUnits(x, 6);
  console.log("=== Campaign ===");
  console.log("address        :", campaignAddr);
  console.log("state          :", STATE[info.state], info.state === 0n ? "(donations allowed)" : "(donations NOT allowed)");
  console.log("funded / target:", f(info.fundedAmount), "/", f(info.fundingTarget), "USDT");
  console.log("\n=== Donor account ===");
  console.log("address        :", account);
  console.log("USDT balance   :", f(balance), "USDT");
  console.log("allowance->camp:", f(allowance), "USDT");

  console.log("\n=== Can this account donate $1 right now? ===");
  const checks = [
    [info.state === 0n, "campaign is in FUNDING state"],
    [info.fundedAmount < info.fundingTarget, "target not yet reached"],
    [balance >= 1_000_000n, "holds >= 1 USDT"],
    [allowance >= 1_000_000n, "approved campaign for >= 1 USDT"],
  ];
  let ok = true;
  for (const [pass, label] of checks) {
    console.log(`  ${pass ? "PASS" : "FAIL"}  ${label}`);
    ok = ok && pass;
  }
  console.log(ok ? "\n=> donate(1000000) should succeed." : "\n=> Fix the FAIL line(s) above first.");
}

main().catch((e) => {
  console.error(e.shortMessage || e.message || e);
  process.exitCode = 1;
});
