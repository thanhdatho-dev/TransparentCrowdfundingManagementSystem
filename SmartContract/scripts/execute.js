const { ethers, network } = require("hardhat");
const fs = require("fs");
const path = require("path");

const STATE = ["FUNDING", "FAIL", "ACTIVE", "BANNED", "COMPLETED", "EXPIRED"];
const PSTATE = ["VOTING", "APPROVED", "FAIL", "EXECUTED"];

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
  return { platform: json["CrowdFundingTestnetModule#CrowdFundingPlatform"] };
}

async function main() {
  const { platform: platformAddr } = loadAddresses();
  const platform = await ethers.getContractAt("CrowdFundingPlatform", platformAddr);

  const count = await platform.getCampaignCount();
  const campaignAddr = await platform.campaignList(count - 1n);
  const campaign = await ethers.getContractAt("Campaign", campaignAddr);

  // Resolve the proposal first (turns VOTING -> APPROVED/FAIL once the window passes).
  await (await campaign.syncState()).wait();
  const p = await campaign.getCurrentProposal();
  console.log(`Proposal #${p.id}: state=${PSTATE[p.state]}, forVotes=${ethers.formatUnits(p.forVotes, 6)}`);

  console.log("Executing approved proposal...");
  await (await campaign.executeProposal()).wait();

  const info = await campaign.getCampaignInfo();
  console.log({
    campaign: campaignAddr,
    state: STATE[info.state],
    spent: ethers.formatUnits(info.spentAmount, 6),
  });
}

main().catch((e) => {
  console.error(e.shortMessage || e.message || e);
  process.exitCode = 1;
});
