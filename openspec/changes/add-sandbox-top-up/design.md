# Design Decisions

## Context

See `proposal.md` for motivation and the approved package table. This is a change-local technical decision record, not a GDD or a restatement of game rules.

Observed in source on 2026-12-07:

- `SignalBayController` reads `CloudPlayerDataService.State.signalCredits`; its unsigned balance is a demo calculation. `SceneLoader.LoadFrom` and `Return` already carry return context.
- `ProgressionModule.LoadState` reads `overlink_progression_v1` from Default Player Data and discards the initial write lock. `SaveState` writes it unconditionally, then updates protected ownership and battle-deck mirrors separately. Protecting a new payment endpoint alone would not protect paid credits from stale saves.
- Existing pack/purchase receipts are trimmed. That mechanism cannot be reused unchanged for permanent payment replay protection.
- `EmailVerificationModule` already demonstrates server secrets, HTTPS calls, and conditional Cloud Save writes. Its `clientPlatform` exception is not proof of payment-service authorization.
- `AuthorSignalBayReferenceArt` identifies Chakra Petch Regular/Bold, `ButtonBevel.png`, the Gacha credit-diamond icon, cyan/muted/amber colors, and a normalized 1600x900 layout. `CollectionController` binds authored widgets rather than constructing its whole screen at runtime. `UiCounter` and existing button effects provide reusable presentation.
- Unity Skills health currently identifies Overlink, Unity 2022.3.62f3, port 8090, full surface, bypass mode. Read-only hierarchy inspection found MainMenu active; no scenes were changed. This contradicts the repository's environment note but does not change the GitHub Actions-only build rule.
- `.github/workflows/test.yml` runs standalone Core tests and Unity PlayMode, not Unity EditMode scene tests. Existing source-level tests do not establish deployed payment/storage security.

## Goals / Non-Goals

**Goals:** keep UGS as the account/progression authority; make test purchases recoverable without a game session; establish one atomic replay boundary for credits; retain existing player-facing progression DTOs.

**Non-Goals:** production payment activation, new currency, app-store IAP/mobile checkout, an embedded browser, automatic refund clawback, competitive-rule changes, or a general UI redesign. Top-ups do not alter loyalty until the player separately uses the existing pack-purchase flow.

## Decisions

### Sandbox simplification correction (2026-12-08)

Owner explicitly rejected manual buyer approval and required players without Top Up
to remain playable. Automatic progression initialization is independent of payment
ledger/registry and Midtrans configuration. Payment calls additionally initialize
the caller's ledger/route; registry membership discovers work rather than approving
buyers. Existing protected state is preserved; legacy imports happen only if it is
absent. API signatures and the pre-existing minimum client version stay unchanged.
Initial creation uses a process-local gate and a missing-record recheck, accepting
Cloud Save's lack of atomic create-if-absent as a test-only compromise. It is not a
production distributed-create guarantee. Conditional mutations, server secrets and
duplicate-grant receipts remain. This supersedes the original manual-only setup.

### 1. Authored scene using existing UI assets

Land navigation in `SignalBayController`, `SceneIndex.TopUp` (new), and `SceneLoader.LoadFrom(SceneIndex.TopUp, SceneIndex.Gacha)`. Use `SceneLoader.Return(SceneIndex.Gacha)` for Back. Author `Assets/Scenes/TopUp.unity` with serialized references and a thin `TopUpController` (new); register it in `ProjectSettings/EditorBuildSettings.asset` and relevant scene-authoring helpers.

Reuse Signal Bay's background treatment, credit icon, Chakra Petch font assets, bevel sprite, and button/counter feedback; use collection/main-menu hierarchy and dialogs as secondary references. A six-tile 3x2 desktop layout, header balance and Sandbox banner, order-status area, and confirmation overlay is the initial composition. Anchors/layout must keep all content reachable at 16:9, 16:10 and 4:3, including 1280x720. Verify actual screenshots and focus flow through Unity Skills; do not replace existing scenes or bake package text into artwork.

Alternative: create a second runtime-built shop or introduce UI Toolkit. Rejected because neighboring screens already use authored uGUI/TMP, and this adds inconsistency without payment value. A new Figma mockup is not required by this planning change; if visual design authoring is used during implementation, follow the available Figma workflow rather than silently changing the game's design language.

### 2. Keep authenticated purchase APIs in Cloud Code

Add a `PaymentsModule` beside `ProgressionModule`, exposed to the client through `CloudPlayerDataService`/a narrow payment service in the Net assembly. Proposed operations: `GetTopUpCatalog`, `CreateTopUpOrder(packageId, requestId)`, `GetTopUpOrders`, and `CheckTopUpOrder(orderId)`. Resolve player, project, and environment from trusted execution context. Preserve existing account/email gating, but never use a client platform claim to authorize worker functions or select an environment.

The catalog is server-owned with stable versioned package IDs. The client submits only package ID and a cryptographic request UUID; persist an immutable package snapshot per order. Key request deduplication by project/environment/player/request UUID. Reject reuse for a different package. Bind Midtrans order IDs to the environment and keep them within Midtrans's 50-character limit.

Create and persist the logical order before requesting Snap. A response timeout must not produce a fresh order ID: retain `creating`/`creation-uncertain`, query/reconcile the same order, and recover its checkout when available. Repeated clicks use the same in-flight request. A confirmed permanent creation failure can be shown as failed; issuing a replacement order requires a new confirmed purchase.

Alternative: Unity calls Midtrans directly with a Server Key, or posts an unverified player ID to the webhook service. Rejected because both allow payment/account forgery or secret extraction.

### 3. Redirect checkout, not embedded Snap

Use server-returned `redirect_url` from `https://app.sandbox.midtrans.com/snap/v1/transactions`. Validate HTTPS, exact Sandbox host, and expected Snap checkout path before handing it to the browser. Windows uses the system browser. WebGL uses a user-activated Open payment action after the async request if automatic opening would be blocked; prefer a new tab to preserve the game. No payment key is needed in Unity for this redirect mode.

The return page contains only a neutral Sandbox outcome and a prompt to return to the game. URL parameters/browser callbacks are hints to refresh, never evidence for granting currency. Check status and re-entry refresh from the backend. Clear account-scoped caches, stop polling on sign-out/scene exit, and reject late responses using an account/session generation guard.

Alternative: snap.js overlay or a platform-specific WebView. Deferred because hosted redirect works across the current Windows/WebGL targets without a new SDK dependency.

### 4. Small stateless HTTPS ingress; durable work stays in Cloud Save

Add an independently deployable ASP.NET Core service under `Services/PaymentsWebhook/`, with a container pinned to a supported runtime, health/readiness checks, a payload-size-limited notification endpoint, a neutral payment-return page, and a background reconciliation worker. Terminate public HTTPS at the chosen container host. Provider-specific account/region/hostname can be chosen at deployment without changing the protocol or storage design; no paid resources are to be provisioned implicitly.

The ingress calls service-authorized Cloud Code endpoints using a least-privilege UGS service account kept in host secret storage. The notification endpoint itself must remain reachable by Midtrans without interactive or Basic authentication. Cloud Code validates the signature, bounds the payload, checks the known order, and durably records pending work in a private custom order/inbox record before the ingress returns 200. If durable acceptance fails, return a retryable failure; never acknowledge only an in-memory queue. Duplicate valid events can return 200 after confirming the durable record.

Worker endpoints (proposed `AcceptMidtransNotification` and `ReconcileTopUpOrders`) must deny player-token invocation and validate the configured project/environment. Cloud Code retains the Midtrans Server Key in server secret storage, so the ingress needs no grant authority and no Midtrans key. Cloud Code independently calls Midtrans's Sandbox status endpoint before fulfillment.

Persist each payment account's order state, request deduplication, inbox, and retry metadata in a bounded private custom ledger, initialized automatically on payment access. Insert orders by conditionally updating that ledger. The automatically maintained registry maps opaque routing IDs to player/ledger IDs for bounded work discovery, not buyer approval. Midtrans order IDs carry the routing ID so a webhook can locate the account without trusting incoming player data. Conditional ledger claims and leases survive restart. Stop new orders at storage limits; never evict replay metadata. Avoid a second payment database.

Alternative: webhook processing only when the client checks status, or an ephemeral server queue. Rejected because paid users must receive credits while offline. A separate database/queue is unnecessary unless UGS feasibility checks fail; that would require revising this change, not guessing at deployment.

### 5. Independent status verification and order state machine

Verify Midtrans's notification signature as SHA-512 of the exact incoming `order_id + status_code + gross_amount + SignatureSecretKey`, with constant-time comparison. Load the separate Sandbox signature secret from `MIDTRANS_SANDBOX_SIGNATURE_SECRET_KEY`; keep the Server Key for checkout/status API authentication only, with no signature fallback. This corrects the original Server-Key assumption to match the updated Midtrans dashboard and notification documentation. Do not reformat the amount before hashing. Treat the event as a trigger, not an authoritative state mutation: fetch Midtrans status and match stored order ID, merchant, environment, IDR, transaction ID where already bound, and exact decimal amount. Parse amounts without floating point. Unknown/malformed/mismatched events never grant.

Qualify `settlement`, or `capture` only with `fraud_status=accept`; deny grant on challenge, denial, pending, expiry, cancel, refunds, and unknown statuses. Maintain separate payment and fulfillment state: `created/pending/paid/denied/canceled/expired/reversed` and `not-ready/awaiting-grant/fulfilled/needs-review`. Never downgrade a fulfilled order due to an older event. Refund/chargeback after fulfillment is recorded for review; automatic subtraction and production dispute policy are excluded.

Reference: https://docs.midtrans.com/docs/snap-snap-integration-guide and https://docs.midtrans.com/docs/https-notification-webhooks . Pin tests to captured non-sensitive fixtures, not live unverified browser results.

### 6. One protected authoritative progression commit

Refactor `ProgressionModule.LoadState`/`SaveState` to use a versioned protected progression record as authority, carrying read-time locks. Preserve client DTOs and function signatures. Authenticated gameplay calls initialize missing progression/projections automatically without touching payment storage or merchant configuration. Repository mutations require existing records/locks and retry against fresh state on conflicts. Keep random outcomes stable per logical request and publish mirrors from committed revisions.

Implementation structure: `Module.cs` retains authenticated Cloud Code functions; `ProgressionOperations.cs` holds rules applied by the conditional repository. Projection repair atomically batches the unchanged authoritative envelope (guarded by its current lock), ownership, battle deck, and a projection-revision key within Protected Player Data. This guards against a stale repair acquiring fresh mirror locks and publishing an older snapshot. A failed repair does not undo a committed operation; later GetState/mutations retry repair from current authority. The provisioner also initializes the projection-revision key and publishes the envelope's ready marker only after dependent records are verified.

Commit the Signal Credits increment and exact order receipt in that same record. A proposed payment receipt map is not trimmed with pack history. Define and monitor a tested maximum record size/order count; before the limit, disable creation and flag for operator intervention rather than silently dropping receipts. A future archived receipt scheme needs its own atomic proof and is not assumed here. Use checked arithmetic and leave paid-but-uncredited orders recoverable on overflow.

Cloud Save order records and progression are not one transaction: mark order paid/awaiting-grant, commit balance+receipt conditionally, then mark fulfilled. If the process fails between these writes, reconciliation checks the progression receipt and repairs the order without re-granting. Durable replay protection must survive both notification replay and worker races. The service-authorized path looks up the stored order; it accepts no arbitrary credit amount or target-player override.

Alternative: a separate wallet record plus mirrored `signalCredits`, or adding a receipt after changing the balance. Rejected because pack debit/wallet migration introduces another authority and grant-before-receipt is replayable. An in-process mutex or client mutation queue cannot protect concurrent Cloud Code instances.

### 7. Sandbox isolation and migration gate

Pin an allowlisted UGS test project/environment and Sandbox merchant in backend configuration. Require an explicit enabled flag and valid secrets; do not accept environment or production-switch input from the client. Sandbox credits are real progression changes only in isolated test data, never production entitlements.

Sandbox accounts initialize/migrate automatically, preserving fields and existing protected authority. Never import later default-record edits. Only payment access initializes the work registry/ledger; absent payment infrastructure cannot block ordinary play. The optional operator migration tool retains its backup/maintenance requirements, but ordinary users do not need it. Deploy the updated module without requiring a Top Up client or raising the minimum version. Do not roll back to legacy unconditional writes over migrated accounts.

Unity requires omission of the initial write lock; omission also permits overwriting. Reference: https://docs.unity.com/en-us/cloud-save/concepts/write-locks . The owner accepted test-only automatic creation despite this limitation. A process-local gate/recheck reduces local initialization overlap but does not establish cross-instance safety. Production use needs a different initialization guarantee.

## Risks / Trade-offs

- [Shared progression refactor is broader than a button] -> Required for payment safety; test all callers of `SaveState`, including starter backfill and match/deck operations. Do not change their rule decisions.
- [Cloud Save semantics and deployed policies are not proven by compilation] -> Block checkout until concurrent conditional updates, missing-record refusal, maintenance provisioning, player-denial, service access, record limits, response-loss, and receipt recovery tests pass in the isolated environment.
- [Unbounded paid receipts] -> Bounded operational limit, alerts, no receipt eviction, no new orders beyond the tested budget. Revisit storage before production scale.
- [Cross-record mirror failures] -> Revision-aware repair from the committed protected record; never use a fresh mirror lock to overwrite a newer authoritative revision.
- [Status service or quota outage] -> Durable awaiting-verification/awaiting-credit state, bounded worker retries, manual Check status through the same verifier, and operator alerts.
- [Host costs and credentials] -> Provider-neutral container assets now; require owner-selected hosting and secure secret provisioning before deployment. Never claim a public endpoint exists until verified.
- [Editor state can change during authoring] -> Check dirty scenes, preserve user edits, dry-run uncertain Unity Skills calls, then verify hierarchy/properties and screenshots after writes.

## Migration Plan

1. Deploy updated progression/onboarding code to the configured test environment. Verify new/existing accounts can play using ordinary APIs without payment storage/configuration or the Top Up scene; verify payment setup independently. No manual buyer provisioning or payment-specific client-version bump.
2. Build and publish webhook container assets; owner selects hosting/hostname, grants deployment access, and provisions secrets. Configure HTTPS, worker scheduling, health/readiness, and redacted alerts. Register Sandbox notification/return URLs in Midtrans.
3. Author and validate the TopUp scene using existing screens as references. Update client version/build-scene configuration, CI scene tests, and build Windows/WebGL through GitHub Actions.
4. With checkout still gated, prove signature/mismatch rejection, direct-client denial, same-request creation recovery, duplicate/concurrent grants, pack/top-up races, stale deck saves, worker restart, and response loss. Then enable checkout for test users and exercise each approved package plus pending/deny/expire cases.
5. Rollback by disabling checkout and new-order creation first. Keep verified fulfillment/reconciliation running for already-paid orders until resolved. Retain receipts and backups; roll back code only to a protected/conflict-safe compatible version. Do not restore a pre-payment snapshot over committed grants.

## Open Questions

- Which owner-controlled container host, region, and HTTPS hostname should be used? This is a deployment prerequisite; the container/UGS protocol remains the same.
- What alert destination and operator contact should receive paid-but-uncredited and reversal events? Default behavior remains durable retry/needs-review until configured.
