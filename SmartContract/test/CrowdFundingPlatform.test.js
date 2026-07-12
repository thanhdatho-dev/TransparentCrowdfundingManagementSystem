const { expect } = require("chai");
const { ethers } = require("hardhat");
const {
  loadFixture,
  time,
} = require("@nomicfoundation/hardhat-toolbox/network-helpers");
const {
  deployFixture,
  USDT,
  FUNDING_TARGET,
  CREATOR_FEE,
  THIRTY_DAYS,
  ONE_DAY,
} = require("./helpers/fixtures");

describe("CrowdFundingPlatform", function () {
  describe("deployment", function () {
    it("stores the USDT address and creates a campaign implementation", async function () {
      const { platform, usdt } = await loadFixture(deployFixture);
      expect(await platform.usdt()).to.equal(await usdt.getAddress());
      expect(await platform.campaignImplementation()).to.not.equal(
        ethers.ZeroAddress
      );
    });

    it("reverts when deployed with a zero USDT address", async function () {
      const Platform = await ethers.getContractFactory("CrowdFundingPlatform");
      await expect(
        Platform.deploy(ethers.ZeroAddress, 60)
      ).to.be.revertedWithCustomError(Platform, "InvalidAddress");
    });

    it("reverts when deployed with an out-of-range quorum", async function () {
      const { usdt } = await loadFixture(deployFixture);
      const Platform = await ethers.getContractFactory("CrowdFundingPlatform");
      await expect(
        Platform.deploy(await usdt.getAddress(), 50)
      ).to.be.revertedWithCustomError(Platform, "InvalidQuorum");
      await expect(
        Platform.deploy(await usdt.getAddress(), 76)
      ).to.be.revertedWithCustomError(Platform, "InvalidQuorum");
    });

    it("sets the deployer as owner and records version/quorum", async function () {
      const { platform, owner } = await loadFixture(deployFixture);
      expect(await platform.owner()).to.equal(owner.address);
      expect(await platform.quorumPercent()).to.equal(60n);
      expect(await platform.VERSION()).to.equal("1.0.0");
    });
  });

  describe("publishCampaign", function () {
    it("happy path: deploys clone, deducts 5% fee, records clone, emits event", async function () {
      const { platform, usdt, creator } = await loadFixture(deployFixture);
      const endAt = (await time.latest()) + THIRTY_DAYS;

      const creatorBalBefore = await usdt.balanceOf(creator.address);

      await expect(
        platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, 0)
      ).to.emit(platform, "CampaignPublished");

      const cloneAddr = await platform.campaignList(0);
      expect(cloneAddr).to.not.equal(ethers.ZeroAddress);

      // Fee deducted from creator and forwarded to the clone.
      expect(await usdt.balanceOf(creator.address)).to.equal(
        creatorBalBefore - CREATOR_FEE
      );
      expect(await usdt.balanceOf(cloneAddr)).to.equal(CREATOR_FEE);

      const campaign = await ethers.getContractAt("Campaign", cloneAddr);
      expect(await campaign.creator()).to.equal(creator.address);
      expect(await campaign.creatorFee()).to.equal(CREATOR_FEE);
      expect(await campaign.fundingTarget()).to.equal(FUNDING_TARGET);
      expect(await platform.getCampaignCount()).to.equal(1n);
    });

    it("reverts on zero funding target", async function () {
      const { platform, creator } = await loadFixture(deployFixture);
      const endAt = (await time.latest()) + THIRTY_DAYS;
      await expect(
        platform.connect(creator).publishCampaign(0, endAt, 0)
      ).to.be.revertedWithCustomError(platform, "InvalidFundingTarget");
    });

    it("reverts when funding target is below the 100 USDT minimum", async function () {
      const { platform, creator } = await loadFixture(deployFixture);
      const endAt = (await time.latest()) + THIRTY_DAYS;
      await expect(
        platform.connect(creator).publishCampaign(USDT(99), endAt, 0)
      ).to.be.revertedWithCustomError(platform, "InvalidFundingTarget");
    });

    it("reverts when endAt is less than 24h away", async function () {
      const { platform, creator } = await loadFixture(deployFixture);
      const endAt = (await time.latest()) + ONE_DAY - 10;
      await expect(
        platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, 0)
      ).to.be.revertedWithCustomError(platform, "InvalidEndTime");
    });

    it("reverts when endAt is more than 90 days away", async function () {
      const { platform, creator } = await loadFixture(deployFixture);
      const endAt = (await time.latest()) + 91 * 24 * 60 * 60;
      await expect(
        platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, 0)
      ).to.be.revertedWithCustomError(platform, "InvalidEndTime");
    });

    it("records the clone in the O(1) isCampaign registry", async function () {
      const { platform, creator } = await loadFixture(deployFixture);
      const endAt = (await time.latest()) + THIRTY_DAYS;
      await platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, 0);
      const cloneAddr = await platform.campaignList(0);
      expect(await platform.isCampaign(cloneAddr)).to.equal(true);
      expect(await platform.isCampaign(ethers.ZeroAddress)).to.equal(false);
    });

    it("accepts exactly the 100 USDT minimum target", async function () {
      const { platform, usdt, creator } = await loadFixture(deployFixture);
      await usdt
        .connect(creator)
        .approve(await platform.getAddress(), USDT(1_000_000));
      const endAt = (await time.latest()) + THIRTY_DAYS;
      await expect(platform.connect(creator).publishCampaign(USDT(100), endAt, 0))
        .to.not.be.reverted;
    });
  });

  describe("banCampaign", function () {
    it("only owner can ban", async function () {
      const { platform, creator } = await loadFixture(deployFixture);
      const endAt = (await time.latest()) + THIRTY_DAYS;
      await platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, 0);
      const cloneAddr = await platform.campaignList(0);

      await expect(
        platform.connect(creator).banCampaign(cloneAddr)
      ).to.be.revertedWithCustomError(platform, "OwnableUnauthorizedAccount");
    });

    it("reverts for an unknown campaign address", async function () {
      const { platform, owner } = await loadFixture(deployFixture);
      await expect(
        platform.connect(owner).banCampaign(ethers.ZeroAddress)
      ).to.be.revertedWithCustomError(platform, "CampaignNotFound");
    });

    it("transitions the campaign to BANNED and emits an event", async function () {
      const { platform, owner, creator } = await loadFixture(deployFixture);
      const endAt = (await time.latest()) + THIRTY_DAYS;
      await platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, 0);
      const cloneAddr = await platform.campaignList(0);

      await expect(platform.connect(owner).banCampaign(cloneAddr))
        .to.emit(platform, "CampaignBannedByPlatform")
        .withArgs(cloneAddr, owner.address);

      const campaign = await ethers.getContractAt("Campaign", cloneAddr);
      expect(await campaign.state()).to.equal(3); // BANNED
    });
  });

  describe("getCampaigns pagination", function () {
    async function publishMany(platform, creator, usdt, count) {
      await usdt
        .connect(creator)
        .approve(await platform.getAddress(), USDT(10_000_000));
      const endAt = (await time.latest()) + THIRTY_DAYS;
      for (let i = 0; i < count; i++) {
        await platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, 0);
      }
    }

    it("returns an empty array when there are no campaigns", async function () {
      const { platform } = await loadFixture(deployFixture);
      expect(await platform.getCampaigns(0, 10)).to.deep.equal([]);
      expect(await platform.getCampaignCount()).to.equal(0n);
    });

    it("returns the correct page slice", async function () {
      const { platform, creator, usdt } = await loadFixture(deployFixture);
      await publishMany(platform, creator, usdt, 5);

      const all = await platform.getCampaigns(0, 5);
      expect(all.length).to.equal(5);

      const page = await platform.getCampaigns(1, 2);
      expect(page.length).to.equal(2);
      expect(page[0]).to.equal(all[1]);
      expect(page[1]).to.equal(all[2]);
    });

    it("clamps limit to the array bounds", async function () {
      const { platform, creator, usdt } = await loadFixture(deployFixture);
      await publishMany(platform, creator, usdt, 3);
      const page = await platform.getCampaigns(2, 100);
      expect(page.length).to.equal(1);
    });

    it("returns empty when offset is out of range or limit is zero", async function () {
      const { platform, creator, usdt } = await loadFixture(deployFixture);
      await publishMany(platform, creator, usdt, 3);
      expect((await platform.getCampaigns(5, 10)).length).to.equal(0);
      expect((await platform.getCampaigns(0, 0)).length).to.equal(0);
    });
  });

  describe("pause mechanism", function () {
    it("only owner can pause / unpause", async function () {
      const { platform, creator } = await loadFixture(deployFixture);
      await expect(
        platform.connect(creator).pause()
      ).to.be.revertedWithCustomError(platform, "OwnableUnauthorizedAccount");
    });

    it("blocks new campaign creation while paused and resumes after unpause", async function () {
      const { platform, owner, creator } = await loadFixture(deployFixture);
      const endAt = (await time.latest()) + THIRTY_DAYS;

      await platform.connect(owner).pause();
      await expect(
        platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, 0)
      ).to.be.revertedWithCustomError(platform, "EnforcedPause");

      await platform.connect(owner).unpause();
      await expect(
        platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, 0)
      ).to.emit(platform, "CampaignPublished");
    });
  });
});
