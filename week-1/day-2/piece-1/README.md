# Day 2 · Piece 1: Dependency injection lifetimes and `IClock`

Built on the Quotes API from Day 1 · Piece 7 (copied here, so Day 1 is unchanged).

## Run

```
dotnet build QuotesApi.slnx
dotnet test QuotesApi.slnx
dotnet run --project QuotesApi
```

## What changed

| Change | File |
|---|---|
| `IClock` interface (`DateTimeOffset UtcNow`) | `QuotesApi/Time/IClock.cs` |
| `SystemClock`, the production clock | `QuotesApi/Time/SystemClock.cs` |
| `CreateQuoteValidator`: the create-quote checks, moved out of the endpoint | `QuotesApi/Validation/` |
| One registration for each lifetime | `QuotesApi/Extensions/InfrastructureExtensions.cs` |
| `Collection.AddItem(quoteId, clock)` instead of `DateTime.UtcNow` (the only place the API used it) | `QuotesApi/Models/Collection.cs` |
| The add-quote endpoint gets `IClock` from DI and passes it to the aggregate | `QuotesApi/Extensions/CollectionEndpointsExtensions.cs` |
| `ValidateScopes` + `ValidateOnBuild` turned on in every environment | `QuotesApi/Program.cs` |
| Test project with `FakeClock` | `QuotesApi.Tests/` |

## The three lifetimes

| Lifetime | Service | Why |
|---|---|---|
| Singleton | `IClock` → `SystemClock` | It has no state, so one shared instance is safe for the whole app. |
| Scoped | `QuotesDbContext`, `IQuoteRepository`, `ICollectionRepository` | The DbContext tracks the entities it loaded, so each request needs its own. The repositories hold the DbContext, so they must be scoped too. |
| Transient | `ICreateQuoteValidator` → `CreateQuoteValidator` | It has no state and is cheap to create, so a new one each time costs nothing. |

## Why `IClock`

With `DateTime.UtcNow` the time is different on every run, so a test can't check the exact `AddedAt` value.
With `IClock`, a test passes a `FakeClock` set to a fixed time and checks the exact value.

`Collection` is created by EF Core, so the clock can't be injected through its constructor.
The endpoint gets `IClock` from DI and passes it to `AddItem`.
`clock.UtcNow.UtcDateTime` keeps the stored column as `DateTime`, so the database schema stays the same and no new migration is needed.

## Tests

- `CollectionClockTests`: a fake clock fixes `AddedAt`. Moving the clock forward gives a later time. A null clock throws.
- `ServiceLifetimeTests`: these use the real `AddInfrastructure()`. They check that the singleton is the same instance in every request, the scoped repository is the same within one request and different across requests, and the transient validator is new every time. They also check that a singleton depending on a scoped repository is refused when the container is built.
- `CreateQuoteValidatorTests`: these check the validation rules after they moved.

## What would break this

- If a repository or the DbContext were registered as a singleton (or held by one), one DbContext would be shared by all requests. Its change tracker would mix up data between users, and it isn't thread-safe. `ValidateScopes`/`ValidateOnBuild` now stop the app at startup when this happens.
- If someone wrote `DateTime.UtcNow` again in new code, that code would no longer use `IClock` and its time couldn't be controlled in tests.
- If `IClock` were not registered, the API would fail at startup (`ValidateOnBuild`) instead of only on the add-quote request.
- If `CollectionItem.AddedAt` were changed to `DateTimeOffset`, the database model would change and a new migration would be needed.
