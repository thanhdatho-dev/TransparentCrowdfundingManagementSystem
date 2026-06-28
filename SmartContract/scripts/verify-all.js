const { ethers, run, network } = require("hardhat");
const fs = require("fs");
const path = require("path");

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

async function verify(address, constructorArguments) {
  try {
    console.log(`Verifying ${address} ...`);
    await run("verify:verify", { address, constructorArguments });
    console.log("  ✓ verified\n");
  } catch (e) {
    const msg = e.message || String(e);
    if (msg.toLowerCase().includes("already verified")) {
      console.log("  already verified\n");
    } else {
      console.log(`  ✗ ${msg}\n`);
    }
  }
}

async function main() {
  const { usdt, platform: platformAddr } = loadAddresses();
  const platform = await ethers.getContractAt("CrowdFundingPlatform", platformAddr);

  // The clone target: verifying this makes EVERY campaign clone browsable on the
  // explorer as an EIP-1167 minimal proxy. Its constructor takes no arguments.
  const implementation = await platform.campaignImplementation();
  const quorum = await platform.quorumPercent();

  console.log(`MockUSDT       : ${usdt}`);
  console.log(`Platform       : ${platformAddr}`);
  console.log(`Campaign impl  : ${implementation}\n`);

  await verify(usdt, []);
  await verify(platformAddr, [usdt, quorum]);
  await verify(implementation, []); // <-- the one that covers all clones
}

main().catch((e) => {
  console.error(e);
  process.exitCode = 1;
});
