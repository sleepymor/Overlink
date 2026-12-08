# Optional operator Sandbox account repair

Normal players no longer need this tool. Runtime gameplay initializes progression
automatically, without payment setup or the Top Up scene. Payment calls separately
initialize the ledger/work-discovery route with no buyer approval. Use this manual
tool only for an operator-controlled repair or backed-up bulk migration; its
maintenance prerequisites below still apply to manual execution.

Operator tool, **not a Cloud Code endpoint**. Not deployed/executed against UGS yet.
It is pinned to the existing Overlink test project/environment; owner approval and
deployed access-policy tests remain required. Production invocation is rejected.

1. Disable checkout, stop reconciliation, disable **all** progression module
   endpoints/old deployments and drain in-flight invocations. A client-version
   check is not a write barrier. Check the deployed access policy, not just UI.
2. Assign one operator and a maintenance window. Do not run provisioners in
   parallel. The local confirmation flags attest to this operational prerequisite;
   they are not a distributed lock. Keep writers stopped throughout recovery.
3. Create a private backup directory **outside the repository**, with access only
   for the operator. Records may contain personal/account data. Verify disk space
   and retention/access policy. Every existing record read by the tool is backed
   up before mutation; snapshots are never overwritten.
4. Supply a short-lived, appropriately scoped UGS operator bearer token via the
   process environment variable `UGS_PROVISION_BEARER`. Never use command-line
   arguments for tokens, paste them into chat, or store them in tracked files.
5. Run (replace the player/backup placeholders, retaining the approved test ID):

   ```powershell
   dotnet run --project Tools/SandboxProvision/SandboxProvision.csproj -- <approved-player-id> <private-backup-directory> ff807509-790a-4ab0-90aa-0b2a9aac70dc --writers-disabled-and-drained --exclusive-operator
   ```

6. Check successful verification, registry/ledger bindings, original entitlements
   and balances, and all read-time locks. Partial provisioning leaves the protected
   envelope's `Provisioned` marker false. Rerun under the same maintenance window:
   existing records are preserved, missing dependent records are initialized,
   then the ready marker is conditionally published. Do not delete/reset records
   to fix failures or import later legacy edits.
7. Execute task 5.2's live write-lock, player-denial, service-role, concurrent-order
   and recovery checks with checkout disabled. Restore only the compatible protected
   module, then reconciliation, then checkout after acceptance. Revoke the operator
   token and clear the process environment. New test accounts need this procedure.

The API adapter uses the Cloud Save v1 HTTPS API and `UnityEnvironment` header.
No local .NET test proves deployed role scopes, authentication or write-lock
semantics. A failed API call is fatal and does not trigger an unchecked fallback.
The provisioner does not grant payment credits or set up Midtrans credentials.
