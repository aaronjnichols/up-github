# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

@AGENTS.md

## Development Commands

### Development Server
```bash
ng serve
```
Runs the development server at `http://localhost:4200/`

### Build
```bash
ng build
```
Production build (default configuration)

```bash
ng build --configuration development
```
Development build with source maps and no optimization

### Testing
```bash
ng test
```
Run tests in watch mode with Vitest

```bash
ng test --watch=false
```
Run tests once without watch mode (use this after making component changes)

```bash
npm run test:coverage
```
Run tests with coverage report (generates HTML report in `coverage/` directory)

```bash
npm run test:ui
```
Run tests with Vitest UI (interactive browser-based test runner)

### Linting & Formatting
```bash
ng lint
```
Run ESLint on TypeScript and HTML files

```bash
npm run format
```
Format all TypeScript, HTML, CSS, and SCSS files with Prettier

```bash
npm run format:check
```
Check if files are formatted correctly without writing changes

## Architecture

### Application Structure

This is an Angular 21 application using:
- **Zoneless change detection** (`provideZonelessChangeDetection`)
- **Standalone components** (no NgModules)
- **Signals** for state management
- **Lazy loading** for feature modules
- **TypeScript path aliases** with `baseUrl: "./src"` for clean imports

### Routing Architecture

The app uses a hybrid routing approach:
- **IFrame-based routes**: Legacy applications are loaded via `IFrameRenderer` component
- **Native Angular routes**: Modern features use lazy-loaded Angular components/modules
- **Module-based routes**: Feature modules (e.g., `pto`, `project-folder-creator`, `document-processor`) define their own route configurations exported as `*Routes`

Main routes are defined in `src/app/app.routes.ts`. Feature modules define child routes in their respective `*.routes.ts` files.

### Module Organization

Feature modules follow this structure:
```
modules/
  <feature-name>/
    components/       - Feature-specific UI components
    forms/           - Reactive forms
    services/        - Business logic and API communication
    viewmodels/      - Data transfer objects and domain models
    views/           - Page-level components
    <feature>.routes.ts - Route configuration
```

### Key Services

- **NavigationService** (`app/services/navigation-service.ts`): Manages navigation routes and sidebar navigation items
- **CurrentUserService** (`app/services/current-user/current-user-service.ts`): User authentication and profile data
- **ThemeSwitcher** (`app/services/theme-switcher/theme-switcher.ts`): Dark/light theme management
- **CacheService** (`app/services/cache/cache-service.ts`): Client-side caching
- **LoggingService** (`app/services/logging/logging-service.ts`): Application logging

### Component Architecture

- Root component (`app.ts`) contains a drawer navigation and router outlet
- The drawer navigation (`Drawer` component) displays navigation items fetched from `NavigationService`
- Router outlet renders the active route's component
- Feature views are lazy-loaded via `loadComponent()` or `loadChildren()`

### Environment Configuration

Environment-specific settings are in `src/environments/`:
- `environment.ts` - Production (default)
- `environment.development.ts` - Development (replaced via `fileReplacements` in angular.json)

API base URL is configured in environment files.

### HTTP Configuration

- Uses `provideHttpClient()` with `credentialsInterceptor` for API authentication
- Credentials interceptor (`app/services/credentials-interceptor.ts`) handles authentication headers
- All HTTP requests automatically include credentials

### TypeScript Configuration

- **Strict mode enabled** with comprehensive type checking
- **Path aliases**: Import from `app/` instead of relative paths (e.g., `import { Foo } from 'app/services/foo'`)
- Uses `baseUrl: "./src"` for clean imports
- ESLint enforces:
  - Component selector prefix: `app-` (kebab-case)
  - Directive selector prefix: `app` (camelCase)
  - Type definitions using `type` instead of `interface`

### Styling

- **Tailwind CSS 4.x** for utility-first styling
- **DaisyUI 5.x** for component themes
- Global styles in `src/styles.css`
- Prettier plugin automatically sorts Tailwind classes
- Component styles discouraged (use inline templates with Tailwind classes)

### Third-Party Libraries

- **AG Grid** (`ag-grid-angular`): Data tables
- **FullCalendar** (`@fullcalendar/angular`): Calendar views
- **ECharts** (`echarts`): Data visualization
- **XState** (`xstate`): State machines
- **PDF.js** (`pdfjs-dist`): PDF rendering
- **Highlight.js** (`ngx-highlightjs`): Code syntax highlighting
- **date-fns**: Date manipulation
- **Driver.js**: Interactive product tours

### Testing

- Uses Vitest 4.x with jsdom for DOM emulation
- Unit tests located alongside components as `*.spec.ts`
- Tests run in Node.js environment (5x faster than browser-based Karma)
- Run tests: `npm test` (watch mode) or `npm run test-no-watch` (CI mode)
- Coverage thresholds configured: 50% lines/functions/statements, 40% branches
- Watch mode enabled by default in interactive terminals
- Parallel test execution with thread pool (1-4 threads)
- All tests executed through Angular CLI's `@angular/build:unit-test` builder

### Code Quality Tools

- **ESLint**: Linting with Angular, TypeScript recommended configs
- **Prettier**: Code formatting with plugins for:
  - Import organization
  - Tailwind class sorting
  - Angular template formatting
- Print width: 100 characters
- Single quotes preferred
