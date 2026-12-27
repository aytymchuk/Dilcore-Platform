# Conditions

Applies to C# in `src/` and `tests/`, and to the TypeScript in `src/Web/WebApp.Spa`.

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