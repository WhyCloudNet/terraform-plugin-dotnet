# C# style guide

This guide is for anyone who edits this repository, whether a person or a bot. It is self-contained: follow it together with the repository files it names, and you do not need any other style document.

All C# code in this repository, including production code, tests, and samples, follows the rules below. A later change should not restyle code that already follows them.

## General

- Match the surrounding style. Keep code clean, readable, and maintainable, and minimize duplication.
- Do not use `var`. Write the type on the left of a declaration, in production code and in test code.
- Use modern C# features when they make the code better. Examples are pattern matching, collection expressions, file-scoped namespaces, and primary constructors. Do not use a newer feature when it makes the code harder to read.
- Avoid reflection if possible. Use it when it is necessary, or when it makes the code significantly cleaner.
- Avoid inline strings where reasonable. Give a repeated or meaningful literal a named constant, or use a type that already represents the value.
- Use LINQ where it makes the code clearer. Do not use long or nested chains, do not enumerate a sequence more than once, and do not add extra allocations on hot paths.
- Keep methods small enough to test without a host.
- Do not add a comment that restates the code. Do comment a non-obvious invariant.

## Nullability

- Keep nullable enabled. The plugin, annotations, and sample provider projects set `<Nullable>enable</Nullable>`; do not turn it off.
- Do not suppress a null warning with `!` unless the value was just checked and a comment says why the compiler cannot see it.

## Errors and asynchronous code

- No empty `catch`. No catch that logs and continues past a failed operation.
- Asynchronous methods end in `Async` and take a `CancellationToken` when the methods around them do.
- Do not block on async with `.Result` or `.Wait()`.

## Naming and files

- Types, methods, and properties are PascalCase. Interfaces start with `I`.
- Private fields are camelCase with a leading underscore, such as `_logger`. `.editorconfig` suggests this, and StyleCop rule SX1309 reports it as a warning.
- One production type per file, named after the type. Test files may group a fixture.
- Do not add a `Helpers` class. Put the function next to its only caller, or name it for what it does.

## Tests

- Test classes are named for the type they test and end in `_Tests`. Test methods are named `Method_Condition_Expected`.
- In test code, write the type on the left of a declaration and do not nest a target-typed `new()` inside another `new()`.
- JSON in a test is a multi-line raw string literal (`"""`) with indented JSON, or a fixture file, never one line.
- New behavior has a test, or the pull request says why a test is not possible yet.

## Projects, packages, and the SDK

- New code uses the language version that project's target framework already accepts. Every project targets `net11.0`, and no project sets `LangVersion`.
- Do not bump `TargetFramework`, `LangVersion`, or `global.json` in a feature pull request. This repository has no `global.json`; do not add one.
- Do not flip `ImplicitUsings` for a project as a drive-by. Some projects enable it and some do not, so leave each project's setting as it is.
- Prefer the types already used next to the change. Do not introduce a second JSON or YAML library into a project. The repository uses `System.Text.Json` for JSON.
- Do not add a package to solve something the BCL or an existing reference already does. A project that already gets a package through a project reference does not need its own reference to it.
- Pin new package versions to a specific version. Do not use floating versions.
- A package bump that does not change behavior belongs in a dependency pull request, not in a feature branch.
- If a bump fails the build, fix the call site or revert the bump. Do not suppress the warning globally.

## Public API and documentation

- Make public API changes explicit in the pull request. Do not rename a public type because a newer name is nicer.
- Public API follows this project's documentation setting. `Directory.Build.props` sets `GenerateDocumentationFile` to `true`, and the ruleset turns off the missing-documentation warnings (`CS1591` and related), so a public member is not required to have an XML doc comment. Do not strip existing XML docs.

## Secrets

- Secrets never have defaults in source. No API keys, host passwords, or private key paths that point at a developer machine.

## Repository configuration

Follow this repository's `Directory.Build.props`, `.editorconfig`, and StyleCop rules. Warnings are errors. Do not disable a rule to make a change compile.

- `Directory.Build.props` applies `StyleCop.Analyzers` and `StyleCopRules.ruleset` to every project, sets `TreatWarningsAsErrors` to `True`, and sets `GenerateDocumentationFile` to `true`. It adds `stylecop.json` as an additional file; that file has no custom settings.
- `StyleCopRules.ruleset` turns off some StyleCop and documentation rules, including SA1101, SA1200, SA1400, SA1600, and SA1633. It turns off SA1309 and enables SX1309, so private fields start with an underscore.
- `.editorconfig` sets these for C#:
  - File-scoped namespace declarations, as a warning.
  - `using` directives outside the namespace.
  - Four-space indentation, and CRLF line endings.
  - Expression-bodied properties, indexers, accessors, and lambdas are preferred; expression-bodied methods, constructors, operators, and local functions are not.
  - Primary constructors, simple `using` statements, and `System.Threading.Lock` are preferred, as suggestions.
  - Collection expressions, object and collection initializers, coalesce expressions, null propagation, `is null` checks instead of reference equality methods, and simplified boolean expressions are preferred, as suggestions.

## Pull requests

- A pull request builds with the SDK this repository already asks for, leaves warnings as errors, and limits the diff to the issue. The README and CI use the .NET 11 SDK.
- No drive-by rename, no unrelated formatter pass, and no new target framework.
- Build and test from the repository root:

```bash
dotnet build StudioWhy.Terraform.Plugin.slnx --nologo
dotnet test --no-build --filter "Category!=Container&Category!=Vm&Category!=Cloud&Category!=Functional&Category!=Terraform" --nologo
```
