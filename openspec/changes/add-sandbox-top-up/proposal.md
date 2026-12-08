# Proposal

## Why

Players currently have no supported way to replenish Signal Credits through a payment checkout. Add a discoverable top-up scene and a Midtrans Sandbox integration, including the hosted notification service needed to verify and fulfill test purchases safely.

## What Changes

- Add an authored `TopUp` scene and a `+` button beside Signal Bay's Signal Credits balance, using existing scene navigation and returning to the launching screen.
- Use the existing Signal Bay, collection, and main-menu UI as visual references: Chakra Petch typography, dark tactical panels, cyan accents, beveled buttons, and existing UI feedback. Do not rebuild those screens.
- Offer only Signal Credits with these user-approved IDR packages:

  | Price (IDR) | Base | Bonus | Total |
  | ---: | ---: | ---: | ---: |
  | 15,000 | 60 | 0 | 60 |
  | 75,000 | 300 | 15 | 315 |
  | 150,000 | 600 | 60 | 660 |
  | 300,000 | 1,200 | 180 | 1,380 |
  | 750,000 | 3,000 | 600 | 3,600 |
  | 1,500,000 | 6,000 | 1,500 | 7,500 |

- Create account-bound Snap Sandbox orders from a server-controlled catalog; open hosted checkout on Windows and WebGL. Display confirmation, sandbox labeling, pending/resume/status controls, and refreshed cloud balances.
- Include a small public HTTPS webhook service, deployment configuration and runbook, secret setup, health checks, durable retry handling, and sandbox acceptance testing. Selecting a hosting account/provider and supplying credentials remain deployment prerequisites, not assumed existing infrastructure.
- Verify payment on the backend and grant each order's total once, including recovery when the client is closed. Isolate sandbox grants from production accounts/data.
- Make the balance and fulfillment receipt server-write-only and conflict-safe; prevent stale progression writes and simultaneous pack purchases from losing or duplicating grants.
- Automatically initialize Sandbox player progression on authenticated gameplay calls, independently of payment setup or scene availability. Payment calls additionally initialize their ledger and work-discovery route; no manual buyer whitelist. Existing data is preserved. The owner explicitly accepts process-local initial-creation serialization as a test-only shortcut, not a production distributed-create guarantee.
- Do not sell Data Fragments, add another currency, change pack prices, or advance pack-purchase loyalty merely for topping up.

## Capabilities

### New Capabilities

- `top-up-navigation`: Signal Credit shortcut, registered TopUp scene, return navigation, and consistent authored UI.
- `signal-credit-top-up`: Six-package catalog, confirmation, account-bound pending-order recovery, and balance presentation.
- `midtrans-sandbox-payments`: Secure Snap creation, verified idempotent fulfillment, hosted webhook delivery/recovery, and sandbox deployment isolation.

### Modified Capabilities

- `cloud-progression`: Add server-write-only, conflict-safe paid-credit fulfillment and shared mutation handling while retaining the existing cloud gateway and DTO contract.
- `collection-and-gacha`: Replace the blanket exclusion of monetisation bundles with explicit Sandbox Signal Credit top-ups; preserve unrelated deferred features and pack/loyalty behavior.

## Impact

- UI: `Assets/Scenes/Gacha.unity`, new `Assets/Scenes/TopUp.unity`, `Assets/Scripts/UI/SignalBayController.cs`, `SceneIndex.cs`, `SceneLoader.LoadFrom`/`Return`, build-scene registration, and the relevant scene-authoring helpers.
- Client backend: `Assets/Scripts/Net/CloudPlayerDataService.cs`, payment DTO/service additions, and account-change cancellation/cache handling.
- Server: `Assets/CloudCode/Module~/Project/Module.cs`, a payment module, protected progression migration and conditional-write retries, durable order/receipt storage, and narrow service-authorized fulfillment access.
- Infrastructure: new webhook service source, deployable container/configuration, backend secrets, HTTPS URL, retry/reconciliation process, monitoring, and setup instructions. No existing webhook host was found during discovery.
- Tests: payment/backend unit and integration tests, migration/concurrency cases, client-state tests, authored-scene tests, and actual Windows/WebGL Sandbox acceptance. Existing `.github/workflows/test.yml` does not run Unity EditMode scene tests, so CI coverage must explicitly include them. Game builds remain GitHub Actions-only.

These are proposed additions, not a claim that payment functionality exists today. Existing main specifications remain a derived snapshot until implementation is verified.
