# Sandbox protected-write-lock probe

This is an isolated diagnostic module, not part of the progression deployment.
It has not been deployed or executed against UGS. Its environment allowlist matches
the existing competitive probe; owner approval of that test environment/account
is still required at deployment task 5.2.

Deploy only to the approved Overlink **testing** environment. Invoke
`ProbeProtectedWriteLock` as a disposable authenticated test account. Both
`StaleWriteRejected` and `CommittedValuePreserved` must be true. Save redacted
evidence with project/environment, module version and timestamp.

The returned diagnostic key contains no progression/payment data. Attempt to
write that same key with only the test player's token through the Cloud Save API:
expect access denied, then server-read it and confirm `committed` is unchanged.
Never use a real progression key for that check. Remove the diagnostic key and
undeploy this module after testing, using operator credentials and reviewing the
exact diagnostic key first. Each invocation creates one key, so avoid repeated runs.

This tests updates to an existing protected record, **not** create-if-absent.
Runtime payment/progression code must refuse missing records. Provision real
records only with all writers disabled/drained and a single operator. These
checks do not replace concurrent-order, migration, role-policy, or recovery
acceptance tests required by task 5.2.
