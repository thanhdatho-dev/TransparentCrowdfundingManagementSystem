const { expect } = require("chai");
const { ethers } = require("hardhat");
const {
  loadFixture,
  time,
} = require("@nomicfoundation/hardhat-toolbox/network-helpers");
const {
  deployFixture,
  publishedCampaignFixture,
  activeCampaignFixture,
  activeWithProposalFixture,
  USDT,
  FUNDING_TARGET,
  CREATOR_FEE,
  MINT_AMOUNT,
  DONOR1_AMOUNT,
  DONOR2_AMOUNT,
  ONE_DAY,
  THIRTY_DAYS,
  CID,
  CATEGORY,
} = require("./helpers/fixtures");

// Campaign state enum
const State = {
  FUNDING: 0,
  FAIL: 1,
  ACTIVE: 2,
  BANNED: 3,
  COMPLETED: 4,
  EXPIRED: 5,
};
const SPENDING_PERIOD = 365 * 24 * 60 * 60;
// Proposal state enum
const PState = { VOTING: 0, APPROVED: 1, FAIL: 2, EXECUTED: 3 };

/* ------------------------------- local helpers ----------------------------- */

// Drive a FUNDING campaign to FAIL: small donation, pass deadline, sync.
async function driveToFail(ctx, donateAmount = USDT(50_000)) {
  const { campaign, donor1, endAt } = ctx;
  await campaign.connect(donor1).donate(donateAmount);
  await time.increaseTo(endAt + 1);
  await campaign.syncState();
}

// Execute one passing proposal of `amount`. Assumes ACTIVE state and donor1 quorum.
async function passProposal(ctx, amount) {
  const { campaign, creator, donor1 } = ctx;
  const endAt = (await time.latest()) + ONE_DAY + 100;
  await campaign.connect(creator).createProposal(CID(), amount, endAt);
  await campaign.connect(donor1).castVote(true);
  await time.increaseTo(endAt + 1);
  await campaign.connect(creator).executeProposal();
}

// Spend the full funded amount across max-size proposals → COMPLETED.
async function driveToCompleted(ctx) {
  const amounts = [
    USDT(10_000), // first proposal max 10%
    USDT(20_000),
    USDT(20_000),
    USDT(20_000),
    USDT(20_000),
    USDT(10_000),
  ];
  for (const amt of amounts) {
    await passProposal(ctx, amt);
  }
}

describe("Campaign", function () {
  /* ------------------------------------------------------------------------ */
  /*                              implementation                              */
  /* ------------------------------------------------------------------------ */
  describe("implementation safety", function () {
    it("disables initializers on the implementation contract", async function () {
      const { platform } = await loadFixture(deployFixture);
      const impl = await platform.campaignImplementation();
      const implContract = await ethers.getContractAt("Campaign", impl);
      await expect(
        implContract.initialize(
          ethers.ZeroAddress,
          ethers.ZeroAddress,
          0,
          0,
          0,
          60,
          5,
          10,
          20
        )
      ).to.be.revertedWithCustomError(implContract, "InvalidInitialization");
    });

    it("cannot re-initialize a published clone", async function () {
      const { campaign, usdt, creator } = await loadFixture(
        publishedCampaignFixture
      );
      await expect(
        campaign.initialize(
          await usdt.getAddress(),
          creator.address,
          0,
          FUNDING_TARGET,
          1,
          60,
          5,
          10,
          20
        )
      ).to.be.revertedWithCustomError(campaign, "InvalidInitialization");
    });
  });

  /* ------------------------------------------------------------------------ */
  /*                                  donate                                  */
  /* ------------------------------------------------------------------------ */
  describe("donate()", function () {
    it("happy path: updates funded amount, records, mappings, emits event", async function () {
      const { campaign, donor1 } = await loadFixture(publishedCampaignFixture);
      const amount = USDT(50_000);

      await expect(campaign.connect(donor1).donate(amount))
        .to.emit(campaign, "Donated")
        .withArgs(donor1.address, amount);

      expect(await campaign.fundedAmount()).to.equal(amount);
      expect(await campaign.getDonation(donor1.address)).to.equal(amount);
      expect(await campaign.isDonor(donor1.address)).to.equal(true);
      expect(await campaign.donorCount()).to.equal(1n);
      expect((await campaign.getDonations()).length).to.equal(1);
      expect(await campaign.state()).to.equal(State.FUNDING);
    });

    it("reverts below the 1 USDT minimum", async function () {
      const { campaign, donor1 } = await loadFixture(publishedCampaignFixture);
      await expect(
        campaign.connect(donor1).donate(USDT("0.5"))
      ).to.be.revertedWithCustomError(campaign, "DonateAtLeastOneDollar");
    });

    it("reverts when the creator tries to donate to their own campaign", async function () {
      const { campaign, cloneAddr, usdt, creator } = await loadFixture(
        publishedCampaignFixture
      );
      // Even with funds AND an approval in place, the creator is blocked up front:
      // self-funding is an anti money-laundering / fake-quorum guard.
      await usdt.connect(creator).approve(cloneAddr, MINT_AMOUNT);
      await expect(
        campaign.connect(creator).donate(USDT(50_000))
      ).to.be.revertedWithCustomError(campaign, "CreatorCannotDonate");

      // No state was touched by the rejected donation.
      expect(await campaign.fundedAmount()).to.equal(0n);
      expect(await campaign.isDonor(creator.address)).to.equal(false);
    });

    it("auto-transitions to ACTIVE and snapshots when target reached", async function () {
      const { campaign, cloneAddr, donor1, donor2 } = await loadFixture(
        publishedCampaignFixture
      );
      await campaign.connect(donor1).donate(DONOR1_AMOUNT);

      await expect(campaign.connect(donor2).donate(DONOR2_AMOUNT))
        .to.emit(campaign, "CampaignStateChange")
        .withArgs(cloneAddr, FUNDING_TARGET, State.ACTIVE);

      expect(await campaign.state()).to.equal(State.ACTIVE);
      // snapshot = full balance = donations + creator fee
      expect(await campaign.snapshot()).to.equal(FUNDING_TARGET + CREATOR_FEE);
    });

    it("reverts when campaign is ACTIVE", async function () {
      const { campaign, donor3 } = await loadFixture(activeCampaignFixture);
      await expect(
        campaign.connect(donor3).donate(USDT(10))
      ).to.be.revertedWithCustomError(campaign, "CannotExecuteInCurrentState");
    });

    it("reverts when campaign is FAIL", async function () {
      const ctx = await loadFixture(publishedCampaignFixture);
      await driveToFail(ctx);
      await expect(
        ctx.campaign.connect(ctx.donor2).donate(USDT(10))
      ).to.be.revertedWithCustomError(
        ctx.campaign,
        "CannotExecuteInCurrentState"
      );
    });

    it("reverts when campaign is BANNED", async function () {
      const { campaign, platform, owner, cloneAddr, donor3 } =
        await loadFixture(activeCampaignFixture);
      await platform.connect(owner).banCampaign(cloneAddr);
      await expect(
        campaign.connect(donor3).donate(USDT(10))
      ).to.be.revertedWithCustomError(campaign, "CannotExecuteInCurrentState");
    });

    it("reverts (after auto-FAIL sync) when donating past the deadline without target", async function () {
      const { campaign, donor1, endAt } = await loadFixture(
        publishedCampaignFixture
      );
      await campaign.connect(donor1).donate(USDT(1_000));
      await time.increaseTo(endAt + 1);
      // synced modifier flips to FAIL, then the FUNDING check rejects.
      await expect(
        campaign.connect(donor1).donate(USDT(1_000))
      ).to.be.revertedWithCustomError(campaign, "CannotExecuteInCurrentState");
    });
  });

  /* ------------------------------------------------------------------------ */
  /*                                 withdraw                                 */
  /* ------------------------------------------------------------------------ */
  describe("withdraw()", function () {
    it("FAIL: full refund, donation reset, event emitted", async function () {
      const ctx = await loadFixture(publishedCampaignFixture);
      const { campaign, cloneAddr, usdt, donor1 } = ctx;
      const amount = USDT(50_000);
      await campaign.connect(donor1).donate(amount);
      await time.increaseTo(ctx.endAt + 1);
      await campaign.syncState();

      const before = await usdt.balanceOf(donor1.address);
      await expect(campaign.connect(donor1).withdraw())
        .to.emit(campaign, "Withdrawed")
        .withArgs(cloneAddr, donor1.address, amount);

      expect(await usdt.balanceOf(donor1.address)).to.equal(before + amount);
      expect(await campaign.getDonation(donor1.address)).to.equal(0n);
    });

    it("BANNED: proportional snapshot refund with correct math", async function () {
      const { campaign, platform, owner, cloneAddr, usdt, donor1, donor2 } =
        await loadFixture(activeCampaignFixture);
      await platform.connect(owner).banCampaign(cloneAddr);

      const snapshot = FUNDING_TARGET + CREATOR_FEE; // 105_000 USDT
      const expected1 = (snapshot * DONOR1_AMOUNT) / FUNDING_TARGET; // 60%
      const expected2 = (snapshot * DONOR2_AMOUNT) / FUNDING_TARGET; // 40%

      const b1 = await usdt.balanceOf(donor1.address);
      await campaign.connect(donor1).withdraw();
      expect(await usdt.balanceOf(donor1.address)).to.equal(b1 + expected1);

      const b2 = await usdt.balanceOf(donor2.address);
      await campaign.connect(donor2).withdraw();
      expect(await usdt.balanceOf(donor2.address)).to.equal(b2 + expected2);

      // Entire snapshot balance is distributed to donors.
      expect(expected1 + expected2).to.equal(snapshot);
    });

    it("BANNED while FUNDING: donors reclaim exactly their donations, deposit returns to creator", async function () {
      // An under-funded (still FUNDING) campaign is banned. Donors must get back EXACTLY what they
      // gave — not a share of the creator's deposit — otherwise reporting a funding campaign into a
      // ban becomes a guaranteed profit (a report-to-earn spam vector).
      const ctx = await loadFixture(publishedCampaignFixture);
      const { campaign, platform, owner, cloneAddr, usdt, creator, donor1, donor2 } = ctx;

      const d1 = USDT(30_000);
      const d2 = USDT(20_000);
      await campaign.connect(donor1).donate(d1);
      await campaign.connect(donor2).donate(d2); // 50k < 100k target → stays FUNDING
      expect(await campaign.state()).to.equal(State.FUNDING);

      // Ban while funding → the fee deposit goes back to the creator, not to donors.
      const creatorBefore = await usdt.balanceOf(creator.address);
      await expect(platform.connect(owner).banCampaign(cloneAddr))
        .to.emit(campaign, "CreatorFeeRefunded")
        .withArgs(cloneAddr, creator.address, CREATOR_FEE);
      expect(await usdt.balanceOf(creator.address)).to.equal(creatorBefore + CREATOR_FEE);
      expect(await campaign.creatorFee()).to.equal(0n);

      // Each donor reclaims exactly their donation — no deposit bonus.
      const b1 = await usdt.balanceOf(donor1.address);
      await expect(campaign.connect(donor1).withdraw())
        .to.emit(campaign, "Withdrawed")
        .withArgs(cloneAddr, donor1.address, d1);
      expect(await usdt.balanceOf(donor1.address)).to.equal(b1 + d1);

      const b2 = await usdt.balanceOf(donor2.address);
      await campaign.connect(donor2).withdraw();
      expect(await usdt.balanceOf(donor2.address)).to.equal(b2 + d2);

      // Contract fully drained — donations out to donors, deposit out to creator.
      expect(await usdt.balanceOf(cloneAddr)).to.equal(0n);
    });

    it("reverts for a non-donor", async function () {
      const { campaign, platform, owner, cloneAddr, outsider } =
        await loadFixture(activeCampaignFixture);
      await platform.connect(owner).banCampaign(cloneAddr);
      await expect(
        campaign.connect(outsider).withdraw()
      ).to.be.revertedWithCustomError(campaign, "Unauthorized");
    });

    it("reverts on double withdraw", async function () {
      const ctx = await loadFixture(publishedCampaignFixture);
      const { campaign, donor1 } = ctx;
      await campaign.connect(donor1).donate(USDT(50_000));
      await time.increaseTo(ctx.endAt + 1);
      await campaign.syncState();
      await campaign.connect(donor1).withdraw();
      await expect(
        campaign.connect(donor1).withdraw()
      ).to.be.revertedWithCustomError(campaign, "NothingToWithdraw");
    });

    it("reverts when campaign is not FAIL/BANNED", async function () {
      const { campaign, donor1 } = await loadFixture(activeCampaignFixture);
      await expect(
        campaign.connect(donor1).withdraw()
      ).to.be.revertedWithCustomError(campaign, "CannotExecuteInCurrentState");
    });

    it("reentrancy is blocked by nonReentrant", async function () {
      const [owner, creator, donor1] = await ethers.getSigners();

      const RT = await ethers.getContractFactory("ReentrantUSDT");
      const rt = await RT.deploy();
      const Platform = await ethers.getContractFactory("CrowdFundingPlatform");
      const platform = await Platform.connect(owner).deploy(
        await rt.getAddress(),
        60
      );

      await rt.mint(creator.address, USDT(1_000_000));
      await rt.mint(donor1.address, USDT(1_000_000));
      await rt
        .connect(creator)
        .approve(await platform.getAddress(), USDT(1_000_000));

      const endAt = (await time.latest()) + THIRTY_DAYS;
      await platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, CATEGORY);
      const cloneAddr = await platform.campaignList(0);
      const campaign = await ethers.getContractAt("Campaign", cloneAddr);

      await rt.connect(donor1).approve(cloneAddr, USDT(1_000_000));
      await campaign.connect(donor1).donate(USDT(50_000)); // stays FUNDING
      await time.increaseTo(endAt + 1);
      await campaign.syncState(); // → FAIL

      await rt.setTarget(cloneAddr);
      await rt.setAttack(true);

      await expect(
        campaign.connect(donor1).withdraw()
      ).to.be.revertedWithCustomError(campaign, "ReentrancyGuardReentrantCall");
    });
  });

  /* ------------------------------------------------------------------------ */
  /*                              createProposal                              */
  /* ------------------------------------------------------------------------ */
  describe("createProposal()", function () {
    it("happy path first proposal: enforces 10% cap and creates VOTING proposal", async function () {
      const { campaign, creator } = await loadFixture(activeCampaignFixture);
      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        campaign.connect(creator).createProposal(CID(), USDT(10_000), endAt)
      )
        .to.emit(campaign, "NewProposalCreated")
        .withArgs(0, anyUint(), endAt);

      const p = await campaign.getCurrentProposal();
      expect(p.amount).to.equal(USDT(10_000));
      expect(p.state).to.equal(PState.VOTING);
    });

    it("happy path subsequent proposal: enforces 20% cap", async function () {
      const ctx = await loadFixture(activeWithProposalFixture);
      // resolve the first proposal (pass + execute)
      await ctx.campaign.connect(ctx.donor1).castVote(true);
      await time.increaseTo(ctx.proposalEndAt + 1);
      await ctx.campaign.connect(ctx.creator).executeProposal();

      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        ctx.campaign
          .connect(ctx.creator)
          .createProposal(CID(), USDT(20_000), endAt)
      ).to.emit(ctx.campaign, "NewProposalCreated");
    });

    it("reverts below 5%", async function () {
      const { campaign, creator } = await loadFixture(activeCampaignFixture);
      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        campaign.connect(creator).createProposal(CID(), USDT(4_000), endAt)
      ).to.be.revertedWithCustomError(
        campaign,
        "WithdrawAmountOutOfRange"
      );
    });

    it("reverts above 10% for the first proposal", async function () {
      const { campaign, creator } = await loadFixture(activeCampaignFixture);
      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        campaign.connect(creator).createProposal(CID(), USDT(11_000), endAt)
      ).to.be.revertedWithCustomError(
        campaign,
        "WithdrawAmountOutOfRange"
      );
    });

    it("reverts above 20% for a subsequent proposal", async function () {
      const ctx = await loadFixture(activeWithProposalFixture);
      await ctx.campaign.connect(ctx.donor1).castVote(true);
      await time.increaseTo(ctx.proposalEndAt + 1);
      await ctx.campaign.connect(ctx.creator).executeProposal();

      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        ctx.campaign
          .connect(ctx.creator)
          .createProposal(CID(), USDT(21_000), endAt)
      ).to.be.revertedWithCustomError(
        ctx.campaign,
        "WithdrawAmountOutOfRange"
      );
    });

    it("keeps the first-proposal cap until the first disbursement (a FAILED proposal does not consume it)", async function () {
      const { campaign, creator } = await loadFixture(activeCampaignFixture);

      // First proposal fails: created, no votes, window closes → resolves to FAIL. Nothing disbursed.
      let endAt = (await time.latest()) + ONE_DAY + 100;
      await campaign.connect(creator).createProposal(CID(), USDT(10_000), endAt); // 10% (first cap)
      await time.increaseTo(endAt + 1);

      // spentAmount is still 0 → the next proposal is STILL bound by the 10% first cap, not the 20%
      // subsequent cap. 15% must revert (it would have passed if the failed proposal had consumed the slot).
      endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        campaign.connect(creator).createProposal(CID(), USDT(15_000), endAt)
      ).to.be.revertedWithCustomError(campaign, "WithdrawAmountOutOfRange");

      // 10% is still allowed.
      await expect(
        campaign.connect(creator).createProposal(CID(), USDT(10_000), endAt)
      ).to.emit(campaign, "NewProposalCreated");
    });

    it("switches to the subsequent cap only after a disbursement", async function () {
      const ctx = await loadFixture(activeWithProposalFixture); // first proposal at 10% already created
      await ctx.campaign.connect(ctx.donor1).castVote(true);
      await time.increaseTo(ctx.proposalEndAt + 1);
      await ctx.campaign.connect(ctx.creator).executeProposal(); // spentAmount now > 0

      // Now the 20% subsequent cap applies → a 15% proposal is fine.
      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        ctx.campaign.connect(ctx.creator).createProposal(CID(), USDT(15_000), endAt)
      ).to.emit(ctx.campaign, "NewProposalCreated");
    });

    it("reverts when end time is less than 24h away", async function () {
      const { campaign, creator } = await loadFixture(activeCampaignFixture);
      const endAt = (await time.latest()) + ONE_DAY - 10;
      await expect(
        campaign.connect(creator).createProposal(CID(), USDT(10_000), endAt)
      ).to.be.revertedWithCustomError(
        campaign,
        "ProposalEndTimeMustBe24hSince"
      );
    });

    it("reverts when a VOTING proposal already exists", async function () {
      const { campaign, creator } = await loadFixture(
        activeWithProposalFixture
      );
      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        campaign.connect(creator).createProposal(CID(), USDT(10_000), endAt)
      ).to.be.revertedWithCustomError(campaign, "CurrentProposalStillWorking");
    });

    it("reverts when an APPROVED-but-unexecuted proposal exists", async function () {
      const ctx = await loadFixture(activeWithProposalFixture);
      await ctx.campaign.connect(ctx.donor1).castVote(true);
      await time.increaseTo(ctx.proposalEndAt + 1);
      // do NOT execute; proposal becomes APPROVED on sync inside createProposal

      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        ctx.campaign
          .connect(ctx.creator)
          .createProposal(CID(), USDT(10_000), endAt)
      ).to.be.revertedWithCustomError(
        ctx.campaign,
        "CurrentProposalStillWorking"
      );
    });

    it("reverts when caller is not the creator", async function () {
      const { campaign, donor1 } = await loadFixture(activeCampaignFixture);
      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        campaign.connect(donor1).createProposal(CID(), USDT(10_000), endAt)
      ).to.be.revertedWithCustomError(campaign, "Unauthorized");
    });

    it("reverts when the IPFS CID array is empty", async function () {
      const { campaign, creator } = await loadFixture(activeCampaignFixture);
      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        campaign.connect(creator).createProposal([], USDT(10_000), endAt)
      ).to.be.revertedWithCustomError(campaign, "EmptyProposalCID");
    });
  });

  /* ------------------------------------------------------------------------ */
  /*                                 castVote                                 */
  /* ------------------------------------------------------------------------ */
  describe("castVote()", function () {
    it("for vote increments forVotes by donation amount", async function () {
      const { campaign, donor1 } = await loadFixture(activeWithProposalFixture);
      await expect(campaign.connect(donor1).castVote(true))
        .to.emit(campaign, "Voted")
        .withArgs(0, donor1.address, true);
      const p = await campaign.getCurrentProposal();
      expect(p.forVotes).to.equal(DONOR1_AMOUNT);
    });

    it("against vote increments againstVotes by donation amount", async function () {
      const { campaign, donor2 } = await loadFixture(activeWithProposalFixture);
      await campaign.connect(donor2).castVote(false);
      const p = await campaign.getCurrentProposal();
      expect(p.againstVotes).to.equal(DONOR2_AMOUNT);
    });

    it("reverts when the donor already voted", async function () {
      // Use donor2 (40% < 60% quorum): one vote leaves the proposal in VOTING, so the second
      // vote reaches the AlreadyVoted guard instead of early-resolving the proposal.
      const { campaign, donor2 } = await loadFixture(activeWithProposalFixture);
      await campaign.connect(donor2).castVote(true);
      await expect(
        campaign.connect(donor2).castVote(true)
      ).to.be.revertedWithCustomError(campaign, "AlreadyVoted");
    });

    it("reverts for a non-donor", async function () {
      const { campaign, outsider } = await loadFixture(
        activeWithProposalFixture
      );
      await expect(
        campaign.connect(outsider).castVote(true)
      ).to.be.revertedWithCustomError(campaign, "Unauthorized");
    });

    it("reverts when there are no proposals", async function () {
      const { campaign, donor1 } = await loadFixture(activeCampaignFixture);
      await expect(
        campaign.connect(donor1).castVote(true)
      ).to.be.revertedWithCustomError(campaign, "NoProposalToVote");
    });

    it("reverts when the proposal is not in VOTING state (already executed)", async function () {
      const ctx = await loadFixture(activeWithProposalFixture);
      await ctx.campaign.connect(ctx.donor1).castVote(true);
      await time.increaseTo(ctx.proposalEndAt + 1);
      await ctx.campaign.connect(ctx.creator).executeProposal();
      await expect(
        ctx.campaign.connect(ctx.donor2).castVote(true)
      ).to.be.revertedWithCustomError(ctx.campaign, "NotInRightProposalState");
    });

    it("reverts when voting after the proposal deadline (auto-FAIL)", async function () {
      const ctx = await loadFixture(activeWithProposalFixture);
      await time.increaseTo(ctx.proposalEndAt + 1);
      await expect(
        ctx.campaign.connect(ctx.donor1).castVote(true)
      ).to.be.revertedWithCustomError(ctx.campaign, "NotInRightProposalState");
    });
  });

  /* ------------------------------------------------------------------------ */
  /*                              executeProposal                             */
  /* ------------------------------------------------------------------------ */
  describe("executeProposal()", function () {
    it("APPROVED: transfers USDT, updates spent/snapshot, emits event", async function () {
      const ctx = await loadFixture(activeWithProposalFixture);
      const { campaign, usdt, creator, donor1 } = ctx;
      await campaign.connect(donor1).castVote(true);
      await time.increaseTo(ctx.proposalEndAt + 1);

      const before = await usdt.balanceOf(creator.address);
      await expect(campaign.connect(creator).executeProposal())
        .to.emit(campaign, "ProposalExecuted")
        .withArgs(0, ctx.proposalAmount);

      expect(await usdt.balanceOf(creator.address)).to.equal(
        before + ctx.proposalAmount
      );
      expect(await campaign.spentAmount()).to.equal(ctx.proposalAmount);
      expect(await campaign.snapshot()).to.equal(
        FUNDING_TARGET + CREATOR_FEE - ctx.proposalAmount
      );
    });

    it("reverts when the proposal is not approved", async function () {
      const { campaign, creator } = await loadFixture(
        activeWithProposalFixture
      );
      await expect(
        campaign.connect(creator).executeProposal()
      ).to.be.revertedWithCustomError(campaign, "ProposalNotApproved");
    });

    it("early finalization: executes immediately once forVotes reaches quorum, before the deadline", async function () {
      const ctx = await loadFixture(activeWithProposalFixture);
      const { campaign, creator, donor1 } = ctx;

      // donor1 alone = 60% quorum → APPROVE is locked the instant they vote, since forVotes only
      // ever grows. The creator can execute right away WITHOUT advancing past proposalEndAt.
      await campaign.connect(donor1).castVote(true);

      await expect(campaign.connect(creator).executeProposal())
        .to.emit(campaign, "ProposalStateChange")
        .withArgs(0, PState.APPROVED)
        .and.to.emit(campaign, "ProposalExecuted")
        .withArgs(0, ctx.proposalAmount);

      // Sanity: we never moved time past the voting deadline.
      expect(await time.latest()).to.be.lessThan(Number(ctx.proposalEndAt));
    });

    it("early finalization: fails immediately once a pass is unreachable, freeing a new proposal before the deadline", async function () {
      const ctx = await loadFixture(activeWithProposalFixture);
      const { campaign, creator, donor1 } = ctx;

      // donor1 votes AGAINST with 60% weight. Max reachable forVotes is fundedAmount - againstVotes
      // = 40% < 60% quorum, so the proposal can never pass → FAIL is locked.
      await campaign.connect(donor1).castVote(false);

      // The creator can immediately open a new proposal (the old one resolves to FAIL on sync),
      // without waiting for the old proposal's deadline.
      const newEndAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        campaign.connect(creator).createProposal(CID(), ctx.proposalAmount, newEndAt)
      )
        .to.emit(campaign, "ProposalStateChange")
        .withArgs(0, PState.FAIL)
        .and.to.emit(campaign, "NewProposalCreated");

      const proposals = await campaign.getProposals();
      expect(proposals.length).to.equal(2);
      expect(proposals[0].state).to.equal(PState.FAIL);
      expect(Number(ctx.proposalEndAt)).to.be.greaterThan(await time.latest());
    });

    it("reverts when the proposal was already executed", async function () {
      const ctx = await loadFixture(activeWithProposalFixture);
      await ctx.campaign.connect(ctx.donor1).castVote(true);
      await time.increaseTo(ctx.proposalEndAt + 1);
      await ctx.campaign.connect(ctx.creator).executeProposal();
      await expect(
        ctx.campaign.connect(ctx.creator).executeProposal()
      ).to.be.revertedWithCustomError(ctx.campaign, "ProposalAlreadyExecuted");
    });

    it("reverts when caller is not the creator", async function () {
      const ctx = await loadFixture(activeWithProposalFixture);
      await ctx.campaign.connect(ctx.donor1).castVote(true);
      await time.increaseTo(ctx.proposalEndAt + 1);
      await expect(
        ctx.campaign.connect(ctx.donor1).executeProposal()
      ).to.be.revertedWithCustomError(ctx.campaign, "Unauthorized");
    });

    it("transitions to COMPLETED when funds are fully spent", async function () {
      const ctx = await loadFixture(activeCampaignFixture);
      // spend all but the final tranche first
      await passProposal(ctx, USDT(10_000));
      await passProposal(ctx, USDT(20_000));
      await passProposal(ctx, USDT(20_000));
      await passProposal(ctx, USDT(20_000));
      await passProposal(ctx, USDT(20_000));

      // final tranche → COMPLETED
      const endAt = (await time.latest()) + ONE_DAY + 100;
      await ctx.campaign
        .connect(ctx.creator)
        .createProposal(CID(), USDT(10_000), endAt);
      await ctx.campaign.connect(ctx.donor1).castVote(true);
      await time.increaseTo(endAt + 1);

      await expect(ctx.campaign.connect(ctx.creator).executeProposal())
        .to.emit(ctx.campaign, "CampaignStateChange")
        .withArgs(ctx.cloneAddr, FUNDING_TARGET, State.COMPLETED);

      expect(await ctx.campaign.state()).to.equal(State.COMPLETED);
    });
  });

  /* ------------------------------------------------------------------------ */
  /*                            withdrawCreatorFee                            */
  /* ------------------------------------------------------------------------ */
  describe("withdrawCreatorFee()", function () {
    it("FAIL: refunds the full creator fee and resets it", async function () {
      const ctx = await loadFixture(publishedCampaignFixture);
      const { campaign, cloneAddr, usdt, creator } = ctx;
      await driveToFail(ctx);

      const before = await usdt.balanceOf(creator.address);
      await expect(campaign.connect(creator).withdrawCreatorFee())
        .to.emit(campaign, "CreatorFeeRefunded")
        .withArgs(cloneAddr, creator.address, CREATOR_FEE);

      expect(await usdt.balanceOf(creator.address)).to.equal(
        before + CREATOR_FEE
      );
      expect(await campaign.creatorFee()).to.equal(0n);
    });

    it("COMPLETED: refunds the full creator fee", async function () {
      const ctx = await loadFixture(activeCampaignFixture);
      await driveToCompleted(ctx);
      expect(await ctx.campaign.state()).to.equal(State.COMPLETED);

      const before = await ctx.usdt.balanceOf(ctx.creator.address);
      await ctx.campaign.connect(ctx.creator).withdrawCreatorFee();
      expect(await ctx.usdt.balanceOf(ctx.creator.address)).to.equal(
        before + CREATOR_FEE
      );
    });

    it("reverts in ACTIVE state", async function () {
      const { campaign, creator } = await loadFixture(activeCampaignFixture);
      await expect(
        campaign.connect(creator).withdrawCreatorFee()
      ).to.be.revertedWithCustomError(campaign, "CannotExecuteInCurrentState");
    });

    it("reverts in FUNDING state", async function () {
      const { campaign, creator } = await loadFixture(
        publishedCampaignFixture
      );
      await expect(
        campaign.connect(creator).withdrawCreatorFee()
      ).to.be.revertedWithCustomError(campaign, "CannotExecuteInCurrentState");
    });

    it("reverts in BANNED state", async function () {
      const { campaign, platform, owner, cloneAddr, creator } =
        await loadFixture(activeCampaignFixture);
      await platform.connect(owner).banCampaign(cloneAddr);
      await expect(
        campaign.connect(creator).withdrawCreatorFee()
      ).to.be.revertedWithCustomError(campaign, "CannotExecuteInCurrentState");
    });

    it("reverts on double withdraw", async function () {
      const ctx = await loadFixture(publishedCampaignFixture);
      await driveToFail(ctx);
      await ctx.campaign.connect(ctx.creator).withdrawCreatorFee();
      await expect(
        ctx.campaign.connect(ctx.creator).withdrawCreatorFee()
      ).to.be.revertedWithCustomError(ctx.campaign, "NothingToWithdraw");
    });
  });

  /* ------------------------------------------------------------------------ */
  /*                               syncState                                 */
  /* ------------------------------------------------------------------------ */
  describe("syncState()", function () {
    it("FUNDING → FAIL after deadline without reaching target", async function () {
      const { campaign, cloneAddr, donor1, endAt } = await loadFixture(
        publishedCampaignFixture
      );
      await campaign.connect(donor1).donate(USDT(1_000));
      await time.increaseTo(endAt + 1);
      await expect(campaign.syncState())
        .to.emit(campaign, "CampaignStateChange")
        .withArgs(cloneAddr, USDT(1_000), State.FAIL);
      expect(await campaign.state()).to.equal(State.FAIL);
    });

    it("no change when called before the deadline", async function () {
      const { campaign, donor1 } = await loadFixture(publishedCampaignFixture);
      await campaign.connect(donor1).donate(USDT(1_000));
      await campaign.syncState();
      expect(await campaign.state()).to.equal(State.FUNDING);
    });

    it("is idempotent once ACTIVE (target met before deadline)", async function () {
      const { campaign, endAt } = await loadFixture(activeCampaignFixture);
      await time.increaseTo(endAt + 1);
      await campaign.syncState();
      expect(await campaign.state()).to.equal(State.ACTIVE);
    });
  });

  /* ------------------------------------------------------------------------ */
  /*               expiry: trustless donor exit from ACTIVE                   */
  /* ------------------------------------------------------------------------ */
  describe("expiry (ACTIVE → EXPIRED)", function () {
    it("stays ACTIVE before the spending deadline", async function () {
      const { campaign } = await loadFixture(activeCampaignFixture);
      await time.increase(SPENDING_PERIOD - 1000);
      await campaign.syncState();
      expect(await campaign.state()).to.equal(State.ACTIVE);
    });

    it("auto-transitions to EXPIRED after the spending deadline via syncState", async function () {
      const { campaign, cloneAddr } = await loadFixture(activeCampaignFixture);
      await time.increase(SPENDING_PERIOD + 1);
      await expect(campaign.syncState())
        .to.emit(campaign, "CampaignStateChange")
        .withArgs(cloneAddr, FUNDING_TARGET, State.EXPIRED);
      expect(await campaign.state()).to.equal(State.EXPIRED);
    });

    it("lets donors reclaim remaining funds pro-rata after expiry (no owner needed)", async function () {
      const { campaign, usdt, donor1, donor2 } = await loadFixture(
        activeCampaignFixture
      );
      await time.increase(SPENDING_PERIOD + 1);
      await campaign.syncState();

      const snapshot = FUNDING_TARGET + CREATOR_FEE; // nothing spent
      const expected1 = (snapshot * DONOR1_AMOUNT) / FUNDING_TARGET;
      const expected2 = (snapshot * DONOR2_AMOUNT) / FUNDING_TARGET;

      const b1 = await usdt.balanceOf(donor1.address);
      await campaign.connect(donor1).withdraw();
      expect(await usdt.balanceOf(donor1.address)).to.equal(b1 + expected1);

      const b2 = await usdt.balanceOf(donor2.address);
      await campaign.connect(donor2).withdraw();
      expect(await usdt.balanceOf(donor2.address)).to.equal(b2 + expected2);

      // The creator fee was distributed to donors, not the creator.
      expect(expected1 + expected2).to.equal(snapshot);
    });

    it("expires lazily when a donor calls withdraw past the deadline", async function () {
      const { campaign, donor1 } = await loadFixture(activeCampaignFixture);
      await time.increase(SPENDING_PERIOD + 1);
      // withdraw's `synced` modifier performs the ACTIVE→EXPIRED transition.
      await expect(campaign.connect(donor1).withdraw()).to.emit(
        campaign,
        "Withdrawed"
      );
      expect(await campaign.state()).to.equal(State.EXPIRED);
    });

    it("blocks creator actions and fee withdrawal after expiry (fee forfeited)", async function () {
      const { campaign, creator } = await loadFixture(activeCampaignFixture);
      await time.increase(SPENDING_PERIOD + 1);

      const endAt = (await time.latest()) + ONE_DAY + 100;
      await expect(
        campaign.connect(creator).createProposal(CID(), USDT(10_000), endAt)
      ).to.be.revertedWithCustomError(campaign, "CannotExecuteInCurrentState");
      await expect(
        campaign.connect(creator).withdrawCreatorFee()
      ).to.be.revertedWithCustomError(campaign, "CannotExecuteInCurrentState");
    });
  });

  /* ------------------------------------------------------------------------ */
  /*                                  views                                  */
  /* ------------------------------------------------------------------------ */
  describe("views", function () {
    it("getCampaignInfo returns the full aggregated state", async function () {
      const { campaign, creator } = await loadFixture(activeCampaignFixture);
      const info = await campaign.getCampaignInfo();
      expect(info.creator).to.equal(creator.address);
      expect(info.state).to.equal(State.ACTIVE);
      expect(info.fundingTarget).to.equal(FUNDING_TARGET);
      expect(info.fundedAmount).to.equal(FUNDING_TARGET);
      expect(info.creatorFee).to.equal(CREATOR_FEE);
      expect(info.donorCount).to.equal(2n);
      expect(info.proposalCount).to.equal(0n);
      expect(info.quorumPercent).to.equal(60n);
    });

    it("exposes the version constant", async function () {
      const { campaign } = await loadFixture(activeCampaignFixture);
      expect(await campaign.VERSION()).to.equal("1.0.0");
    });

    it("getCurrentProposal reverts when there are none", async function () {
      const { campaign } = await loadFixture(activeCampaignFixture);
      await expect(
        campaign.getCurrentProposal()
      ).to.be.revertedWithCustomError(campaign, "NoProposalToVote");
    });

    it("votingPower returns the donor share scaled by 1e6", async function () {
      const { campaign, donor1 } = await loadFixture(activeCampaignFixture);
      // 60_000 / 100_000 = 0.6 → 600_000 (scaled by 1e6)
      expect(await campaign.connect(donor1).votingPower()).to.equal(600_000n);
    });

    it("getProposals returns all proposals", async function () {
      const { campaign } = await loadFixture(activeWithProposalFixture);
      const proposals = await campaign.getProposals();
      expect(proposals.length).to.equal(1);
      expect(proposals[0].amount).to.equal(USDT(10_000));
    });
  });

  describe("banned()", function () {
    it("reverts when already banned", async function () {
      const { platform, owner, cloneAddr } = await loadFixture(
        activeCampaignFixture
      );
      await platform.connect(owner).banCampaign(cloneAddr);
      await expect(
        platform.connect(owner).banCampaign(cloneAddr)
      ).to.be.revertedWithCustomError(
        await ethers.getContractAt("Campaign", cloneAddr),
        "CannotExecuteInCurrentState"
      );
    });

    it("reverts when called by a non-factory caller", async function () {
      const { campaign, outsider } = await loadFixture(activeCampaignFixture);
      await expect(
        campaign.connect(outsider).banned()
      ).to.be.revertedWithCustomError(campaign, "Unauthorized");
    });
  });

  /* ------------------------------------------------------------------------ */
  /*                              Full E2E flow                              */
  /* ------------------------------------------------------------------------ */
  describe("End-to-end flow", function () {
    it("deploy → publish → fund → propose/vote/execute (incl. a failed vote) → COMPLETED → fee refund", async function () {
      const ctx = await loadFixture(deployFixture);
      const { usdt, platform, creator, donor1, donor2 } = ctx;

      // publish
      const endAt = (await time.latest()) + THIRTY_DAYS;
      await platform.connect(creator).publishCampaign(FUNDING_TARGET, endAt, CATEGORY);
      const cloneAddr = await platform.campaignList(0);
      const campaign = await ethers.getContractAt("Campaign", cloneAddr);
      await usdt.connect(donor1).approve(cloneAddr, USDT(1_000_000));
      await usdt.connect(donor2).approve(cloneAddr, USDT(1_000_000));

      // fund to target → ACTIVE
      await campaign.connect(donor1).donate(DONOR1_AMOUNT);
      await campaign.connect(donor2).donate(DONOR2_AMOUNT);
      expect(await campaign.state()).to.equal(State.ACTIVE);

      const e2eCtx = { campaign, creator, donor1 };

      // proposal #1: pass + execute (10%)
      await passProposal(e2eCtx, USDT(10_000));
      expect(await campaign.spentAmount()).to.equal(USDT(10_000));

      // proposal #2: fails to reach quorum (donor2 only) → cannot execute
      let pEnd = (await time.latest()) + ONE_DAY + 100;
      await campaign.connect(creator).createProposal(CID(), USDT(20_000), pEnd);
      await campaign.connect(donor2).castVote(true); // 40% < 60% quorum
      await time.increaseTo(pEnd + 1);
      await expect(
        campaign.connect(creator).executeProposal()
      ).to.be.revertedWithCustomError(campaign, "ProposalNotApproved");

      // proposal #3..: spend remaining to completion
      await passProposal(e2eCtx, USDT(20_000)); // 30k
      await passProposal(e2eCtx, USDT(20_000)); // 50k
      await passProposal(e2eCtx, USDT(20_000)); // 70k
      await passProposal(e2eCtx, USDT(20_000)); // 90k
      await passProposal(e2eCtx, USDT(10_000)); // 100k → COMPLETED

      expect(await campaign.state()).to.equal(State.COMPLETED);
      expect(await campaign.spentAmount()).to.equal(FUNDING_TARGET);

      // creator reclaims the fee
      const before = await usdt.balanceOf(creator.address);
      await campaign.connect(creator).withdrawCreatorFee();
      expect(await usdt.balanceOf(creator.address)).to.equal(
        before + CREATOR_FEE
      );

      // campaign fully drained
      expect(await usdt.balanceOf(cloneAddr)).to.equal(0n);
    });
  });
});

// Matches any uint in `withArgs` (for timestamp args we don't pin).
function anyUint() {
  const {
    anyValue,
  } = require("@nomicfoundation/hardhat-chai-matchers/withArgs");
  return anyValue;
}
