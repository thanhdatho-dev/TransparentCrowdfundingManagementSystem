---
name: campaign-web3-build-progress
description: Progress + decisions for the Web3 crowdfunding backend build (deliverables 1-7)
metadata:
  type: project
---

Building the crowdfunding Web API (indexed cache + tx-builder + web2 moderation layer) on the existing Clean Architecture + CQRS repo ([[architecture-conventions]]). Branch `feature/Campaign-CRUD-methods`.

**Deviations from the prompt spec (deliberate, confirmed by repo reality):**
- Target is **.NET 10** (repo), not .NET 8 as the brief said.
- Used the existing **CQRS/MediatR slices**, not the brief's "Application (services/DTOs)" wording — per the architecture commitment.
- Controllers keep the existing `api/[controller]` route prefix (brief omits `/api`). Routing is case-insensitive so `/api/campaigns` serves the spec's `/campaigns`.
- prepare-donate takes donor in the request body for now; switches to the authenticated wallet claim once SIWE [wallet] policy (deliverable 5) lands. JWT currently carries userId/email/roles but NOT wallet.
- Nethereum pinned to 4.29.0 (Web3 + Signer + Contracts). Benign NU1608 warning: Nethereum.JsonRpc.Client wants Logging.Abstractions <10 but 10.0.7 resolves; build/runtime fine.

**DONE (deliverables 1-3 + 3 endpoints), build green, migration `AddCampaignAndIndexerModel` created (not yet applied to DB):**
- Domain: enums (CampaignState/ProposalState/CampaignWeb2Status/CampaignModerationStatus/CampaignCategory/Report/Appeal/TransactionStatus); rich `Campaign` aggregate (web2 lifecycle + chain mirror + `EffectiveState` for lazy transitions); entities CampaignImage, Donation, Proposal, Vote, Report, Appeal, IndexedTransaction, IndexerProgress; `ICampaignRepository` + `CampaignListFilter`; `OnChainConstants`.
- Amounts: `BigInteger` in code → `DECIMAL(38,0)` via `BigIntegerToDecimalConverter` applied globally in `ConfigureConventions`.
- EF: 9 configs applied EXPLICITLY in OnModelCreating (NOT ApplyConfigurationsFromAssembly — Domain `User` is intentionally non-EF, maps to AspNetUsers). Migration adds 9 tables, Identity tables untouched.
- Nethereum: `Web3Options` (config section "Web3" in appsettings, addresses filled, RpcUrl placeholder), typed function messages (Erc20/Campaign/Platform), `ChainQueryService` (state/allowance/balance reads), `TransactionBuilder` (CreateCallInput → {to,data,value,chainId}), `OwnerTransactionService` (owner-signed suspend/pause/unpause, lazy key).
- Endpoints: `GET /api/campaigns`, `GET /api/campaigns/{address}`, `POST /api/campaigns/{address}/prepare-donate`.

**DONE (deliverable 4 — indexer), build green:**
- Hand-rolled polling indexer (NOT Nethereum.BlockchainProcessing — BACKEND_INTEGRATION.md endorses roll-your-own queryFilter). Files under Infrastructure/Blockchain/Indexing/.
- `IndexerBackgroundService` (HostedService): 15s poll, confirmation lag via Web3Options.ConfirmationBlocks, MaxBlocksPerCycle=2000, fresh DI scope+DbContext per cycle, retries window on failure (progress only advanced on success). Disabled if RpcUrl unset/placeholder.
- `IndexerProgressStore`: SQL block-progress, key "crowdfunding-main".
- `CampaignEventIndexer`: tails CampaignPublished (platform), Donated/CampaignStateChange/NewProposalCreated/ProposalStateChange/ProposalExecuted/Voted (campaign). Resolves campaign by emitting log.Address; idempotent via unique indexes; vote weight = voter's summed donations; block timestamps cached.
- Campaign got incremental methods: IndexPublished/IndexDonation/IndexStateChange/IndexProposalCreated/IndexSpending. Proposal got SetAmount.

**Important runtime caveats:**
- Set `Web3:StartBlock` to the PLATFORM DEPLOYMENT block — StartBlock=0 means scanning Sepolia from genesis (huge). 
- Indexer only updates LINKED campaigns (OnChainAddress set via POST /campaigns/link, deliverable 7); events for unlinked clones are skipped.
- Proposal amount/ipfsCID aren't in events → currently 0/"[]", enrich via getProposals() read (TODO in code).
- No-address GetEvent<T>() matches the event signature across all contracts; foreign logs are skipped because campaign resolves by address.

**DONE (deliverable 5 — SIWE auth + policies), build green, 72 tests pass:**
- Decisions (user-approved): SIWE auto-provisions **wallet-only** USER accounts (User.Email made optional via `RegisterWithWallet`; no migration needed since Domain User maps to AspNetUsers where email is already nullable). Old wallet-sig **Login was REPLACED** by SIWE (Login command/handler/validator/tests + LoginRequest deleted; AuthControllerTests updated).
- SIWE: `Nethereum.Siwe` pkg; `ISiweMessageValidator`/`SiweMessageValidator` (parse EIP-4361 + recover sig via IWalletSignatureVerifier). Endpoints `POST /api/auth/nonce` (random nonce in Redis, 10min TTL) + `POST /api/auth/verify` (validates sig+nonce+expiry, consumes nonce, finds-or-provisions user, issues JWT, sets refresh cookie).
- JWT now carries `wallet`, `wallet_verified`, `email_verified` claims (TokenService). TokenService/mappers/UserProfileDto handle null email.
- Authorization policies in API DI: `wallet`/`email` (claim assertions), `admin`/`creator` (roles; creator ownership still checked per-resource in handlers), `donor` (resource-based `DonorAuthorizationHandler` reads route {address}+wallet claim → on-chain `isDonor`). Added `IChainQueryService.IsDonorAsync` + IsDonorFunction.
- Fixed latent bug: added `app.UseAuthentication()` to Program.cs (was missing).
- prepare-donate now `[Authorize(Policy=wallet)]` and derives donor from the wallet claim (PrepareDonateRequest no longer takes donor).

**Auth caveat to revisit:** the email OTP flow (ConfirmEmailCommandHandler) still CREATES a user via User.Register; for a wallet-first user adding email later it should UPDATE the existing account (User.ConfirmEmailAddress added but not yet wired into ConfirmEmail). Reconcile when building the CREATOR email-upgrade endpoints (/auth/email/request, /auth/email/confirm).

**DONE (deliverable 6 — SignalR realtime + auto-suspend worker), build green, 72 tests pass, adversarially reviewed:**
- SignalR `CampaignHub` (/hubs/campaigns), group-per-campaign subscribe/unsubscribe (address validated). Indexer pushes via `IRealtimeNotifier` (Application abstraction; `CampaignRealtimeNotifier` impl in API over IHubContext, swallows transport errors). Emits FundingUpdated/VoteUpdated/StateUpdated incl. proposal state-change + executed; payloads carry absolute snapshots (amounts as strings, SpentAmount, effective state).
- `AutoSuspendBackgroundService` (Infrastructure/Blockchain/Workers): scans UNDER_APPEAL past AppealDeadline, no SUBMITTED in-window appeal, not already SUSPENDED on-chain → owner-signs suspendCampaign. `Campaign.SuspensionRequestedAt` gate + migration `AddCampaignSuspensionRequestedAt`.
- Shared singleton `Web3` registered (injected into the scoped indexer) — no per-cycle HttpClient churn.

**Adversarial review workflow (5 dimensions × 2-lens verify, 43 agents) → 8 fixes applied:**
1. OwnerTransactionService now checks `receipt.Status` and throws on revert (status-0 receipts were treated as success). Also forwards `ct` via CancellationTokenSource to the receipt wait.
2. Auto-suspend marker persisted per-campaign with `CancellationToken.None` immediately after each suspend (was a single post-loop SaveChanges → crash/shutdown lost the gate → duplicate owner-signed suspend).
3. Candidate query gained `ChainState != SUSPENDED` re-fire guard.
4. Appeal-skip scoped to `Status==SUBMITTED` AND `CreatedAt <= AppealDeadline` (was: any appeal row blocked suspend forever).
5. Proposal state-change + executed handlers now emit realtime (were silent → stale proposal/spend on clients).
6. StateUpdated emit gated on actual change (no duplicate on window retry); CampaignStateUpdate carries FundingTarget/ProgressPercent; CampaignFundingUpdate carries SpentAmount.
7. Singleton Web3 (see above).
8. Hub Subscribe validates the campaign address.

**Reported, NOT auto-fixed (deliberate):** secrets (OwnerPrivateKey/JWT key/Gmail pw) live in gitignored appsettings.json — fine for local dev, but ROTATE + move to user-secrets/env before prod. Global `AllowAnyOrigin` CORS — fine for dev (endpoints are bearer-protected), tighten to a frontend allowlist for prod.

**DELIVERABLE 7 COMPLETE (2026-06-09). Build GREEN (0 errors), 72 tests pass (33 Domain / 32 Application / 7 Api), all migrations applied to DB, API live-smoke-tested on :5080 (categories 200, campaigns 200, auth gates 401, nested address routes 404, users-stats 200, bad-address 400 — no route ambiguity between the two api/campaigns controllers).** Full endpoint surface delivered — see below. No adversarial review workflow was run (per user). The whole USER/CREATOR/ADMIN surface from API_SPEC.md is now implemented, enough to build the frontend against.

Deliverable-7 surface (CQRS slices + controllers, all under api/):
- **CampaignsController** [api/campaigns]: GET ""(list), GET {address}, GET {address}/donations(+/{id:guid}), GET {address}/allowance/{donor}?amount=, POST {address}/prepare-donate [wallet], POST {address}/prepare-withdraw [wallet], POST {address}/reports [donor]+GET {address}/reports/mine [wallet], GET {address}/proposals/current, GET {address}/proposals/{id:long}/voters, POST {address}/proposals/{id:long}/prepare-vote [donor], POST {address}/proposals/prepare|prepare-execute [wallet+owns], POST {address}/prepare-sync|prepare-creator-fee [wallet], POST {address}/appeals [wallet+owns].
- **CampaignManagementController** [api/campaigns, draft-id-keyed]: POST draft, PATCH draft/{id}, POST draft/{id}/submit [wallet+email], GET mine, GET mine/appeals, GET draft/{id}/publish-allowance, POST draft/{id}/prepare-publish, POST link. (Literal segments like `mine`/`link`/`draft` coexist with {address} — literal precedence verified live.)
- **CategoriesController** GET /api/categories. **UsersController** [api/users]: GET {address}(+/donations|/campaigns|/votes), PATCH me [wallet]. **MediaController** POST /api/media/upload [auth] (IFormFile, 10MB, image/pdf). **TransactionsController** POST /api/transactions/track [auth], GET /api/transactions/{hash}. **AdminController** [api/admin, all [admin]]: GET campaigns/pending, GET campaigns/{id}, POST campaigns/{id}/approve|reject, GET reports(+/{id}), POST campaigns/{address}/open-appeal|ban|unban|suspend, GET appeals.

Decisions/notes this round:
- No FindByWalletAsync exists — users are looked up by wallet via `IUserRepository.FindByNameAsync(wallet)` (UserName == normalized lowercase wallet); Identity's normalizer makes it case-insensitive. Used for email reconcile + UsersController + PATCH me.
- Admin suspend OWNER-SIGNS via IOwnerTransactionService and returns {txHash} (route `suspend`, not spec's `prepare-suspend`) — marks SuspensionRequestedAt first for worker idempotency.
- prepare-* commands all resolve campaign by address, require OnChainAddress set, enforce creator ownership in-handler where applicable. prepare-create-proposal validates 5–20%-of-target in handler + ≥24h window in validator; CIDs string[]→UTF8 bytes.
- Email reconcile FIXED: ConfirmEmailCommandHandler now finds the wallet-first user and ConfirmEmailAddress+Users.UpdateAsync (create only as fallback).
- ModerationRepository: ListReports/GetReportById/ListAppeals(+ByCreator) now `.Include(Campaign)` so Report/AppealDto carry CampaignAddress + AppealDeadline.
- Media: API/Services/LocalMediaStorage (dev stub → wwwroot/uploads, returns /uploads/{guid}{ext}); app.UseStaticFiles() added; IMediaStorage registered in API DI. PROD TODO: swap for CDN/IPFS impl.
- CORS now config-driven: if `Cors:AllowedOrigins` set → WithOrigins+AllowCredentials (needed for the HttpOnly refresh cookie to flow to the SPA); else AllowAnyOrigin dev fallback. Add the SPA origin to appsettings `Cors:AllowedOrigins` for cookie-based refresh.
- Migration `AddUserProfileFields` (AspNetUsers FirstName/LastName/AvatarUrl/Bio) created + APPLIED. All 3 pending campaign migrations also applied — DB is current.

**TESTS for deliverable 7 added (2026-06-09): 72 → 227 pass (Domain 33→64, Application 32→131, Api 7→32).** Conventions: xUnit + FluentAssertions + Moq + FluentValidation.TestHelper. Added `Application.Tests/TestHelpers/CampaignBuilder.cs` (Draft/Verified/Published fixtures; sets `.Id`). Domain: `CampaignTests` (full lifecycle + UpdateDraft/ReplaceImages/moderation/auto-suspend/EffectiveState) + UserTests additions (RegisterWithWallet/ConfirmEmailAddress/UpdateProfile). Application: handler+validator tests for every new slice (creation, discovery, users, admin, engagement prepares, transactions) + ConfirmEmail wallet-first UPDATE path. Api: controller tests for all 7 new/extended controllers (auth-claim Unauthorized paths, delegation, Media file validation). **Moq gotcha recorded**: handlers that call an un-stubbed `IUnitOfWork` child repo (e.g. `Campaigns.AddAsync`, `Moderation.AddReportAsync`) NRE because the child property returns null by default — set `new Mock<IUnitOfWork> { DefaultValue = DefaultValue.Mock }` (used in CreateDraft/FileReport tests) OR stub a member on that child. Moq DOES auto-complete Task/Task<int> returns once the child exists, so SaveChangesAsync needs no setup.

**MANUAL TESTING ENABLED + BUG FIXED (2026-06-09).** Added a Development-only token minter `POST /api/dev/token` (`API/Controllers/DevController.cs` + `DevTokenRequest`): mints a JWT with arbitrary wallet + roles (e.g. ["Admin"]) + verified flags, 12h default, bypassing SIWE so [wallet]/[email]/[admin] endpoints are testable from Scalar/curl. Returns 404 outside Development. [donor]-gated endpoints still need a real on-chain donor wallet (resource handler reads isDonor). `API.http` updated with a runnable mint→use flow. Run: `dotnet run --project API/API.csproj` → http://localhost:5038, Scalar at /scalar/v1. Needs SQL (migrated) + Redis :6379 (auth only).
**Real bug found via manual test + fixed:** `Campaign` insert failed with `Cannot insert NULL into LastModifiedBy` — a fresh `CreateDraft` never stamps a modifier, but EF inferred the non-nullable `string` as NOT NULL. Fixed by making `AuditableBaseEntity.LastModifiedBy` `string?` (mirrors nullable `LastModified`) + `CampaignConfiguration ... .IsRequired(false)` + migration `MakeCampaignLastModifiedByNullable` (created+applied). Regression guard in `CampaignTests` (CreateDraft leaves LastModified/By null; UpdateDraft stamps them). Verified live end-to-end: mint Admin token → create draft → mine → submit → admin approve, all 200. Test total now 229 (Domain 66 / Application 131 / Api 32).

**Indexer 400 fixed (2026-06-09):** `eth_getLogs` was failing every cycle with HTTP 400 `-32600` — Alchemy **FREE tier caps eth_getLogs to a 10-block range**, but the indexer requested 2000 (`MaxBlocksPerCycle`). Added `Web3Options.MaxBlockRange` (default 10) bound from `Web3:MaxBlockRange`; IndexerBackgroundService now caps each cycle/request to `maxRange` instead of the old 2000 const. Verified live: cycles log `Indexed blocks N–N+9` cleanly. Tradeoff: 10 blocks/15s backfills ~5.5k-block gap (StartBlock 11015966 → head ~11021487) in ~2.3h — fine since nothing is linked on-chain yet. **On a paid/PAYG Alchemy plan, raise `Web3:MaxBlockRange` (e.g. 2000) for fast back-fill.** Diagnosis tip: curl the RPC directly with eth_getLogs to see the provider's actual error body (Grep skips appsettings*.json because they're gitignored — use Read).

STILL OPEN (not blocking frontend): indexer proposal amount/ipfsCID enrichment via getProposals(); IndexedTransaction status is only what was tracked (no on-chain receipt reconciliation yet — GET /transactions/{hash} returns PENDING until an indexer/worker updates it); secrets rotation + prod CORS allowlist before deploy.

ORIGINAL in-progress note (now done):

Foundation DONE (built green): ITransactionBuilder extended with BuildPublish/BuildCreateProposal/BuildVote/BuildExecuteProposal/BuildSyncState/BuildWithdraw/BuildWithdrawCreatorFee (+ generic `To<TFunc>` helper) and impl; CampaignFunctions added CreateProposalFunction + WithdrawCreatorFeeFunction. New repos: IDonationRepository/IProposalRepository/IModerationRepository/ITransactionRepository (+impls) and ICampaignRepository extended (GetByIdWithImagesAsync, ListByCreatorAsync, ListPendingAsync, ListedCategoryCountsAsync); all wired into IUnitOfWork + Infrastructure DI; `Paging.Normalize` helper. AppUser + Domain User got FirstName/LastName/AvatarUrl/Bio; UserMappers carry them; UserRepository.UpdateAsync now load-then-update (fixed latent no-Id bug). Domain Campaign got UpdateDraft + ReplaceImages. Shared DTOs: PreparedTxResultDto, AllowanceDto.

Creation slices WRITTEN (need build): Application/Features/Campaigns/{Commands/CreateDraft, UpdateDraft, SubmitDraft, LinkCampaign, PreparePublish; Queries/GetPublishAllowance}. Ownership enforced in handlers (caller wallet == CreatorWalletAddress → else ForbiddenException). prepare-publish computes 5% fee = target*5/100, includes approve(platform) if allowance short.

REMAINING for deliverable 7 (resume here):
1. Creation: GetMyCampaigns query+handler; IMediaStorage (Application) + stub impl (Infrastructure) for POST /media/upload; controller(s).
2. Controllers: CampaignManagementController (api/campaigns: POST draft, PATCH draft/{id}, POST draft/{id}/submit [wallet+email], GET mine, GET draft/{id}/publish-allowance, POST draft/{id}/prepare-publish, POST link) + MediaController. Reads wallet from AuthConstants.WalletClaim; [Authorize(Policy=AuthPolicies.Wallet)]; submit also needs Email policy. NOTE chose [wallet]+ownership over [creator] role (no role-upgrade flow exists).
3. Admin group: AdminController (api/admin, [Authorize(Policy=Admin)]): GET campaigns/pending, GET campaigns/{id}, POST campaigns/{id}/approve, POST campaigns/{id}/reject (+reason), GET reports, GET reports/{id}, POST campaigns/{address}/open-appeal (sets OpenAppealWindow 24h), GET appeals, POST campaigns/{address}/ban, POST campaigns/{address}/unban, POST campaigns/{address}/suspend (owner-signs via IOwnerTransactionService — DEVIATION from spec's "prepare-suspend"; we own-sign). Commands use Campaign.Approve/Reject/OpenAppealWindow/Ban/RestoreModeration.
4. Discovery extras: GET /categories (ListedCategoryCountsAsync → 5 categories+counts); GET /campaigns/{address}/donations(+/{id}); UsersController (api/users): GET {address} (profile + stats via Donations.CountDistinctCampaignsByDonorAsync/TotalDonatedByAsync + Campaigns.ListByCreatorAsync count), GET {address}/donations, GET {address}/campaigns, GET {address}/votes, PATCH me (UpdateProfile → Users.UpdateAsync).
5. Engagement: POST /campaigns/{address}/reports [donor] (Report.Create + campaign.MarkReported), GET reports/mine; GET proposals/current (Proposals.GetCurrentByCampaignAsync + quorum), POST proposals/{id}/prepare-vote [donor] (HasVotedAsync check + BuildVote), GET proposals/{id}/voters; creator prepare: POST proposals/prepare (BuildCreateProposal; CIDs string[]→UTF8 bytes), prepare-execute (BuildExecuteProposal), prepare-sync (BuildSyncState, [auth] any), prepare-creator-fee (BuildWithdrawCreatorFee); donor withdraw: POST /campaigns/{address}/prepare-withdraw (BuildWithdraw); transactions: POST /transactions/track (Transactions.AddAsync IndexedTransaction PENDING), GET /transactions/{hash}; GET /campaigns/{address}/allowance/{donor} (AllowanceDto vs campaign).
6. Email reconcile: ConfirmEmailCommandHandler currently does User.Register+CreateAsync (creates). For wallet-first users it must FIND existing user by wallet and UPDATE (User.ConfirmEmailAddress + Users.UpdateAsync). Rewire it. /auth/email/request = existing email-verify; confirm = existing confirm-email — but should require [auth] and operate on the caller's wallet.
7. DTOs needed: DonationDto, VoteDto, ProposalDto, ReportDto, AppealDto, UserProfileDto already exists (extend with FirstName/LastName/Avatar/Bio + stats or a new UserAccountDto), CategoryCountDto.
8. Migration for AppUser profile columns (FirstName/LastName/AvatarUrl/Bio on AspNetUsers): `dotnet ef migrations add AddUserProfileFields --project Infrastructure --startup-project API`.
9. Build (dotnet build API/API.csproj) + run 3 test projects (Domain.Tests/Application.Tests/Api.Tests, currently 72 pass).

Indexer TODO still open: proposal amount/ipfsCID enrichment via getProposals().
