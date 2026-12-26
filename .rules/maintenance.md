# Documentation maintenance

On every change, decide whether responsibilities, terminology, or engineering conventions changed. Update only the affected files.

## When to update

- `AGENTS.md`: a project's purpose, boundaries, key types, consumers, or test coverage changed.
- `GLOSSARY.md`: a business term, alias, or meaning changed. The glossary holds users, roles, actions, and entities only. Technical names belong in the matching `AGENTS.md` or `.rules/` file.
- `.rules/`: an engineering convention changed. Update the canonical `.rules/` file. Keep Cursor and Claude adapters as loaders for that file.
- New `.csproj`: add `AGENTS.md` in that project directory.
- Moved or removed project: move or delete its `AGENTS.md` and fix references.

## What not to do

- Do not copy HOW instructions into `AGENTS.md`.
- Do not duplicate glossary definitions in guides.
- Do not put technical or engineering terms in `GLOSSARY.md`.
- Do not rewrite unrelated guides.
- Do not add a permanent generator or CI job for these files unless asked.

## Evaluation

Documentation consistency is part of [evaluation.md](evaluation.md). If the code change altered WHAT or WHY and the matching guide or glossary entry was left stale, evaluation failed.
