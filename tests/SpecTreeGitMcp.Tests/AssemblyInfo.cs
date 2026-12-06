using Xunit;

// Provider tests share process-wide environment variables (token env var), so the
// suite must not run test classes in parallel.
[assembly: CollectionBehavior(DisableTestParallelization = true)]