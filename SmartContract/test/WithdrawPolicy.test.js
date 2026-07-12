const { expect } = require("chai");
const { ethers } = require("hardhat");
const {
  loadFixture,
  time,
} = require("@nomicfoundation/hardhat-toolbox/network-helpers");
const { anyValue: anyAddr } = require("@nomicfoundation/hardhat-chai-matchers/withArgs");
const {
  deployFixture,
  USDT,
  THIRTY_DAYS,
  ONE_DAY,
  MINT_AMOUNT,
  CID,
} = require("./helpers/fixtures");

// Category ordinals (mirror Campaign category enum).
const Cat = {
  Medical: 0,
  Education: 1,
  DisasterRelief: 2,
  Infrastructure: 3,
  Hardship: 4,
};
const Tier = { Small: 0, Medium: 1, Large: 2 };

// Publish a campaign with a specific category + target (no override → default policy) and wire donor
// approvals so it can be funded to ACTIVE by donor1 alone.
async function publishWith(base, category, target) {
  const { usdt, platform, creator, donor1 } = base;
  const endAt = (await time.latest()) + THIRTY_DAYS;
  await platform.connect(creator).publishCampaign(target, endAt, category);
  const count = await platform.getCampaignCount();
  const cloneAddr = await platform.campaignList(count - 1n);
  const campaign = await ethers.getContractAt("Campaign", cloneAddr);
  await usdt.connect(donor1).approve(cloneAddr, MINT_AMOUNT);
  return { campaign, cloneAddr, endAt };
}

describe("Withdraw policy (category × fund size)", function () {
  describe("tierFor()", function () {
    it("maps funding target to Small / Medium / Large", async function () {
      const { platform } = await loadFixture(deployFixture);
      expect(await platform.tierFor(USDT(9_999))).to.equal(BigInt(Tier.Small));
      expect(await platform.tierFor(USDT(10_000))).to.equal(BigInt(Tier.Medium));
      expect(await platform.tierFor(USDT(99_999))).to.equal(BigInt(Tier.Medium));
      expect(await platform.tierFor(USDT(100_000))).to.equal(BigInt(Tier.Large));
    });
  });

  describe("default policy matrix", function () {
    it("returns the approved defaults per cell", async function () {
      const { platform } = await loadFixture(deployFixture);
      const check = async (cat, tier, min, first, max) => {
        const [m, f, x] = await platform.getWithdrawPolicy(cat, tier);
        expect([m, f, x]).to.deep.equal([BigInt(min), BigInt(first), BigInt(max)]);
      };
      // Urgent categories front-load (first > subsequent); infra/education back-load.
      await check(Cat.DisasterRelief, Tier.Small, 5, 50, 40);
      await check(Cat.Medical, Tier.Small, 5, 40, 35);
      await check(Cat.Hardship, Tier.Medium, 3, 25, 25);
      await check(Cat.Education, Tier.Medium, 3, 20, 25);
      await check(Cat.Infrastructure, Tier.Large, 2, 10, 15);
      await check(Cat.Hardship, Tier.Large, 2, 20, 15);
    });

    it("reverts getWithdrawPolicy for an out-of-range category/tier", async function () {
      const { platform } = await loadFixture(deployFixture);
      await expect(platform.getWithdrawPolicy(5, 0)).to.be.revertedWithCustomError(platform, "InvalidCategory");
      await expect(platform.getWithdrawPolicy(0, 3)).to.be.revertedWithCustomError(platform, "InvalidCategory");
    });
  });

  describe("publishCampaign() policy injection", function () {
    it("locks the resolved default policy into the clone and emits the category", async function () {
      const base = await loadFixture(deployFixture);
      const target = USDT(1_000); // Small tier
      const endAt = (await time.latest()) + THIRTY_DAYS;

      await expect(base.platform.connect(base.creator).publishCampaign(target, endAt, Cat.DisasterRelief))
        .to.emit(base.platform, "CampaignPublished")
        .withArgs(anyAddr, base.creator.address, target, Cat.DisasterRelief);

      const cloneAddr = await base.platform.campaignList(0);
      const campaign = await ethers.getContractAt("Campaign", cloneAddr);
      // DisasterRelief × Small → min 5 / first 50 / max 40.
      expect(await campaign.minWithdrawPct()).to.equal(5n);
      expect(await campaign.firstMaxWithdrawPct()).to.equal(50n);
      expect(await campaign.maxWithdrawPct()).to.equal(40n);
    });

    it("reverts on an invalid category", async function () {
      const base = await loadFixture(deployFixture);
      const endAt = (await time.latest()) + THIRTY_DAYS;
      await expect(
        base.platform.connect(base.creator).publishCampaign(USDT(1_000), endAt, 5)
      ).to.be.revertedWithCustomError(base.platform, "InvalidCategory");
    });
  });

  describe("createProposal() honours the injected bounds", function () {
    it("a Small disaster fund allows a 50% first tranche but rejects 51%", async function () {
      const base = await loadFixture(deployFixture);
      const { campaign } = await publishWith(base, Cat.DisasterRelief, USDT(1_000));
      await campaign.connect(base.donor1).donate(USDT(1_000)); // → ACTIVE, fundedAmount = 1000
      const endAt = (await time.latest()) + ONE_DAY + 100;

      // 50% = 500 is allowed (front-loaded emergency relief).
      await expect(campaign.connect(base.creator).createProposal(CID(), USDT(500), endAt))
        .to.emit(campaign, "NewProposalCreated");
    });

    it("rejects a first tranche above the category's first-max", async function () {
      const base = await loadFixture(deployFixture);
      const { campaign } = await publishWith(base, Cat.DisasterRelief, USDT(1_000));
      await campaign.connect(base.donor1).donate(USDT(1_000));
      const endAt = (await time.latest()) + ONE_DAY + 100;

      await expect(
        campaign.connect(base.creator).createProposal(CID(), USDT(510), endAt) // 51% > 50%
      ).to.be.revertedWithCustomError(campaign, "WithdrawAmountOutOfRange");
    });

    it("rejects a tranche below the tier's min floor", async function () {
      const base = await loadFixture(deployFixture);
      const { campaign } = await publishWith(base, Cat.DisasterRelief, USDT(1_000));
      await campaign.connect(base.donor1).donate(USDT(1_000));
      const endAt = (await time.latest()) + ONE_DAY + 100;

      await expect(
        campaign.connect(base.creator).createProposal(CID(), USDT(40), endAt) // 4% < 5%
      ).to.be.revertedWithCustomError(campaign, "WithdrawAmountOutOfRange");
    });
  });

  describe("setWithdrawPolicy() owner override", function () {
    it("overrides a cell, emits, and applies to campaigns published after", async function () {
      const base = await loadFixture(deployFixture);
      await expect(base.platform.connect(base.owner).setWithdrawPolicy(Cat.Infrastructure, Tier.Small, 8, 18, 22))
        .to.emit(base.platform, "WithdrawPolicySet")
        .withArgs(Cat.Infrastructure, Tier.Small, 8, 18, 22);

      const [m, f, x] = await base.platform.getWithdrawPolicy(Cat.Infrastructure, Tier.Small);
      expect([m, f, x]).to.deep.equal([8n, 18n, 22n]);

      const { campaign } = await publishWith(base, Cat.Infrastructure, USDT(1_000));
      expect(await campaign.minWithdrawPct()).to.equal(8n);
      expect(await campaign.firstMaxWithdrawPct()).to.equal(18n);
      expect(await campaign.maxWithdrawPct()).to.equal(22n);
    });

    it("does not affect clones published before the override", async function () {
      const base = await loadFixture(deployFixture);
      const { campaign } = await publishWith(base, Cat.Infrastructure, USDT(1_000)); // default 5/15/25
      await base.platform.connect(base.owner).setWithdrawPolicy(Cat.Infrastructure, Tier.Small, 8, 18, 22);
      // The already-published clone keeps its locked-in default.
      expect(await campaign.minWithdrawPct()).to.equal(5n);
      expect(await campaign.firstMaxWithdrawPct()).to.equal(15n);
      expect(await campaign.maxWithdrawPct()).to.equal(25n);
    });

    it("rejects a non-owner", async function () {
      const base = await loadFixture(deployFixture);
      await expect(
        base.platform.connect(base.creator).setWithdrawPolicy(0, 0, 5, 10, 20)
      ).to.be.revertedWithCustomError(base.platform, "OwnableUnauthorizedAccount");
    });

    it("rejects an invalid category or tier", async function () {
      const base = await loadFixture(deployFixture);
      await expect(base.platform.connect(base.owner).setWithdrawPolicy(5, 0, 5, 10, 20))
        .to.be.revertedWithCustomError(base.platform, "InvalidCategory");
      await expect(base.platform.connect(base.owner).setWithdrawPolicy(0, 3, 5, 10, 20))
        .to.be.revertedWithCustomError(base.platform, "InvalidCategory");
    });

    it("rejects nonsensical percentages", async function () {
      const base = await loadFixture(deployFixture);
      const bad = [
        [0, 10, 20], // zero min
        [30, 20, 20], // min > first
        [30, 40, 20], // min > max
        [5, 101, 20], // first > 100
        [5, 10, 101], // max > 100
      ];
      for (const [m, f, x] of bad) {
        await expect(base.platform.connect(base.owner).setWithdrawPolicy(0, 0, m, f, x))
          .to.be.revertedWithCustomError(base.platform, "InvalidPolicy");
      }
    });
  });
});
