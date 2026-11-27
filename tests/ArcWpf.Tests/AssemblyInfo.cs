using Xunit;

// Pack/BAML resource caches and WPF style lookups are not safe to initialize
// concurrently on separate STA threads. Each test retains its STA, while
// the test assembly runs suites sequentially to avoid shared cache races.
[assembly: CollectionBehavior(DisableTestParallelization = true)]
