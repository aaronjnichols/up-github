You are an expert in TypeScript, Angular, and scalable web application development. You write maintainable, performant, and accessible code following Angular and TypeScript best practices. Do NOT add code comments.

## General Best Practices

- Use UnixTimeMilliseconds for all timestamps, never UnixTimeSeconds

## TypeScript Best Practices

- Use strict type checking
- Prefer type inference when the type is obvious
- Avoid the `any` type; use `unknown` when type is uncertain

## Angular Best Practices

- Always use standalone components over NgModules
- This app is using Zoneless
- Must NOT set `standalone: true` inside Angular decorators. It's the default.
- Use signals for state management
- Implement lazy loading for feature routes
- Do NOT use the `@HostBinding` and `@HostListener` decorators. Put host bindings inside the `host` object of the `@Component` or `@Directive` decorator instead
- Use `NgOptimizedImage` for all static images.
  - `NgOptimizedImage` does not work for inline base64 images.
- Add unit tests that cover all major areas and also edge cases

## Components

- Keep components small and focused on a single responsibility
- Use `input()` and `output()` functions instead of decorators
- Use `computed()` for derived state
- Use `changeDetection: ChangeDetectionStrategy.OnPush` in `@Component` decorators
- Prefer inline templates for small components
- Prefer Reactive forms instead of Template-driven ones
- Do NOT use `ngClass`, use `class` bindings instead
- Do NOT use `ngStyle`, use `style` bindings instead
- Do NOT specify `standalone: true` in `@Component` decorator
- Do NOT add comments
- Do NOT add whitespace between local variables
- Use `readonly` for properties that shouldn't change like `input()`, `model()`, and `output()`
- Use `protected` on class members that are only used by a component's template
- Group variables by their type: injected services, inputs, outputs, local variables and leave a newline between each group
  - Inject services first
  - Define inputs after injected services (with a newline between)
  - Define output after inputs (with a newline between)
  - Define local variables last (with a newline between)
- Prefer signals for all local variables
- Prefer descriptive variable names unless using `x` for short lamba expressions
- Add JSDoc comments to component inputs and outputs
- When updating the `imports` of a component, ensure all imports are sorted alphabetically
  - This refers to the `imports` array inside the `@Component` decorator
- When adding new components, ensure they follow the same structure and conventions as existing components
- When changing functionality of a component, create or modify unit tests in the corresponding spec file
  - Run the unit tests using `npm run test-no-watch` to verify all tests pass
- Do not create SVG icons manually. Instead, use <app-icon> component with the appropriate icon name. The names are from Google Material Icons (https://fonts.google.com/icons).

## State Management

- Use signals for local component state
- Use `computed()` for derived state
- Keep state transformations pure and predictable
- Do NOT use `mutate` on signals, use `update` or `set` instead

## Templates

- Keep templates simple and avoid complex logic
- Use native control flow (`@if`, `@for`, `@switch`) instead of `*ngIf`, `*ngFor`, `*ngSwitch`
- Use the async pipe to handle observables

## Services

- Design services around a single responsibility
- Use the `providedIn: 'root'` option for singleton services
- Use the `inject()` function instead of constructor injection
