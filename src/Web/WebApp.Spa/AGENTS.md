# WebApp.Spa

React and TypeScript single-page app built with Vite. It is served to the browser by `WebApp.Bff`. It is not a .NET project and is not part of the solution.

Code is split into `app` (composition root), `features/<domain>/<operation>` (slices with a public `index.ts`), and `shared`. Dependencies point from app to features to shared. A slice does not import another slice. The app currently shows one placeholder page.

ESLint (`eslint.config.js`) enforces these boundaries, and `eslint.config.test.ts` covers them. Vitest runs `*.test.ts` in Node and `*.test.tsx` in Chromium, next to the code they test. Coverage must reach 90% of statements, functions and lines and 85% of branches; only `app/main.tsx` is excluded.

Terms: [../../../GLOSSARY.md](../../../GLOSSARY.md)

## Rules

- [Workflow](../../../.rules/workflow.md)
- [Evaluation](../../../.rules/evaluation.md)
- [Maintenance](../../../.rules/maintenance.md)
- [Production](../../../.rules/production.md)
- [Architecture](../../../.rules/architecture.md)