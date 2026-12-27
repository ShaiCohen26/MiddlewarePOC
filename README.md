# MiddlewarePOC

A small command pipeline in C#. It is the first piece of a yard container system that I am rebuilding from memory, as my own code, to learn from. The original was designed by a team I worked on and never reached production.

## The command pipeline

Every command needs the same work around it, such as logging and a check for duplicates. The pipeline does that once, so a handler holds only business steps. A command passes through these steps, from the outside in:

1. **Logging and tracing** records what ran and links it to the message the command came from.
2. **Dead letter** looks at the result on the way out. A command that failed for good goes to the dead-letter topic. A transient failure goes back to the caller, so the message can wait and be tried again.
3. **Duplicate check** skips a message that was already processed.
4. **The handler** does the work and saves it.

Handlers and middlewares return a `Result` instead of throwing. The pipeline has no retry step, because running a whole command again would repeat work that had already succeeded. Retries belong to each outgoing client.

```csharp
services.AddCommandPipeline();
services.AddCommandHandler<DoSomethingImportantCommand, DoSomethingImportantCommandHandler>();
```

The dead-letter topic and the processed messages are kept in memory for now. To run the example and the tests:

```
dotnet run --project MiddlewarePOC
dotnet test
```

## Remembered, new or guessed

Remembered means it was in the original design. New means it was worked out for this rebuild. A guess is not confirmed.

| Part | Status |
| --- | --- |
| Dispatcher, one handler per command, middleware chain | Remembered |
| Only commands go through the pipeline, not queries | Remembered |
| Handlers and middlewares return our own `Result` | Remembered |
| `Result<T>`, for calls that return a value | Guess |
| `IsTransient` on an error | Guess. How the original marked an error as temporary is not remembered. |
| Logging and tracing | Remembered. Being the outermost step is a guess. |
| One dead-letter topic | Remembered |
| Dead-lettering as a pipeline step | New |
| Duplicate check on the message id | Remembered |
| The handler's save writes the processed-message marker | Remembered. The database store that does it is not built yet. |
| Retries on each outgoing client, not in the pipeline | Remembered |
| One call that registers the pipeline for every command | Guess |
| Names of the classes and interfaces added in the rebuild | Guess |

Not built: holding back later messages for a shipment while an earlier one is stuck.
