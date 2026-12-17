# StockFlow

Retail inventory and supplier payment app. Monorepo: Angular web, .NET BFF, Inventory and Payment microservices. Portfolio project: keep it small, no extra infrastructure. `PROMPT.md` is the full spec; this file summarises the rules.

Reference repos (copy their patterns): `Khumozin/banking-system-ui` (Angular), `Khumozin/ngrx-brands` (Vitest), `Khumozin/project-management-system` (.NET), `Khumozin/workflow-templates` (CI), `Khumozin/news-api-gitops-config` (GitOps).

## Layout
- `apps/web` Angular 22, zoneless, Spartan UI in `libs/ui`, Tailwind v4, TanStack Query/Table, Vitest.
- `services/bff`, `services/inventory/*`, `services/payment/*` .NET (`net10.0`). Layers: API -> Application + Infrastructure, Infrastructure -> Application, Application -> Domain.
- `tests/{Bff,Inventory,Payment}.Tests` xUnit + NSubstitute.
- `../stockflow-gitops-config` separate repo, plain YAML, Argo CD. Manifests never live here.

## Scope limits
No Kafka, RabbitMQ, Redis, CloudFront, EKS, RDS, NgRx, AutoMapper, YARP, generic repository, Unit of Work, event sourcing, extra services. Ask before adding any dependency not in PROMPT.md. MediatR pinned to `12.5.0`. System.Text.Json only.

## Angular rules
- Strict TS. No `any` (use `unknown`). Standalone only, never write `standalone: true`.
- Zoneless. OnPush is the Angular 22 default: do NOT set `changeDetection` explicitly. `apps/web/CLAUDE.md` is authoritative for Angular and wins over PROMPT.md on conflicts.
- `inject()` only. `input()`, `input.required()`, `output()`, `computed()`. No `@HostBinding`/`@HostListener`: use `host: {}`.
- No `ngClass`/`ngStyle`. No signal `mutate`. `@if/@for/@switch` only.
- Lazy load every feature route. Routed and dialog components: `export default class`. Route files: `export default PRODUCTS_ROUTES`.
- Files without type suffix: `products.ts`, `product-form.ts`, `products-service.ts`, `product.model.ts`, `stock-level-pipe.ts`. Classes: `Products`, `ProductsService`. Selector prefix `app-`.
- Inline `template` and `styles: ''`. Layout classes in `host: { class }`. Template members `protected`; injected/internal `private readonly _x`; services use `readonly #http = inject(HttpClient)`.
- Singleton services use the `@Service` decorator (Angular 22), not `@Injectable({ providedIn: 'root' })`. Data services return `Promise<T>` via `lastValueFrom`, pipe `catchError` to `new Error(e.error.errorMessage)`, JSDoc on public methods.
- Server state: TanStack Query. Lists extend `BaseEntityList<T>`. Dialogs extend `BaseAddDialog<T>`/`BaseEditDialog<T>`. Forms: reactive forms with `NonNullableFormBuilder` (Spartan dialogs/sub-form pattern), sub-form with `ControlContainer` pattern.
- Spartan helm in `libs/ui`, alias `@spartan-ng/helm/<component>`, import via `Hlm*Imports`. Check https://spartan.ng/components before using a component.
- Runtime config `public/config.json` via `provideAppInitializer`; `baseUrlInterceptor` prefixes BFF URL. No `environment.ts` for API URLs. No secrets in the frontend. No tokens in localStorage.
- Money `Intl.NumberFormat('en-ZA', {style:'currency', currency:'ZAR'})`; dates `en-ZA`, 24h.
- Prettier: printWidth 100, singleQuote, tailwind plugin with `hlm`, `cva`.

## .NET rules
- `Nullable` and `ImplicitUsings` enabled. Private fields `_camelCase`, constructor assignment, no primary constructors.
- Entities inherit `BaseDomainEntity` (`Id`, `CreatedAt`, `UpdatedAt`).
- Application folders: `Contracts/Infrastructure`, `DTOs` (+`Validators`), `Exceptions`, `Features/Commands|Queries/{Requests,Handlers}`, `Mappings`, `Responses`. DTO suffix uppercase (`ProductDTO`). Commands `<Verb><Entity>Command`; queries `Get<Entity>ListRequest`/`DetailRequest`.
- Mapping: static extension methods, no AutoMapper.
- Validation: FluentValidation, shared `I<Entity>DTOValidator` via `Include`. Create returns failed `BaseCommandResponse`; update/delete/adjust throw `ValidationException`.
- `ExceptionMiddleware` first in pipeline: 400 Bad/Validation, 404 NotFound, 409 Conflict, 500 generic (log, never leak). Body `ErrorDetails { ErrorType, ErrorMessage, Errors }` camelCase. BFF passes downstream errors through unchanged.
- Thin controllers, `IMediator` only. `/health/live`, `/health/ready`. `.http` file per API. Config via env vars (`Section__Key`); secrets via `/vault/secrets/appsettings.Secrets.json` (optional JSON file). No secrets in `appsettings*.json`.
- One typed repository per aggregate. Conditional writes for stock; `TransactWriteItems` for quantity + movement.
- BFF CORS: configured origins only.

## Images (S3) and payments
- Store object key only, presigned URLs generated on read. PUT URL 5 min, GET 15 min. MinIO locally.
- `IPaymentProvider` with `StitchPaymentProvider` and `MockPaymentProvider` selected by `Payments:Provider`. Never trust browser redirect. Verify webhooks, idempotent. Never claim a real Stitch transaction when mocked.

## Testing
- Vitest: explicit imports, `provideZonelessChangeDetection()`, `HttpTestingController` + `httpMock.verify()`, names start with "should", spec next to source.
- xUnit: handlers with NSubstitute, validators with `TestValidate`, `WebApplicationFactory` for auth/middleware, DynamoDB Local for repository tests. Names `MethodOrHandler_Scenario_ExpectedResult`. No tests for coverage's sake.

## Workflow
- Conventional commits (semantic-release). One shared semver tag for all four images.
- Build, test, fix, update docs after each feature. No placeholder implementations; mock where credentials are missing.
- Never commit secrets. Ports: web 8080, BFF 5001, Inventory 5002, Payment 5003, MinIO 9000/9001, Angular dev 4200.
