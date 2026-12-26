# Workflow

Canonical HOW for every coding task. AGENTS.md files describe WHAT and WHY. This file and the other `.rules/` files describe HOW.

## Ask first

Whenever uncertainty remains, stop before acting. Explain the uncertainty, ask a focused question, and wait for an answer.

This applies to requirements, business meaning, architecture choices, dependency changes, failed evaluation, blocked checks, and conflicting guidance. Do not guess, pick a default that changes behavior, or continue past an unresolved question.

## Selective context

Load only the context needed for the current task:

1. Read the root `AGENTS.md`.
2. Read `src/AGENTS.md` or `tests/AGENTS.md` only when the task touches that tree.
3. Read the `AGENTS.md` of each affected project directory.
4. Follow a dependency's `AGENTS.md` only when the change crosses that boundary.
5. Look up individual entries in `GLOSSARY.md`. Do not load the whole glossary or the whole guide tree.

If a client does not load nested `AGENTS.md` or `.rules/` automatically, open those files explicitly.

## Change cycle

Every code change follows **plan → implement → evaluate → fix and re-evaluate**.

1. **Plan.** State acceptance criteria, affected projects, and the tests that will prove the change. Identify uncertainty and ask first.
2. **Implement.** For behavior changes and bug fixes, follow TDD in [testing.md](testing.md): write a failing test, confirm the intended failure, implement the minimum change, then refactor while green.
3. **Evaluate.** Run the checks in [evaluation.md](evaluation.md). Evaluation is mandatory for every code change, including refactors and test-only edits.
4. **Fix and re-evaluate.** If evaluation fails, fix the cause and repeat the affected checks. Do not report completion while checks fail or remain blocked.

Refactors and test-only edits still need a plan, evaluation, and a documentation check. They do not skip evaluation.

## Scope

Change only what the task requires. Reuse existing helpers, behaviors, and tests. Do not add adjacent features, extra packages, or unrelated cleanup.
