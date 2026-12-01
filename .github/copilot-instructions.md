# Copilot instructions for CyqwelTest

## Solution overview
- `CyqwelTest.slnx` contains two projects targeting **.NET 11** (C# 14, nullable enabled, implicit usings):
  - `Cyqwel.Library`: a library.
  - `Cyqwel.Library.Tests` : a unit test for `Cyqwel.Library`
  - `CyqwelTest`: a tool using `Cyqwel.Library`.

## Command line options (both projects)


## Architecture and conventions


## Logging (important for MCP)
- Use **Serilog** through `Microsoft.Extensions.Logging` abstractions (`ILogger<T>` injected by DI). Do not use `Serilog.Log` static calls in application code.

## Configuration
- `appsettings.json` is copied to the output directory (`CopyToOutputDirectory`).
- `skills` directory is copied to the output directory (`CopyToOutputDirectory`).

## Code style
- Follow the existing style: file-scoped or block namespaces as already used in each file, 4 spaces indentation, `var` when the type is obvious, `PascalCase` for public members, `_camelCase` for private fields.
- Make minimal, focused changes. Do not reformat unrelated code.
- Add comments only to explain non-obvious decisions.
- Write all generated code documentation (XML doc comments, README/docs files) and all code comments in **English**, even when the conversation with the user is in another language.

## Build and test
- Build: `dotnet build CyqwelTest.slnx`.
