# Notification System

Shared, event-driven notifications across two channels — **in-app (web)** and **email** —
for the Cairn crowdfunding platform (web2 + web3). Recipients are identified by **wallet**
(the platform's universal identity), so web3-only donors who never set an email still
accumulate in-app notifications and simply skip email.

## Channels

| Channel | Behaviour |
|---|---|
| **In-app** | A `Notification` row per recipient (`Notifications` table) + a realtime push over SignalR (`/hubs/notifications`, per-wallet via `Clients.User(wallet)`). |
| **Email** | Sent **only if** the recipient's account has a confirmed email. No email → in-app only, **never an error**. Rendered to HTML (`EmailTemplates`) and queued; a background sender (`EmailDispatchBackgroundService`) drains the queue off the request path with one retry. |

The whole fan-out runs in its own DI scope and **never throws to the caller** — a
notification is a side-effect and must never fail or block the business operation.

## Architecture

```
business op ──raises──▶ Domain event ──MediatR──▶ INotificationHandler ─┐
(web2/commands)         (UnitOfWork dispatch)                           │
                                                                        ├─▶ INotificationService ─▶ persist row(s)
indexer (on-chain) ──────────────calls directly───────────────────────┘                          ├─▶ enqueue email (if any)
                                                                                                   └─▶ realtime push
```

- **Web2 / command-driven** triggers raise a **domain event** (entity `RaiseDomainEvent`),
  dispatched by `UnitOfWork.SaveChangesAsync` → `IPublisher.Publish`. Handlers live in
  `Application/Features/Notifications/EventHandlers`.
- **On-chain** triggers are emitted **directly from the indexer** (`CampaignEventIndexer`),
  next to the existing realtime pushes, because that's where chain events are observed.
- Both paths funnel into the single sink: **`INotificationService`**
  (`NotifyAsync(wallets)`, `NotifyCampaignDonorsAsync(campaignId, exclude)`, `NotifyAdminsAsync()`).
  De-duplicates recipients (so a creator who is also a donor gets one notification per event).

## Notification types

| # | Type | Trigger | Recipients |
|---|---|---|---|
| 1 | `CampaignStateChanged` | web2 approve/reject (event) · on-chain state (indexer) | Creator (all) + Donors (on-chain only) |
| 2 | `NewDonation` | indexer `Donated` | Creator |
| 3 | `NewProposal` | indexer `NewProposalCreated` | Campaign donors |
| 4 | `NewCampaignUpdate` | `PublishCampaignUpdate` (event) | Campaign donors |
| 5 | `ProposalStateChanged` | indexer `ProposalStateChange` | Campaign donors |
| 6 | `ReportStatusChanged` | admin `POST /admin/reports/{id}/status` (event) | The reporter (templated per status) |
| 7 | `CampaignPendingReview` | `SubmitDraft` (event) | All admins |
| 8 | `ReportFiled` | `FileReport` (event) | All admins |

## REST API (all under `/api`)

- `GET  /notifications?page=&pageSize=` — paginated feed (auth, own wallet).
- `GET  /notifications/unread-count` → `{ count }`.
- `POST /notifications/{id}/read` — mark one read.
- `POST /notifications/read-all` → `{ updated }`.
- `POST /admin/reports/{id}/status` `{ status: REVIEWING|RESOLVED|REJECTED }` — admin status change → auto-notifies the reporter.
- `POST /campaigns/{address}/updates` `{ title, body }` — creator publishes an activity update (→ #4).
- `GET  /campaigns/{address}/updates` — public list.

Realtime: connect to `/hubs/notifications` with the JWT as `?access_token=…`; listen for
`ReceiveNotification`.

## Adding a new notification type

1. Add a value to `Domain.Enums.NotificationType`.
2. Pick the trigger source:
   - *web2/command* → add a domain event (`Domain/Events`), `RaiseDomainEvent` where it happens,
     and an `INotificationHandler<TEvent>` in `Application/Features/Notifications/EventHandlers`
     that builds a `NotificationContent` and calls `INotificationService`.
   - *on-chain* → emit from `CampaignEventIndexer` next to the matching realtime push.
3. Build `NotificationContent(type, title, message, link, metadata)` — the `title`/`message`/`link`
   are the per-type content (the email template is a shared shell). Use a **relative** `link`
   for client routes; admins get message-only notifications.
4. Choose recipients via the right `INotificationService` method.

## Config

- `Notifications:ClientBaseUrl` (default `http://localhost:5173`) — prefixed to relative links in emails.
- Email transport is the existing `IEmailService` (Gmail SMTP via `MailSettings`).

## Tests

`Api.Tests/Services/NotificationServiceTests.cs` covers the headline case (a donor with **no
email** gets the in-app row, no email is queued, nothing throws) plus recipient de-duplication,
using an in-memory `ApplicationDbContext` + Identity store.
