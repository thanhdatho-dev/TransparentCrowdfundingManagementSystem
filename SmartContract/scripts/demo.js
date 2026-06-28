const { ethers, network } = require("hardhat");
const fs = require("fs");
const path = require("path");

// 6-decimal USDT helper.
const USDT = (n) => BigInt(n) * 1_000_000n;

const STATE = ["FUNDING", "FAIL", "ACTIVE", "BANNED", "COMPLETED", "EXPIRED"];

// Reads the addresses Ignition recorded for the current chain.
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

async function now() {
  return (await ethers.provider.getBlock("latest")).timestamp;
}

async function main() {
  const [signer] = await ethers.getSigners();
  const { usdt: usdtAddr, platform: platformAddr } = loadAddresses();

  console.log(`Network : ${network.name}`);
  console.log(`Signer  : ${signer.address}`);
  console.log(`USDT    : ${usdtAddr}`);
  console.log(`Platform: ${platformAddr}\n`);

  const usdt = await ethers.getContractAt("MockUSDT", usdtAddr);
  const platform = await ethers.getContractAt("CrowdFundingPlatform", platformAddr);

  // [1] Mint test USDT to the signer.
  console.log("[1] Minting 1,000,000 test USDT...");
  await (await usdt.mint(signer.address, USDT(1_000_000))).wait();
  console.log(`    balance = ${ethers.formatUnits(await usdt.balanceOf(signer.address), 6)} USDT\n`);

  // [2] Publish a campaign (target 1,000 USDT, funding window 7 days).
  const target = USDT(1_000);
  const fee = (target * 5n) / 100n;
  const fundingEnd = (await now()) + 7 * 24 * 60 * 60;
  console.log("[2] Publishing campaign (target 1,000 USDT, 5% fee = 50 USDT)...");
  await (await usdt.approve(platformAddr, fee)).wait();
  await (await platform.publishCampaign(target, fundingEnd)).wait();
  const count = await platform.getCampaignCount();
  const campaignAddr = await platform.campaignList(count - 1n);
  const campaign = await ethers.getContractAt("Campaign", campaignAddr);
  console.log(`    campaign = ${campaignAddr}\n`);

  // [3] Donate the full target -> auto-activates.
  console.log("[3] Donating 1,000 USDT to reach the target...");
  await (await usdt.approve(campaignAddr, target)).wait();
  await (await campaign.donate(target)).wait();
  let info = await campaign.getCampaignInfo();
  console.log(`    state = ${STATE[info.state]}, funded = ${ethers.formatUnits(info.fundedAmount, 6)} USDT\n`);

  // [4] Create a spending proposal (100 USDT = 10%, the first-proposal cap).
  const voteEnd = (await now()) + 24 * 60 * 60 + 600; // 24h + buffer
  console.log("[4] Creating proposal (100 USDT)...");
  await (
    await campaign.createProposal([ethers.toUtf8Bytes("QmDemoProposalCID")], USDT(100), voteEnd)
  ).wait();

  // [5] Vote FOR (the signer holds 100% of the stake, well over the 60% quorum).
  console.log("[5] Voting FOR...");
  await (await campaign.castVote(true)).wait();
  const p = await campaign.getCurrentProposal();
  console.log(`    forVotes = ${ethers.formatUnits(p.forVotes, 6)} USDT (quorum needs 600)\n`);

  console.log("Done. Live state:");
  info = await campaign.getCampaignInfo();
  console.log({
    state: STATE[info.state],
    funded: ethers.formatUnits(info.fundedAmount, 6),
    donors: info.donorCount.toString(),
    proposals: info.proposalCount.toString(),
  });
  console.log(
    `\nNOTE: executeProposal() unlocks at ${new Date(Number(voteEnd) * 1000).toISOString()}` +
      `\n      (24h voting window must pass on a live chain). Run scripts/execute.js after that.`
  );
}

main().catch((e) => {
  console.error(e);
  process.exitCode = 1;
});
