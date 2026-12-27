# MiddlewarePOC

A small command pipeline in C#. It is the first piece of a yard container system that I am rebuilding from memory, as my own code, to learn from. The original was designed by a team I worked on and never reached production.

## The command pipeline

`CommandDispatcher` finds the one handler for a command and wraps the registered middlewares around it. The first middleware registered is the outermost. A middleware can act before and after the handler, change the command, or stop it by not calling `next`. An exception goes back to the caller.

```csharp
services.AddCommandPipeline();
services.AddCommandHandler<DoSomethingImportantCommand, DoSomethingImportantCommandHandler>();
```

To run the example and the tests:

```
dotnet run --project MiddlewarePOC
dotnet test
```

## Recalled or guessed

| Part | Status |
| --- | --- |
| Dispatcher, one handler per command, middleware chain | From my 2023 commits here. Not yet confirmed as the original's design. |
| Logging middleware | From my 2023 commits here. Not yet confirmed as the original's design. |
| One call that registers the pipeline for every command | A guess, added in the rebuild |
| Other middlewares, such as validation or transactions | Not recalled yet, so not built |
