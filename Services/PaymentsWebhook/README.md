# Sandbox payments operations

**The automatic-onboarding update is not live-verified.** This file records the
implemented service and setup; it is not evidence of UGS, Midtrans, or CI acceptance.

## Midtrans prerequisites

- Sandbox Merchant ID and enabled test payment methods.
- Sandbox Server Key, provisioned only in backend secret storage. Never paste it
  into chat, commit it, include it in game builds, or pass it as a shell argument.
  The Cloud Code configuration uses these UGS secret names:
   `MIDTRANS_SANDBOX_SERVER_KEY`, `MIDTRANS_SANDBOX_SIGNATURE_SECRET_KEY`, `MIDTRANS_SANDBOX_MERCHANT_ID`,
  `MIDTRANS_SANDBOX_CHECKOUT_ENABLED` (initially `false`), and
  `MIDTRANS_SANDBOX_RETURN_URL` (final HTTPS return URL, no query/fragment).
  Configure them only in the approved test environment. Missing/invalid values
  fail closed; `false` stops new orders without preventing existing fulfillment.
- Dashboard access to configure the final public HTTPS notification and
  finish/return URLs after the owner selects/provisions hosting.
- Hosted Snap redirects do not require a client key in Unity. Do not supply
  production credentials; production activation is outside this change.

## Automatic Sandbox onboarding (no buyer whitelist)

- Normal progression calls initialize/migrate missing protected progression and
  ownership/deck projections automatically. They never access payment registry,
  order ledgers, Midtrans secrets, the webhook host, or the Top Up scene.
- Payment calls additionally initialize the caller's private order ledger and
  register its route for background work discovery. There is no manual buyer
  approval or 100-player gate. An empty registry is an empty work queue.
- Existing protected progression, balances, collections, decks and receipts are
  preserved. Legacy data is imported only when protected progression is absent.
- Public progression function names/parameters and the minimum client version
  remain unchanged. Clients without Top Up keep using the same gameplay APIs.
- Initialization uses a process-local gate and rechecks missing records. Cloud
  Save does not supply create-if-absent: simultaneous initialization on different
  Cloud Code instances is **not production-safe**. This is an explicitly accepted
  test-environment shortcut, not a distributed locking guarantee. Existing-record
  mutations still use conditional write locks and duplicate-payment receipts.
- `Tools/SandboxProvision` remains optional for operator repairs/backed-up bulk
  migration; only that manual tool requires its documented maintenance procedure.
- Redeploy the updated module. Verify starter selection and existing-account play
  without visiting Top Up, then test payments separately. Do not reset player data
  or raise the minimum client version solely to require the payment scene.

## Compatible rollback

Disable **new order creation/checkout first**. Once actual payments exist, do not
stop notification ingestion/reconciliation for already-paid orders. Keep those
working until outstanding orders are resolved. Retain permanent payment receipts
and private order ledgers; never restore a pre-payment backup over committed grants.
Roll back only to a protected/conflict-safe compatible module. Never re-enable old
unconditional legacy progression writes. Projection repair is not a balance rollback.

## Local verification and CI

`dotnet test Tools/Progression.Tests/Progression.Tests.csproj` exercises isolated
repository/operation/provisioning/grant tests without contacting UGS. CI is wired
in `.github/workflows/test.yml`; no successful hosted run is claimed until evidence
exists. Unity game builds remain GitHub Actions-only. Tracked pre-existing Cloud
Code binaries are not deployment evidence and must not be used instead of the
updated source.

## Deployment prerequisites still outstanding

Owner-selected host, region, public HTTPS hostname, alert contact, scoped UGS worker
access, secure Sandbox merchant configuration, container verification and
live acceptance are still required. No paid resources have been provisioned.

## Implemented Cloud Code payment API

These endpoints are implemented locally in `PaymentsModule.cs` but **have not
been deployed or live-verified**. The existing module name is `OverlinkProgression`.
Player calls resolve identity from the authenticated Cloud Code context; none
accept a trusted player ID, grant amount, environment override or success flag.
Existing email/account gating applies. Missing account data is initialized automatically.

| Function | Player parameters | Response / behavior |
| --- | --- | --- |
| `GetTopUpCatalog` | `clientPlatform` | Six server packages, `CheckoutEnabled`, `Sandbox=true`. |
| `CreateTopUpOrder` | `packageId`, `requestId`, `clientPlatform` | One account-bound order view. Request ID must be a non-empty UUID in `D` format, retained for retries. Reuse with another package is rejected. |
| `GetTopUpOrders` | `clientPlatform` | At most 20 recent orders for this caller, newest first. |
| `CheckTopUpOrder` | `orderId`, `clientPlatform` | This caller's order through the same independent verifier and fulfillment flow as reconciliation. Due-time/lease limits may return current stored status without a new upstream request. |

Example `CreateTopUpOrder` parameters (Cloud Code call, not a public payment POST):

```json
{
  "packageId": "sc-315-v1",
  "requestId": "02c22646-73a4-40cf-a07b-9fcaabce83b6",
  "clientPlatform": "windows"
}
```

The response contains `OrderId`, immutable `Package` (`Id`, `PriceIdr`,
`BaseCredits`, `BonusCredits`, `TotalCredits`), `Currency`, `CreationState`,
`PaymentState`, `FulfillmentState`, `CheckoutUrl`, and `CreatedAt`. The player
does not receive worker identity, merchant secrets, private retry/inbox state or
other players' orders. The client must refresh progression, never add a local grant.

### Worker-only functions and authorization

| Function | Worker parameters | Response / behavior |
| --- | --- | --- |
| `AcceptMidtransNotification` | `payload` (original JSON string, max 64 KiB) | `true` only after validating signature/order binding and durable conditional ledger acceptance. A failed/ambiguous save throws; ingress must return retryable failure, not 200. |
| `ReconcileTopUpOrders` | `accountOffset` (nonnegative, default 0) | One registry account, at most two due orders; returns `NextAccountOffset`, `InspectedAccounts`, `ProcessedOrders`, `ReviewOrderIds`. Cycle offsets from zero. No client session required. |

Provision UGS test-environment secrets `PAYMENTS_WORKER_USER_ID` and
`PAYMENTS_WORKER_ISSUER` with the **trusted execution-context** identity of the
dedicated UGS service account. Values are configured by the operator, not supplied
as request arguments. Calls with a player ID, missing identity, wrong identity,
wrong issuer or wrong project/environment are denied. `ServiceToken` alone is
**not** worker authorization: ordinary player-invoked Cloud Code also has one.
Never decode an unverified caller JWT to fill these values. Verify actual context
population for the deployed Cloud Code/SDK version; absent/different context fails
closed and must be investigated without weakening authorization.

Also deploy effective RBAC denying player invocation of both worker endpoints,
and grant the ingress service account only those invocations in the allowlisted
environment. Do not give ingress progression/Cloud Save edit or module-deploy
permissions. Cloud Code uses its own server token internally. Test all roles
against deployed APIs at task 5.2; local authorization tests are not role evidence.

### Creation and recovery

The logical order is conditionally persisted in its existing private account ledger
**before** calling Snap. IDs have the form `ols_<12-hex-route>_<32-hex-request>`
(49 characters); registry routing never trusts a webhook player ID. Deduplication
and immutable package values remain in the ledger, including failed/finished orders.

`creating` and `creation-uncertain` are not payment failure. A timeout or lost Snap
response retains the same order. Status `404` is not evidence of failed creation:
a Snap session may exist before a payment-method transaction. Retrying the same
confirmed request can resubmit the **same** Midtrans order ID to recover/replace
the unused Snap token; Midtrans may instead reject an already-taken order. Such a
rejection stays uncertain for reconciliation/operator investigation, never creates
a replacement order ID automatically. Saved checkout URLs are reused unchanged.
See Midtrans's [Snap token cancellation/replacement FAQ](https://docs.midtrans.com/docs/technical-faq#can-i-revoke-or-cancel-an-active-snap-token-to-prevent-the-customer-from-proceeding-with-the-transaction).
Actual same-order behavior remains an explicit live Sandbox acceptance check.

### Payment and fulfillment states

- Payment: `created`, `pending`, `paid`, `denied`, `canceled`, `expired`,
  `verification-delayed`, `reversed`.
- Fulfillment: `not-ready`, `awaiting-grant`, `fulfilled`, `needs-review`.
- Qualifying status: `settlement`, or `capture` with `payment_type=credit_card`
  and `fraud_status=accept`. Unknown, challenged, denied and nonpaid states do not
  grant. Verification is via the fixed Sandbox status API, never browser/notification
  status alone. Exact merchant/order/currency/amount/transaction bindings are required.
- Receipt and total credits commit atomically in protected progression, then the
  private order is marked fulfilled. Interrupted completion repairs from the same
  permanent receipt. Neither fragments nor pack/loyalty entitlements are touched.
- Older pending results cannot downgrade paid/fulfilled evidence. Verified refunds,
  partial refunds and chargebacks become `reversed`/`needs-review`; no automatic
  clawback. Keep receipts; investigate using the Sandbox dashboard.
- Ten consecutive failed attempts flag operator review. Paid evidence is retained. After resolving
  overflow/storage/configuration issues, a fresh qualifying status can retry the grant.
  Never delete the order or receipt, edit package totals, or manually "retry" by
  creating a new confirmed purchase to repair a paid-but-uncredited order.

### Durable limits, retries and diagnostics

- Registry: automatically registered payment accounts, not a buyer whitelist;
  traversal pages at most 10 (worker: one). Cloud Save item quotas still apply.
- Ledger: at most 200 orders and 512 KiB serialized, no history eviction.
- Protected progression: 2 MiB serialized and 256 permanent payment receipts.
  New creation requires 16 KiB headroom and stops at the order/receipt budget.
- Claims: conditional 120-second leases. Expired claims are reclaimable after a
  worker restart; stale holders cannot publish order updates.
- Failed attempts: exponential 30-second through 1-hour backoff. Successful pending
  checks: at least 30 seconds; fulfilled orders: hourly reconciliation to observe
  reversals. External HTTP calls have a 20-second body-inclusive timeout, fixed
  Sandbox hosts, no redirect following, and a 64 KiB response limit.
- Inbox: bounded per-order generation/hash/transaction hint, not raw customer payload.
  Duplicate last events are accepted without increasing the generation. Events
  arriving during a lease leave another attempt due after completion. Reconciliation
  independently recovers missed/coalesced notifications.
- Redacted logs contain fixed diagnostic codes and validated opaque order IDs only.
  `payments.operator-review-required` must feed the chosen operator alert destination;
  `payments.notification-not-accepted` and `payments.reconciliation-delayed` require
  retry/availability monitoring. Do not add request bodies, tokens, signatures,
  exception objects or customer details to ingress/module logging.

These are local implementation limits, not measured UGS throughput promises.
Rehearse quota/latency and alert behavior in the approved deployed environment.

## Service deployment (provider-neutral, not executed)

### Select and approve infrastructure first

`deployment.example.json` is a **non-executable template**, not an approved or
active deployment. Its host/account/region/hostname/alert fields are intentionally
null. Confirm those with the owner, including the candidate UGS test IDs, before
provisioning. Do not put credentials in this JSON or commit a filled secret file.

Use an always-on Linux container host with outbound HTTPS to
`services.api.unity.com` and `cloud-code.services.api.unity.com`. Cloud Code itself
needs outbound HTTPS to the two Midtrans Sandbox hosts. Do not let the service
scale to zero: reconciliation must run without inbound traffic or a game session.
Use at least one replica; multiple replicas are safe only after deployed conditional
lease tests pass. No persistent container volume or local payment database is needed.

Public TLS must terminate at the owner's proxy/load balancer with a valid certificate,
TLS 1.2+ and no authentication challenge on the notification route. Route all paths
to port 8080. Set the proxy body limit to 64 KiB and upstream timeout to at least
65 seconds. Preserve retryable status codes; do not turn 503/429 into 200 or cache
POST results. Do not expose the container's unencrypted port publicly. Restrict
administration and never enable HTTP body/header dumps or verbose proxy query logging.

### Required configuration and secrets

Inject these environment variables through the chosen host's secret integration:

| Location | Name | Value / handling |
| --- | --- | --- |
| Container, non-secret | `Payments__ProjectId` | Approved test project ID from the deployment template. |
| Container, non-secret | `Payments__EnvironmentId` | Approved test environment ID from the template. |
| Container, non-secret | `Payments__ReconcileSeconds` | `5` (validated range 5–60). |
| Container, secret | `Payments__KeyId` | Dedicated scoped UGS service-account key ID. |
| Container, secret | `Payments__SecretKey` | Corresponding secret key. Never place in an image/build argument. |
| Cloud Code, secret | `PAYMENTS_WORKER_USER_ID` | Expected trusted service execution-context user ID. |
| Cloud Code, secret | `PAYMENTS_WORKER_ISSUER` | Expected trusted execution-context issuer. |
| Cloud Code, secret | `MIDTRANS_SANDBOX_SERVER_KEY` | Sandbox Server Key only. **Not needed by ingress.** |
| Cloud Code, secret | `MIDTRANS_SANDBOX_SIGNATURE_SECRET_KEY` | Separate Sandbox Signature Secret Key for notification hashing; no Server Key fallback. **Not needed by ingress.** |
| Cloud Code, secret | `MIDTRANS_SANDBOX_MERCHANT_ID` | Expected Sandbox merchant. |
| Cloud Code, secret | `MIDTRANS_SANDBOX_CHECKOUT_ENABLED` | `false` until all live gates pass; disabling does not stop existing fulfillment. |
| Cloud Code, secret | `MIDTRANS_SANDBOX_RETURN_URL` | `https://<approved-hostname>/payments/return`. |

The service exchanges its UGS key for a short-lived bearer scoped to both pinned
project/environment, refreshes before the documented one-hour TTL, and invokes
only `AcceptMidtransNotification`/`ReconcileTopUpOrders`. There is no grant endpoint
on ingress. Apply effective UGS policy for precisely those calls, no module deployment,
Cloud Save editing, other environments or progression mutation permissions. Verify
the trusted service identity and real player-denial behavior against the deployed
APIs; do not broaden roles or remove identity checks to work around a failed gate.
Rotate keys in host storage, roll the service, verify readiness, then revoke the old
key; keep existing-order recovery operating during rotation.

### Build, publish and run

Service-only build/test commands (not Unity game builds):

```sh
dotnet test Tools/PaymentsWebhook.Tests/PaymentsWebhook.Tests.csproj --configuration Release
docker build --tag overlink-payments:sandbox Services/PaymentsWebhook
```

The Dockerfile pins .NET 10 LTS SDK/runtime image manifest digests and uses a
non-root chiseled runtime. CI runs the same service tests, builds the image and
smoke-tests read-only execution, liveness, neutral return and missing-config 503.
Digest existence was checked against Microsoft's registry; local service tests
passed, but no successful container/hosted-CI run is claimed yet. Refresh runtime
security pins deliberately; do not leave these pins unmaintained or replace them
with an unreviewed floating `latest` image.

After owner approval, publish to an owner-controlled registry, record the resulting
application image digest, and deploy **that immutable digest** using the selected
host's CLI/IaC. Registry/provider commands depend on that selection. A generic
Docker-host equivalent (POSIX shell, placeholders only) is:

```sh
docker tag overlink-payments:sandbox "$PAYMENTS_REGISTRY_IMAGE"
docker push "$PAYMENTS_REGISTRY_IMAGE"
docker run --detach --name overlink-payments --restart unless-stopped \
  --read-only --cap-drop ALL --security-opt no-new-privileges \
  --publish 127.0.0.1:8080:8080 \
  --env-file "$PAYMENTS_PRIVATE_ENV_FILE" \
  "$PAYMENTS_IMAGE_DIGEST"
```

`PAYMENTS_IMAGE_DIGEST` is `registry/name@sha256:...` from publication, not a mutable
tag. `PAYMENTS_PRIVATE_ENV_FILE` is an operator-owned, access-restricted file outside
the repository containing the five `Payments__*` values above; prefer the host's
native secret injection instead. Never echo it, send it to chat, place secret values
in command arguments, or include it in a Docker build context. Docker/host admins
can inspect container environment: restrict those permissions accordingly. Configure
the public HTTPS proxy separately, then verify:

```sh
curl --fail "https://$PAYMENTS_HOSTNAME/health/live"
curl --fail "https://$PAYMENTS_HOSTNAME/health/ready"
curl --fail "https://$PAYMENTS_HOSTNAME/payments/return"
```

Liveness is `200 alive` whenever HTTP is serving. Readiness is `503` until required
configuration is valid **and** an authorized reconciliation succeeded; the success
expires after 120 seconds. It does not assert Midtrans connectivity or completion
of all pending payments. Missing Midtrans secrets make the backend reconciliation
fail, hence readiness stays false. Never use readiness failures to automatically
delete orders; liveness and readiness have different meanings. Allow startup
grace for token exchange/Cloud Code cold start. No health endpoint exposes secrets.

### Configure Midtrans Sandbox

In the **Sandbox** merchant dashboard set Payment Notification URL to
`https://<approved-hostname>/payments/midtrans/notifications` and finish/return URL
to `https://<approved-hostname>/payments/return`. Match the Cloud Code return secret.
The return endpoint deliberately ignores incoming status/order query parameters;
it says to return to Overlink and Check status, not that a payment succeeded.

Send the dashboard's authentic notification test and retain only redacted status,
timestamps and validated order IDs. An unknown dashboard sample order can fail
binding by design; also exercise a known stored Sandbox order after the earlier
security/provisioning gates. A signature/order/storage/auth failure yields retryable
503 rather than a false acknowledgment. Malformed requests yield 400, wrong content
type 415, over-64-KiB payloads 413, and ingress rate limits 429. Configure the proxy
and monitoring to preserve those responses. Do not "fix" delivery by returning 200
before Cloud Code confirms durable acceptance.

### Reconciliation, monitoring and acceptance

The worker starts automatically and scans one account/at most two due orders per
tick. It cycles the approved registry from offset zero; restart loses only the
cursor and rediscovers durable work. Successful ticks wait the configured interval;
backend failures retry at 10/20/40/80/160/300 seconds, capped at five minutes. Orders
retain their separate durable backoff/leases. Failed scans retry the same account;
an invalid/missing ledger therefore requires prompt operator repair, not deletion.
Scan duration and backlog can exceed the nominal interval under upstream latency
or a full registry; measure the actual recovery SLA/UGS quotas during acceptance.

Reconciliation failure logs include the attempt's UTC start time, a locally assigned
stage (`configuration`, `token-exchange`, `cloud-code`, or `unknown`), nullable HTTP
status, and next retry delay. These distinguish a failure observed by the worker
from a separate diagnostic command. They never include upstream error bodies/codes,
exception text, headers, tokens, or credentials. A null HTTP status does not prove
that an HTTP response was received. Allow up to five minutes of backoff plus request
time before concluding the running worker is quiet. Deploy this service version to
obtain the fields; older versions log only `payments.reconciliation-delayed`.

The worker exchanges its service-account key pair at Unity's documented
`https://services.api.unity.com/auth/v2/token-exchange`, retaining both project and
environment query parameters. It accepts HTTP 201 and other successful responses,
holds the bearer token only in memory, and never falls back to an unscoped token or
player credentials. Do not repeatedly probe or broaden roles to work around a 400.
Use the sanitized Unity validation explanation if the updated worker still fails.

Before enabling checkout, configure owner-chosen alerts for:

- readiness 503 sustained beyond startup grace, ingress 503/429 rate and TLS expiry;
- `payments.reconciliation-delayed` and `payments.notification-not-accepted`;
- `payments.operator-review-required order=<validated-id>`, aged paid/awaiting-grant
  or creation-uncertain orders, reversals, and approaching permanent storage budgets.

Logs contain fixed codes and validated opaque order IDs only. No customer payloads,
Server Keys, service tokens, signatures, Basic/Bearer headers or exception dumps.
Disable platform request-body capture as well; app redaction cannot sanitize an
external proxy's logs. Alert delivery must itself be tested with the owner contact.

Keep checkout disabled through tasks 5.1–5.3. After authorization, provisioning,
write-lock, public HTTPS, restart, notification and alert checks pass, enable only
the approved Sandbox test flow. Complete all six packages and cross-system failure
acceptance in tasks 5.4–5.7; local tests/container smoke are not substitutes.

### Rollback rehearsal with an outstanding paid order

1. Set `MIDTRANS_SANDBOX_CHECKOUT_ENABLED=false`; verify new creation is refused.
2. Keep notification forwarding, token credentials and reconciliation running.
   Closing checkout must not revoke them or scale the service to zero.
3. Inspect stored outstanding orders through authorized tools and compare verified
   Midtrans status with protected payment receipts. For a paid test order, demonstrate
   completion or receipt-based repair and one authoritative balance increase after
   client reload, even if the game was closed.
4. Rehearse service restart/compatible image rollback and verify readiness, due-work
   rediscovery and completion. If an image is broken, replace it with the last
   compatible worker rather than accepting notifications into nowhere.
5. Preserve all receipts, private ledgers and backups; never restore older balances
   or legacy unconditional writers. Resolve overflow, quota and reversal cases
   through the recorded needs-review procedure without creating replacement purchases.
6. Record redacted evidence and confirm remaining paid/uncredited count is zero
   (or explicitly tracked for intervention) before retiring any old worker.
