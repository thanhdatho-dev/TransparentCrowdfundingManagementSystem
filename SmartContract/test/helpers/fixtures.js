const { ethers } = require("hardhat");
const { time } = require("@nomicfoundation/hardhat-toolbox/network-helpers");

/* -------------------------------------------------------------------------- */
/*                                  Constants                                  */
/* -------------------------------------------------------------------------- */

const USDT = (n) => ethers.parseUnits(n.toString(), 6);

const FUNDING_TARGET = USDT(100_000); // 100k USDT
const CREATOR_FEE = (FUNDING_TARGET * 5n) / 100n; // 5% = 5k USDT
const MINT_AMOUNT = USDT(1_000_000);

const ONE_DAY = 24 * 60 * 60;
const THIRTY_DAYS = 30 * ONE_DAY;

// Donation split that exactly reaches the target and gives donor1 the 60% quorum.
const DONOR1_AMOUNT = USDT(60_000);
const DONOR2_AMOUNT = USDT(40_000);

const QUORUM_PERCENT = 60; // platform default approval quorum

// Category used by the fixtures (0 = Medical) and the fund-size tier of FUNDING_TARGET.
// FUNDING_TARGET (100k) sits in the Large tier (2). The fixture pins this cell's withdraw
// policy to the classic 5/10/20 so the existing amount-based tests read unchanged; the
// default matrix + overrides are exercised by their own dedicated tests.
const CATEGORY = 0;
const TIER = 2;
const WITHDRAW_MIN_PCT = 5;
const WITHDRAW_FIRST_MAX_PCT = 10;
const WITHDRAW_MAX_PCT = 20;

const CID = () => [ethers.toUtf8Bytes("QmTestProposalCID")];

/* -------------------------------------------------------------------------- */
/*                                  Fixtures                                   */
/* -------------------------------------------------------------------------- */

/**
 * Deploy MockUSDT + CrowdFundingPlatform and mint/approve USDT for test accounts.
 */
async function deployFixture() {
  const [owner, creator, donor1, donor2, donor3, outsider] =
    await ethers.getSigners();

  const MockUSDT = await ethers.getContractFactory("MockUSDT");
  const usdt = await MockUSDT.deploy();

  const Platform = await ethers.getContractFactory("CrowdFundingPlatform");
  const platform = await Platform.connect(owner).deploy(
    await usdt.getAddress(),
    QUORUM_PERCENT
  );

  const platformAddr = await platform.getAddress();

  for (const acc of [creator, donor1, donor2, donor3]) {
    await usdt.mint(acc.address, MINT_AMOUNT);
  }

  // Creator approves the platform to pull the upfront deposit fee.
  await usdt.connect(creator).approve(platformAddr, MINT_AMOUNT);

  // Pin the fixture's (category, tier) cell to the classic 5/10/20 so amount-based tests are stable.
  await platform
    .connect(owner)
    .setWithdrawPolicy(CATEGORY, TIER, WITHDRAW_MIN_PCT, WITHDRAW_FIRST_MAX_PCT, WITHDRAW_MAX_PCT);

  return { usdt, platform, owner, creator, donor1, donor2, donor3, outsider };
}

/**
 * Extends deployFixture: publishes one campaign and wires donor approvals.
 */
async function publishedCampaignFixture() {
  const base = await deployFixture();
  const { usdt, platform, creator, donor1, donor2, donor3 } = base;

  const endAt = (await time.latest()) + THIRTY_DAYS;

  const tx = await platform
    .connect(creator)
    .publishCampaign(FUNDING_TARGET, endAt, CATEGORY);
  await tx.wait();

  const cloneAddr = await platform.campaignList(0);
  const campaign = await ethers.getContractAt("Campaign", cloneAddr);

  // Donors approve the clone so they can donate.
  for (const d of [donor1, donor2, donor3]) {
    await usdt.connect(d).approve(cloneAddr, MINT_AMOUNT);
  }

  return { ...base, campaign, cloneAddr, endAt, fundingTarget: FUNDING_TARGET };
}

/**
 * Extends publishedCampaignFixture: funds the campaign to target (state = ACTIVE).
 */
async function activeCampaignFixture() {
  const ctx = await publishedCampaignFixture();
  const { campaign, donor1, donor2 } = ctx;

  await campaign.connect(donor1).donate(DONOR1_AMOUNT);
  await campaign.connect(donor2).donate(DONOR2_AMOUNT);

  return ctx;
}

/**
 * Extends activeCampaignFixture: creates a first proposal (10% of funded).
 */
async function activeWithProposalFixture() {
  const ctx = await activeCampaignFixture();
  const { campaign, creator } = ctx;

  const proposalAmount = USDT(10_000); // 10% of 100k = first-proposal max
  const proposalEndAt = (await time.latest()) + ONE_DAY + 100;

  await campaign
    .connect(creator)
    .createProposal(CID(), proposalAmount, proposalEndAt);

  return { ...ctx, proposalAmount, proposalEndAt };
}

module.exports = {
  USDT,
  FUNDING_TARGET,
  CREATOR_FEE,
  MINT_AMOUNT,
  ONE_DAY,
  THIRTY_DAYS,
  DONOR1_AMOUNT,
  DONOR2_AMOUNT,
  CID,
  QUORUM_PERCENT,
  CATEGORY,
  TIER,
  deployFixture,
  publishedCampaignFixture,
  activeCampaignFixture,
  activeWithProposalFixture,
};
