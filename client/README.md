# Atwell Portal

A modern Angular 21 single-page application for the Atwell Unified Platform. This client application provides the user interface for internal business tools.

## Prerequisites

- [Node.js](https://nodejs.org/) (LTS version recommended)
- [Angular CLI](https://angular.io/cli) version 21.x
- npm (comes with Node.js)

## Getting Started

### Installation

Install dependencies:

```bash
npm ci
```

### Development Server

Start the development server:

```bash
ng serve
```

Navigate to `http://localhost:4200/`. The application will automatically reload when you change source files.

## Development Commands

### Building

Production build (optimized):

```bash
ng build
```

Development build (with source maps):

```bash
ng build --configuration development
```

Build output is located in the `dist/` directory.

### Testing

Run tests in watch mode:

```bash
ng test
```

Run tests once (useful after making changes):

```bash
ng test --watch false
```

Headless test run for CI/CD:

```bash
ng test --no-watch --no-progress --browsers=ChromeHeadless
```

### Code Quality

Run ESLint:

```bash
ng lint
```

Format code with Prettier:

```bash
npm run format
```

Check formatting without making changes:

```bash
npm run format:check
```

## Project Structure

```
src/
├── app/
│   ├── components/          # Shared UI components
│   ├── modules/             # Feature modules
│   │   ├── <feature>/
│   │   │   ├── components/  # Feature-specific components
│   │   │   ├── forms/       # Reactive forms
│   │   │   ├── services/    # Business logic and API calls
│   │   │   ├── viewmodels/  # Data transfer objects
│   │   │   ├── views/       # Page-level components
│   │   │   └── *.routes.ts  # Route configuration
│   ├── services/            # Core application services
│   ├── app.routes.ts        # Main routing configuration
│   └── app.ts               # Root component
├── environments/            # Environment-specific config
└── styles.css               # Global styles
```

## Key Technologies

- **Angular 21** - Modern web framework with standalone components
- **TypeScript** - Type-safe JavaScript with strict mode
- **Tailwind CSS 4.x** - Utility-first CSS framework
- **DaisyUI 5.x** - Component library for Tailwind
- **Signals** - Reactive state management
- **Zoneless Change Detection** - Improved performance
- **AG Grid** - Enterprise data tables
- **FullCalendar** - Calendar and scheduling
- **ECharts** - Data visualization
- **XState** - State machines

## Architecture Highlights

### Standalone Components

This application uses Angular's standalone components exclusively (no NgModules). Components are self-contained with their own imports.

### Zoneless Change Detection

The app uses zoneless change detection (`provideZonelessChangeDetection`) for better performance. This means we rely on signals and manual change detection rather than Zone.js.

### Signals for State Management

All reactive state is managed using Angular signals:

- `signal()` for local state
- `computed()` for derived state
- `input()` and `output()` for component inputs/outputs

### Lazy Loading

Feature modules are lazy-loaded via the router for optimal initial load time. Routes use `loadComponent()` or `loadChildren()` to defer loading.

### TypeScript Path Aliases

Import from `app/` instead of relative paths:

```typescript
import { MyService } from 'app/services/my-service';
```

## HTTP and Authentication

- HTTP requests use the credentials interceptor for authentication
- Windows Authentication (Negotiate/Kerberos) with the backend
- Base API URL configured in `src/environments/`

## Styling Guidelines

- Use Tailwind utility classes for styling
- DaisyUI provides themed components
- Avoid component-specific style files
- Global styles in `src/styles.css`
- Prettier automatically sorts Tailwind classes

## Coding Standards

### Component Structure

Components follow a strict organization:

1. Injected services (using `inject()`)
2. Inputs (using `input()`)
3. Outputs (using `output()`)
4. Local variables (prefer signals)

Leave a newline between each group.

### Best Practices

- Use `ChangeDetectionStrategy.OnPush` for all components
- Use native control flow (`@if`, `@for`) instead of structural directives
- Keep components focused on a single responsibility
- Use `readonly` for inputs, outputs, and immutable properties
- Use `protected` for template-only members
- Prefer inline templates for small components
- Use Reactive Forms over Template-driven forms

### Icons

Use the `<app-icon>` component with Google Material Icons names:

```html
<app-icon>home</app-icon> <app-icon>search</app-icon>
```

### Testing

- Write unit tests for all components and services
- Tests should cover main functionality and edge cases
- Run tests after making changes to verify nothing broke
- Use `ng test --watch false` for a quick verification

## Adding a New Feature

1. Create feature directory: `src/app/modules/<feature-name>/`
2. Add subdirectories: `components/`, `services/`, `views/`, `viewmodels/`, `forms/`
3. Create `<feature>.routes.ts` for routing
4. Register routes in `src/app/app.routes.ts`
5. Add navigation item via `NavigationService` if needed
6. Write unit tests for new components

## Environment Configuration

Environment files in `src/environments/`:

- `environment.ts` - Production configuration
- `environment.development.ts` - Development configuration

The build process automatically replaces the environment file based on the configuration.

## Troubleshooting

### Port Already in Use

If port 4200 is in use, specify a different port:

```bash
ng serve --port 4201
```

### Tests Failing After Update

Clear test cache and reinstall:

```bash
npm ci
ng test --watch false
```

### Build Errors

Clear build cache:

```bash
rm -rf .angular
ng build
```

## Contributing

- Follow the coding standards in `AGENTS.md`
- Run `npm run format` before committing
- Ensure `ng lint` passes
- Run tests with `ng test --watch false`
- Keep commits focused and write clear commit messages

## Additional Resources

- [Angular Documentation](https://angular.io/docs)
- [Angular CLI Documentation](https://angular.io/cli)
- [Tailwind CSS Documentation](https://tailwindcss.com/docs)
- [DaisyUI Components](https://daisyui.com/components/)
- [AG Grid Angular](https://www.ag-grid.com/angular-data-grid/)

For detailed architecture information and AI coding assistance, use `AGENTS.md` as the authoritative guidance. `CLAUDE.md` and `GEMINI.md` are compatibility entry points that should stay aligned to it.
