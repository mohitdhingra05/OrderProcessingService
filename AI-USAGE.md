\# AI-USAGE.md



\## AI Strategy



\*\*Tools used:\*\* Claude (claude.ai) as the primary AI pair.



\### Context Management

I structured the session in phases:

1\. \*\*Architecture phase\*\* — Defined layer structure (Domain → Application → Infrastructure → Controllers) before writing any code.

2\. \*\*Interface-first phase\*\* — Defined all interfaces before implementations to keep mocks clean and implementations interchangeable.

3\. \*\*Implementation phase\*\* — Implemented one layer at a time, referencing prior decisions.

4\. \*\*Test phase\*\* — Generated exhaustive unit tests covering happy path, edge cases, and state machine arcs.



\---



\## Human Audit



\### Accepted Suggestions

\- \*\*Result<T> pattern\*\* — Returning typed Result<T> from service methods instead of throwing exceptions for expected business errors. Makes controllers clean and error flows explicit.

\- \*\*Atomic FindOneAndUpdate for stock\*\* — MongoDB FindOneAndUpdate with compound filter for race-condition-safe inventory decrement.

\- \*\*Static OrderStatusTransition dictionary\*\* — Isolated static class instead of switch statements in OrderService. Clean separation, easy to extend.

\- \*\*Sealed records for DTOs\*\* — Using sealed record for all request/response/event types for immutability and value semantics.



\### Rejected Suggestions

\- \*\*FluentValidation\*\* — Rejected in favor of inline guard clauses in OrderService. Adds complexity without benefit for this scope.

\- \*\*Generic IRepository<T> base\*\* — Rejected because IProductRepository has domain-specific methods that don't generalize cleanly.

\- \*\*IHostedService for RabbitMQ\*\* — Rejected for this scope. Singleton DI with IDisposable is simpler and sufficient.

\- \*\*Polly retry policies\*\* — Rejected in favor of try/catch with warn-level logging. Polly is the right production choice but premature for this scope.



\---



\## Verification



\### How AI helped generate tests

\- Provided OrderService and OrderStatusTransition source to Claude

\- Asked for exhaustive tests covering all validation rules, rollback paths, state machine arcs, event publishing, and cache invalidation



\### How I validated correctness

1\. \*\*Manual reasoning\*\* — Reviewed every test to confirm arrange/act/assert structure was logically sound.

2\. \*\*State machine completeness\*\* — Mapped every arc in AllowedTransitions dictionary against Theory test datasets.

3\. \*\*Rollback logic\*\* — Traced through CreateOrderAsync loop manually to confirm ReleaseStockAsync is called correctly.

4\. \*\*Build verification\*\* — Ran dotnet build on both projects to confirm no compilation errors.

5\. \*\*Test execution\*\* — Ran dotnet test — all 47 tests passed with 0 failures.

6\. \*\*Docker verification\*\* — Ran docker-compose up --build to confirm all 4 containers start successfully.

