# Production code

Applies to C# in `src/` and `tests/`. The [Conditions](#conditions) section also applies to the TypeScript in `src/Web/WebApp.Spa`. Test-specific HOW lives in [testing.md](testing.md). Layering lives in [architecture.md](architecture.md). Whitespace rules below apply to every text file in the repository.

## Early returns

Prefer guard clauses over nesting. Return from the block, so that no `else` is needed.

## Conditions

Write conditions so that they read forwards.

- **State the condition positively.** Do not start an `if`, `while`, or ternary with a negation (`!x`, `!=`, `is not`). Test what is true: `isAllowed`, `is null`, `is { } value`, `== 0`.
- **Keep the block short.** The `if` block holds the shorter branch, and the longer path follows it at the lower indentation. A bare `return;` does not count towards the length.
- **When the short branch is the negative case, give it a positive name**, such as `LacksClient`, `IsCurrent`, or `isSignedOut`, and guard on that. A negation may stay inside the definition of such a name.
- **When both branches are short, put the positive case in the block.**
- **Avoid `else`.** Return from the block, or move the choice into a method that returns.

Do this:

```csharp
if (isAllowed(request))
{
    return await next(context);
}

return Results.StatusCode(StatusCodes.Status403Forbidden);
```

Not this:

```csharp
if (!isAllowed(request))
{
    return Results.StatusCode(StatusCodes.Status403Forbidden);
}

return await next(context);
```

A guard that leaves early stays short and positive:

```csharp
if (command is null)
{
    return Result.Fail("The command is missing.");
}
```

## Braces

Use braces for every `if`/`else`/`for`/`foreach`/`while`, including single-line bodies. Put braces on their own lines. Do not write `if (x > 0) return x;` or `if (x > 0) { return x; }`.

## Readable conditions

Do not mix several concerns and inline calls in one `if`. Compute helper booleans, then use simple guards.

## Logical spacing

Separate validation, command or DTO construction, mapping, and persistence with blank lines. Do not pad the start or end of a block with empty lines.

## Whitespace

Do not leave trailing spaces or tabs. Do not end a text file with a newline or extra blank lines. `.editorconfig` sets `trim_trailing_whitespace = true` and `insert_final_newline = false` for every file, including Markdown. The exception is the CSS, HTML, JavaScript, JSON and TypeScript files in `src/Web/WebApp.Spa`: Prettier and npm end them with one newline, and `tools/check-whitespace.py` allows it.

## Usings

Each C# project keeps frequently used usings in `Usings.cs` at the project root. A using is frequent when it appears in at least half of that project's C# files and in at least two files. Declare those usings as `global using` in `Usings.cs`. Do not repeat a global using in individual files. Keep file-specific usings in the file that needs them.

Do not put SDK implicit usings in `Usings.cs`. Do not put usings already imported by `tests/Directory.Build.props` in a test project's `Usings.cs`. Razor markup usings stay in `_Imports.razor`.

## DRY and small methods

Reuse existing methods, extensions, helpers, and behaviors. Do not copy validation, mapping, or query logic. Each method does one thing. Methods, constructors, and local functions must be at most 20 lines, excluding attributes. Aim for about 10 lines and extract named helpers for sub-steps.

A method body is nesting depth 0. One control-flow block is allowed. A block inside that block must move to another method. Count `if`/`else`/`for`/`foreach`/`while`/`switch`/`try`/`catch`/`using`. `else`, `catch`, and `finally` stay at the same depth as their parent `if` or `try`.

A file may declare only one class, record, struct, interface, or enum. Nested helper types belong in their own files.

A lambda or anonymous method body may contain only a simple condition or an object, collection, or `with` initializer. Conditions and initializers may span multiple lines. Any other logic, including one-line projections, mapping calls, assignments, and extra statements, must move to a named method or local function. Lambdas converted to `Expression<TDelegate>` are exempt because FluentValidation, AutoMapper, MongoDB, and Moq setup APIs require expression trees.

## Naming and members

- Private fields: `_camelCase`
- Properties: `PascalCase`
- Methods that return `Task`, `Task<T>`, `ValueTask`, or `ValueTask<T>`: suffix `Async`, except framework or test names that cannot be renamed: MediatR `Handle`, Orleans `Invoke` and `ReceiveReminder`, and NUnit tests named `Method_Scenario_ExpectedResult`
- Pass `CancellationToken` when nested async calls accept one
- No magic strings or numbers; put them in a `static` constants class
- Do not mark classes `sealed` unless sealing is required
- Prefer records for domain entities and DTOs when the existing layer already uses them
- Contracts DTOs follow the Contracts section below, including unsealed classes with get/set properties

Member order: constants, private static fields, private readonly fields, internal properties, public properties, public methods, internal methods, private methods, then remaining static members.

## Logging

Do not call `ILogger.Log*` directly. Add `[LoggerMessage]` methods on a partial `LoggerExtensions` class in the project and call those methods. Include the exception argument on error logs.

## Configuration keys

Keep existing configuration section names, keys, and environment-variable names stable. Do not rename, move, or replace a deployed key unless the user explicitly asks. Add a new key only when the current key cannot express the needed setting. When a key must change, update the API, tests, and configuration docs in the same change and call out the break.

The API host reads MongoDB from `MongoDbSettings:ConnectionString`. Do not switch that setting to `ConnectionStrings:MongoDb` or another section.

## Project files

Keep `.csproj` files minimal. Inherit `TargetFramework`, `ImplicitUsings`, `Nullable`, `Deterministic`, and `RootNamespace` from `Directory.Build.props`. Put package versions only in `Directory.Packages.props`. Test projects inherit common packages and NUnit usings from `tests/Directory.Build.props`. Project-wide C# usings belong in `Usings.cs`, not in the `.csproj`. Do not add a package version on `PackageReference`. Ask before adding a new package.

## Contracts

`*.Contracts` projects contain API DTOs and FluentValidation validators only. DTOs use the `Dto` suffix, public get/set properties, and no behavior. Do not use `init` accessors. Do not reference Domain. If a limit must match Domain, duplicate it in a self-contained helper such as `ValidationConstants`. Organize by feature and operation.

## Results and validation

Handlers and grains return `Result` or `Result<T>`. Map failures to HTTP with the existing Results API extensions. Validate request DTOs with FluentValidation and the Minimal API validation filter. Do not wrap grain calls in try/catch for infrastructure exceptions; `LoggingBehavior` logs and rethrows.