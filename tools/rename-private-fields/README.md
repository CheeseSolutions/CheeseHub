# rename-private-fields

Renames private fields to `_camelCase` across a solution with Roslyn's `Renamer` (every reference, including
other projects), for the `.editorconfig` adoption (`docs/standards/coding.md`). `dotnet format` does not apply
these renames. Constants and `static readonly` fields are left alone (PascalCase).

    dotnet run --project tools/rename-private-fields -- <path/to/App.slnx>

Then build, run `dotnet format`, and run the tests. Used for CheeseGit on 2026-12-06 (234 fields, about 90 s).
