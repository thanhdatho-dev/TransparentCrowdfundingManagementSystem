# Frontend integration context (for the backend team)

This is what the **Cairn user-facing client** actually calls and assumes, so you can
verify the backend matches. It complements `FRONTEND_API.md` (the original spec). The
client is donors + creators only; **admin/moderation is a separate app** and not used here.

Stack: Vite + React + wagmi/viem + TanStack Query + SIWE + SignalR. Sepolia, `chainId 11155111`.

---

## 0. Backend responses (authoritative — answers §1 + recent changes)

> Added by the backend team in response to §1. Where an action item is resolved it is marked
> ✅ below and annotated inline. Net new things the client should adopt: the unified **`status`**
> field and the **`GET /api/campaigns/{id}`** any-state detail endpoint.

**0.1 — Email verification message format (answers 1.1) ✅**
The backend does **not** impose a format. It runs EIP-191 `personal_sign` recovery
(`EncodeUTF8AndEcRecover`) on the **exact `message` you POST** and compares the recovered signer
to `walletAddress` **case-insensitively**. So your current plaintext
`"Cairn email verification\nWallet: <walletAddress>\nEmail: <email>"` works as-is — send the same
bytes you signed. Wallet-address **casing no longer matters** anywhere in the email flow (a
confirm-email bug that required lowercased input was fixed; checksummed EIP-55 addresses are fine).

**0.2 — `email_verified` readable without re-login (answers 1.2) ✅**
The `email_verified` JWT claim is derived from the user's persisted `EmailConfirmed`. After
`confirm-email`:
- `GET /api/auth/me` returns `emailConfirmed: true` immediately (read from DB).
- `GET /api/auth/refresh` mints a **new** access token with `email_verified: true`.
Your "refresh-then-me, accept either" approach is correct; no forced re-login needed.

**0.3 — Draft detail by id (answers 1.3) ✅ NEW ENDPOINT**
`GET /api/campaigns/{id}` (GUID) now returns `CampaignDetail` for a campaign in **any** state,
including drafts with no on-chain address. Access rules:
- `PUBLISHED` → public.
- Unpublished (`DRAFT|PENDING|REJECTED|VERIFIED`) → **creator or admin only**; anyone else gets
  **404** (`CAMPAIGN_NOT_FOUND`), not 403, so drafts aren't enumerable. **Send the bearer token**
  on `/creator/draft/:id` so the owner can read their own draft.
- Routing: `{id:guid}` and `{address}` coexist — a GUID hits this endpoint, a `0x…` address hits the
  existing one. (`GET /api/campaigns/{address}` remains published-only.)

**0.4 — Publish → clone address → link (answers 1.4) ✅ EVENT ABI**
The platform/factory emits, on publish:
```solidity
event CampaignPublished(address indexed campaign, address indexed creator, uint256 fundingTarget);
```
Decode the clone from the **first indexed topic** (`campaign`) of the `CampaignPublished` log in the
publish tx receipt — reliable, drop the "first non-factory/USDT emitter" heuristic. `topic0` =
`keccak256("CampaignPublished(address,address,uint256)")`. `POST /api/campaigns/link` still takes
`{ draftId, cloneAddress }` (txHash-derive is not implemented yet — possible future enhancement).

**0.5 — `transactions/track` type values (answers 1.5) ✅**
`type` is a free-form string (validated only as non-empty, ≤40 chars) stored verbatim. All of
`donate|publish|vote|withdraw|execute|sync|creator-fee` are accepted.

**0.6 — Unified `status` field (NEW — recommended for all status UI)**
Both `CampaignSummary` and `CampaignDetail` now include a single **`status`** string that collapses
the two internal axes so you don't have to combine `web2Status` + `state` yourself:
`DRAFT → PENDING → REJECTED → PUBLISHABLE` while web2-only, then once published it mirrors the
effective chain state `FUNDING|ACTIVE|SUSPENDED|COMPLETED|FAIL|EXPIRED`.
**`PUBLISHABLE`** = admin-approved & ready to publish on-chain (internally `web2Status = VERIFIED`).
`web2Status`/`state`/`chainState` are still present for advanced use.

**0.7 — Rate limiting relaxed (NEW)**
The global limiter (10 req/min/user that throttled *all* endpoints) was **removed**. Only the auth
endpoints (`/api/auth/*`) are rate-limited now (4 req / 12s). Your proactive-refresh / 401-retry
loop will no longer hit a global 429 during normal browsing.

---

## 1. Things to confirm / align (action items)

These are the points where the spec was silent or ambiguous and the client had to assume.
Please confirm or tell us the real contract.

### 1.1 ⚠️ Email verification message format
When a creator verifies email, the client asks the wallet to `personal_sign` this **exact
plaintext** and posts it:

```
POST /api/auth/email-verify
{ "email", "walletAddress", "message", "signature" }

message = "Cairn email verification\nWallet: <walletAddress>\nEmail: <email>"
```
Then:
```
POST /api/auth/confirm-email
{ "email", "walletAddress", "otp" }
```
**Confirm:** does the backend recover the signer from this exact `message`, or does it expect a
specific format / its own nonce? If it has a required format, give it to us and we will match.

### 1.2 ⚠️ After email confirm, `email_verified` must become readable without a fresh login
After `confirm-email` succeeds, the client calls `GET /auth/refresh` then `GET /auth/me` and
treats the user as verified if **either** `me.emailConfirmed === true` **or** the new JWT has
`email_verified: true`.
**Confirm:** `GET /auth/me` returns `emailConfirmed: true` immediately after confirmation, and/or
`GET /auth/refresh` issues a token whose `email_verified` claim is `true`. (If neither updates
without a full re-login, tell us and we will force re-login.)

### 1.3 ⚠️ `GET /api/campaigns/{idOrAddress}` must also resolve a DRAFT by its id
The creator draft page (`/creator/draft/:id`) fetches full detail with the **draft GUID**, not an
on-chain address, because drafts have no address yet:
```
GET /api/campaigns/<draftGuid>   ->  CampaignDetail   (web2Status = DRAFT|PENDING|REJECTED|VERIFIED)
```
**Confirm:** the public detail endpoint accepts the campaign **id** (GUID) as well as the on-chain
**address**. If drafts can only be fetched another way (e.g. an `/campaigns/draft/{id}` GET), tell
us and we will switch.

### 1.4 ⚠️ Publish -> clone address -> link
After `prepare-publish` is signed, the client needs the new campaign clone address to call:
```
POST /api/campaigns/link   { "draftId", "cloneAddress" }
```
Today the client reads the publish tx receipt and **guesses** the clone address (first log emitter
that is not the factory or USDT), with a manual paste fallback.
**Confirm / improve:** if the factory emits a `CampaignPublished` event, please share its **ABI /
event signature** so we can decode the address reliably. Even better: if `/campaigns/link` can
derive the clone from the tx hash, let us send `{ draftId, txHash }` instead.

### 1.5 ⚠️ `POST /api/transactions/track` `type` values
The client sends these `type` strings; make sure they are all accepted:
`"donate" | "publish" | "vote" | "withdraw" | "execute" | "sync" | "creator-fee"`.

---

## 2. Auth flow the client implements

1. `POST /api/auth/nonce` (credentials included) -> `{ nonce, issuedAt, expiresAt }`
2. Build EIP-4361 SIWE message (`domain`, `address`, `uri`, `version "1"`, `chainId 11155111`,
   `nonce`, statement `"Sign in to Cairn"`), `personal_sign` it.
3. `POST /api/auth/verify` `{ message, signature }` (credentials included)
   -> `{ userId, accessToken }` **and sets the HttpOnly refresh cookie**.
4. Bearer `accessToken` on every protected call.
5. `GET /api/auth/refresh` (cookie) -> `{ accessToken }`. Client refreshes proactively ~45s before
   the JWT `exp`, and once automatically on any `401`.
6. `GET /api/auth/me` -> `{ id, walletAddress, email?, emailConfirmed, createdAt }`.
7. `DELETE /api/auth/logout`.

**JWT claims the client reads** (for UI gating only; server stays the real guard):
`wallet_verified`, `email_verified`, role/roles (`role`, `roles`, or the MS role URI), `exp`.

**Gating in the UI:** donate/report/vote require a signed-in wallet; **creating a campaign requires
a verified email** (sign-in + email), matching your `[wallet]` + `[email]` guard on draft submit.

---

## 3. Endpoints consumed (besides auth)

All under `/api`. Paging is `?page=&pageSize=` returning `{ items, page, pageSize, total, totalPages }`.

**Discovery (public)**
- `GET /categories`
- `GET /campaigns?status=&category=&page=&pageSize=`
- `GET /campaigns/{idOrAddress}` (see 1.3)
- `GET /campaigns/{address}/donations?page=&pageSize=`
- `GET /campaigns/{address}/proposals/current` (client handles `null` / 200)
- `GET /campaigns/{address}/proposals/{onChainId}/voters`
- `GET /campaigns/{address}/allowance/{donor}?amount=`

**Accounts**
- `GET /users/{address}`, `/users/{address}/donations|campaigns|votes`
- `PATCH /users/me` `{ firstName?, lastName?, avatarUrl?, bio? }`

**Donor actions**
- `POST /campaigns/{address}/prepare-donate` `{ amount }` -> `PrepareDonateResult`
- `POST /campaigns/{address}/prepare-withdraw` -> `PreparedTx`
- `POST /campaigns/{address}/reports` `{ reason }` (donor-gated)
- `GET  /campaigns/{address}/reports/mine`
- `POST /campaigns/{address}/proposals/{onChainId}/prepare-vote` `{ isFor }`

**Creator lifecycle**
- `POST /campaigns/draft`, `PATCH /campaigns/draft/{id}`, `POST /campaigns/draft/{id}/submit`
- `GET  /campaigns/mine`, `GET /campaigns/mine/appeals`
- `GET  /campaigns/draft/{id}/publish-allowance`
- `POST /campaigns/draft/{id}/prepare-publish`
- `POST /campaigns/link` (see 1.4)
- `POST /campaigns/{address}/proposals/prepare` `{ ipfsCids, amount, endAt }`
- `POST /campaigns/{address}/proposals/prepare-execute`
- `POST /campaigns/{address}/prepare-sync`, `prepare-creator-fee`
- `POST /campaigns/{address}/appeals` `{ content }`

**Tx + media**
- `POST /transactions/track` (see 1.5), `GET /transactions/{hash}`
- `POST /media/upload` (multipart field `file`) -> `{ url, cid? }`

**Not used here (separate admin app):** everything under `/admin/*`.

---

## 4. Conventions the client depends on

- **Amounts are 6-decimal USDT base-unit STRINGS** (`"1000000"` = 1 USDT). Never numbers.
- **Prefer the unified `status`** for all lifecycle UI (see 0.6). Enums are strings.
  - `status` (unified): `DRAFT|PENDING|REJECTED|PUBLISHABLE` then `FUNDING|ACTIVE|SUSPENDED|COMPLETED|FAIL|EXPIRED`.
  - `web2Status`: `DRAFT|PENDING|REJECTED|VERIFIED|PUBLISHED` (raw web2 axis; `VERIFIED` surfaces as `PUBLISHABLE` in `status`).
  - `state` (effective on-chain, render this not `chainState`): `FUNDING|ACTIVE|COMPLETED|FAIL|EXPIRED|SUSPENDED`.
  - `moderationStatus`: `NONE|REPORTED|UNDER_APPEAL|BANNED`.
- **Error envelope** `{ statusCode, message, errorCode, details, timestamp }`. The client branches on
  `errorCode` (e.g. `CAMPAIGN_NOT_FOUND`, `NOT_FOUND`, `FORBIDDEN`). Keep these stable.
- **On-chain write pattern**: every money/state action returns unsigned `{to,data,value,chainId}`;
  the wallet signs; the client registers via `/transactions/track`. ERC20 flows: approve-first when
  `needsApproval`.
- Categories: `medical|education|disaster_relief|infrastructure|hardship`.

---

## 5. Realtime (SignalR)

Hub `/hubs/campaigns`. Client connects, `invoke("Subscribe", address)`, and listens for:
- `FundingUpdated` `{ address, fundedAmount, fundingTarget, spentAmount, progressPercent, donorCount, state }`
- `VoteUpdated` `{ address, onChainProposalId, forVotes, againstVotes, quorumPercent, state }`
- `StateUpdated` `{ address, state, fundedAmount, fundingTarget, progressPercent }`

Field names must match (the client patches its cache from these payloads).

---

## 6. Local dev: CORS + refresh cookie

In dev the client runs a **Vite proxy** so the browser only talks to `http://localhost:5173`:
`/api`, `/uploads`, `/hubs` are forwarded to the backend (`VITE_API_BASE`, e.g.
`https://localhost:7135`), the self-signed cert is accepted, and the proxy rewrites the refresh
cookie (`Secure` stripped, `SameSite=None`->`Lax`) so it survives on the HTTP dev origin.

For **non-proxied / production** use, the backend must:
- Add the SPA origin to `Cors:AllowedOrigins` so it switches to `WithOrigins(...).AllowCredentials()`
  (needed for the cookie; `AllowAnyOrigin` only covers bearer calls).
- Serve over HTTPS so the `Secure` refresh cookie is accepted, or serve API + app same-origin.
