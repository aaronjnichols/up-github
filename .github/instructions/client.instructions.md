---
applyTo: "client/**/*"
---

Use `client/AGENTS.md` as the authoritative client guidance.

Key client rules to preserve:
- Angular 21 standalone components only
- zoneless change detection
- signals for state management
- no code comments
- use `<app-icon>` instead of custom SVG icons
- run `npm run test-no-watch` after meaningful client behavior changes

Prefer the existing client command surface:
- `npm run format`
- `npm run lint`
- `npm run test-no-watch`
- `npm run test:e2e`

If you are working in a GitHub-hosted Copilot agent session, prefer cross-platform commands and avoid assuming access to local-only services.
