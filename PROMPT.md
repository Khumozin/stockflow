# StockFlow - Claude Code Master Implementation Prompt

## 1. Project overview

Build StockFlow, a minimal retail inventory and supplier payment management application.

The objective is to demonstrate senior-level software engineering capabilities through a small, functional application covering:

- Angular frontend engineering.
- Backend-for-Frontend (BFF) architecture.
- Microservices architecture with Clean Architecture inside each service.
- JWT authentication and authorization.
- AWS managed services.
- Stitch payment integration.
- Docker and Kubernetes.
- CI/CD and GitOps.

This is a portfolio project. Prioritise simplicity, working functionality, clean architecture and maintainability.

Do not introduce unnecessary infrastructure or abstractions.

The code must follow the author's established conventions, described in section 9 (Coding conventions). These conventions come from his existing repositories:
- https://github.com/Khumozin/banking-system-ui (primary reference for Angular)
- https://github.com/Khumozin/ngrx-brands (reference for Vitest test style)
- https://github.com/Khumozin/project-management-system (reference for .NET service layout)
- https://github.com/Khumozin/workflow-templates (reusable GitHub Actions workflows; StockFlow's CI calls these)
- https://github.com/Khumozin/news-api-gitops-config (reference for the GitOps repo layout, Argo CD Application, cert-manager, Ingress and Vault injection)

If anything in this prompt is unclear, read those repositories and copy their patterns rather than inventing new ones. Where section 9 deliberately deviates from those repositories, follow section 9.

## 2. Technology stack

### Frontend
- Angular 22+
- TypeScript (strict mode)
- Zoneless change detection (`provideZonelessChangeDetection()`)
- Spartan UI (helm components generated into `libs/ui`, brain primitives from `@spartan-ng/brain`)
- Tailwind CSS v4 via `@tailwindcss/postcss`
- Angular Signals
- Reactive Forms with `NonNullableFormBuilder`
- Standalone components
- Modern Angular control flow (@if, @for, @switch)
- TanStack Angular Query (`@tanstack/angular-query-experimental`) for server state
- TanStack Angular Table (`@tanstack/angular-table`) for data tables
- `@ng-icons/core` with `@ng-icons/lucide` for icons
- `ngx-sonner` for toasts (via Spartan Sonner)
- Vitest for unit testing
- Prettier with `prettier-plugin-tailwindcss`

Why TanStack Query and Table: they are the author's standard tools for server state and tables. Query handles caching, loading and error state, and invalidation after mutations, which would otherwise be hand-written with signals in every feature. Table powers sorting, filtering and pagination on every list page.

### Backend
- .NET 8+
- ASP.NET Core Web API with controllers
- C#
- AWS SDK for .NET (`AWSSDK.DynamoDBv2`, `AWSSDK.Extensions.NETCore.Setup`)
- MediatR pinned to `12.5.0` (the last Apache 2.0 release; 13+ requires a license key)
- FluentValidation
- Swashbuckle (Swagger in Development only)
- System.Text.Json (do not add Newtonsoft.Json)
- xUnit for testing, NSubstitute for mocking

Do not use AutoMapper. Use explicit mapping extension methods instead (see section 9).

### AWS
- Amazon S3: Product image storage (private bucket).
- Amazon Cognito: User authentication.
- Amazon DynamoDB: Application persistence.

Do not use CloudFront. Avoid EC2, RDS, Lambda, API Gateway and EKS.

The Angular app is not hosted on AWS. It runs on the k3s homelab as a container (see section 11).

The homelab has no IAM roles for service accounts, so the Inventory and Payment services use a dedicated IAM user per service with least-privilege policies (scoped to their own DynamoDB tables, and for Inventory, the images bucket). Store the access keys in Vault, never in config files or container images.

### Infrastructure
- Docker
- Docker Compose for local development
- Kubernetes
- Existing k3s homelab
- Argo CD
- HashiCorp Vault (agent injector) for secrets
- cert-manager with the existing `cloudflare-clusterissuer` ClusterIssuer for TLS
- Traefik (k3s default) as the Ingress controller
- GitHub Actions, using the reusable workflows in `Khumozin/workflow-templates`
- semantic-release for versioning (conventional commits)
- Docker Hub for container images (`khumo/stockflow-*`)
- Cloudflare for DNS.

### Payments
- Stitch API
- Sandbox environment where available.
- Mock payment provider for local development.

## 3. Architecture

Use a microservices architecture with one BFF and two independently deployable microservices.

### Angular application

Responsible for:
- Login and registration.
- Dashboard.
- Product management.
- Supplier management.
- Inventory management.
- Supplier payments.
- Transaction history.

Angular communicates exclusively with the BFF.

### StockFlow.Bff

Single ASP.NET Core project.

Responsibilities:
- Frontend-facing REST API.
- Cognito JWT validation.
- Authorization.
- Request validation.
- Aggregating responses from microservices.
- Service-to-service communication using typed `HttpClient` clients (one per downstream service).
- Consistent API responses.
- Error handling.

Do not put business logic or persistence logic inside the BFF. Do not use YARP; the BFF has real aggregation endpoints and plain typed clients are simpler.

### StockFlow.Inventory

Independent microservice split into Clean Architecture layers (API, Application, Domain, Infrastructure).

Responsibilities:
- Product management.
- Supplier management.
- Stock adjustments.
- Stock movement history.
- Inventory statistics.
- Product images in S3.

Owns its DynamoDB tables and the product images bucket.

### StockFlow.Payment

Independent microservice split into Clean Architecture layers (API, Application, Domain, Infrastructure).

Responsibilities:
- Initiate supplier payments.
- Integrate with Stitch.
- Receive Stitch webhooks.
- Verify payment status.
- Maintain payment transaction history.

Owns its DynamoDB tables.

### Communication

- Angular -> BFF using HTTPS.
- BFF -> Inventory Service using internal Kubernetes service DNS.
- BFF -> Payment Service using internal Kubernetes service DNS.
- Stitch -> Payment Service webhook endpoint.

Do not introduce Kafka, RabbitMQ, Redis, service mesh or event streaming.

Use synchronous HTTP communication for this project.

## 4. Authentication and authorization

Use Amazon Cognito User Pools.

Implement:
- User registration.
- Login.
- Logout.
- Access token handling.
- Token refresh.
- Role-based authorization.

Use OAuth 2.0 Authorization Code Flow with PKCE.

Angular must not contain AWS credentials or Stitch secrets.

The BFF must validate Cognito access tokens using Cognito's JWKS endpoint.

Microservices must independently enforce authorization and trust only authenticated service requests from the BFF.

Use secure token handling and avoid storing sensitive tokens in localStorage.

Create two roles (Cognito groups):
- Admin
- Staff

Admin:
- Manage products.
- Manage suppliers.
- Adjust stock.
- Initiate payments.
- View transactions.

Staff:
- View products.
- View inventory.
- Record permitted stock movements.

On the frontend, implement auth as functional pieces in `core/auth`: an `AuthService` holding the session in signals, a functional `authInterceptor` (`HttpInterceptorFn`), and functional route guards (`CanActivateFn`) for authentication and role checks.

## 5. DynamoDB data model

Use separate tables per service.

Inventory service:
- StockFlow-Products
- StockFlow-Suppliers
- StockFlow-StockMovements

Payment service:
- StockFlow-Payments

Use on-demand capacity.

Define partition keys, sort keys and required secondary indexes based on actual query patterns.

Use strongly typed DynamoDB entities and one typed repository per aggregate (`IProductRepository`, `ISupplierRepository`, `IStockMovementRepository`, `IPaymentRepository`).

Do not create a generic repository or a Unit of Work. DynamoDB has no change tracker, so these add nothing here.

Use conditional writes for stock adjustments to prevent concurrent updates from silently overwriting one another.

Use atomic transactions (`TransactWriteItems`) where appropriate, for example updating a product's quantity and writing its stock movement record together.

## 6. Product images (S3)

Use one private S3 bucket, `stockflow-product-images`, owned by the Inventory service. Block all public access. No CloudFront.

Upload flow:
1. Admin picks an image in the product dialog. Angular validates type (JPEG, PNG, WebP) and size (max 2 MB) before uploading.
2. Angular asks the BFF for an upload URL: `POST /api/products/{id}/image/upload-url` with the content type and size.
3. The BFF forwards to the Inventory service, which validates the request again and returns a presigned `PUT` URL (5 minute expiry) and an object key of the form `products/{productId}/{guid}.{ext}`. The presigned URL is locked to the declared content type.
4. Angular uploads the file directly to S3 with that URL. The file never passes through the BFF.
5. Angular calls `PUT /api/products/{id}/image` with the object key. The Inventory service checks the object exists (`HeadObject`) and that its size and content type are allowed, then saves the key on the product and deletes the previous image if there was one.

Read flow:
- Product responses include `imageUrl`, a presigned `GET` URL (15 minute expiry) generated by the Inventory service when the product is read. Never store presigned URLs in DynamoDB; store only the object key.
- Deleting a product deletes its image.

Configure bucket CORS to allow `PUT` and `GET` only from the configured web origins.

Put the S3 logic behind an `IImageStorage` interface in the Inventory Application layer (`Contracts/Infrastructure`) with an `S3ImageStorage` implementation. For local development, run MinIO in Docker Compose and point the S3 client at it with `ServiceURL` and `ForcePathStyle`, so uploads work without AWS credentials. MinIO is needed because there is no other way to exercise presigned uploads locally.

## 7. Stitch payment integration

Implement an `IPaymentProvider` interface in the Payment Application layer (`Contracts/Infrastructure`).

Create in the Payment Infrastructure layer:
- StitchPaymentProvider
- MockPaymentProvider

Select the provider through configuration (`Payments:Provider` = `Stitch` or `Mock`) in `InfrastructureServicesRegistration`.

Payment workflow:
1. Admin selects a supplier invoice.
2. Admin initiates payment.
3. Payment Service creates a payment record.
4. Stitch payment request is initiated.
5. User completes payment.
6. Payment status is verified server-side.
7. Stitch webhook updates the payment record.
8. Angular displays the payment result.

Requirements:
- Never trust browser redirects as proof of payment.
- Verify webhook authenticity according to Stitch documentation.
- Handle duplicate webhook deliveries idempotently.
- Do not mark a payment successful without verified confirmation.
- Keep credentials in Vault.
- Never commit credentials to Git.

Read the official documentation:
https://docs.stitch.money/api

If sandbox credentials are unavailable, implement and demonstrate the mock provider without claiming that a real Stitch transaction occurred.

## 8. Angular application

Create a clean, modern retail management dashboard using the layout pattern from banking-system-ui: a Spartan sidebar layout (`main-layout`, `sidebar`, `nav-main`, `nav-user`, `breadcrumb`, `theme-toggle`), breadcrumbs driven by route `data.breadcrumb`, light and dark themes, and a splash screen in `index.html` that fades out after bootstrap.

Format all money with `Intl.NumberFormat('en-ZA', { style: 'currency', currency: 'ZAR' })` and dates with `en-ZA` in 24-hour format.

Pages:

### Login
- Cognito authentication.
- Form validation.
- Error handling.

### Dashboard
- Total products.
- Total suppliers.
- Total stock value.
- Low-stock products.
- Recent stock movements.
- Recent payments.

Use Spartan Card for stat tiles.

### Products
- Product listing (TanStack table with filter input, column visibility menu, sorting and pagination).
- Search.
- Create product (dialog).
- Edit product (dialog).
- Delete product (confirmation).
- Stock level indicator (Spartan Badge driven by a pipe).
- Product image upload in the create and edit dialogs, with a thumbnail in the listing (Spartan Avatar with a fallback icon when there is no image).

Product fields:
- Image (optional).
- Name.
- SKU.
- Description.
- Unit price.
- Quantity.
- Reorder level.
- Supplier.

### Suppliers
- Supplier listing.
- Create supplier.
- Edit supplier.
- Supplier contact details.

### Inventory
- Record stock increase.
- Record stock decrease.
- Adjustment reason.
- Movement history.

### Payments
- Supplier invoice reference.
- Amount.
- Payment initiation.
- Payment status (status shown with an icon via a `statusIcon` pipe, like banking-system-ui).
- Transaction history.

Use reusable components where appropriate.

Use Angular Signals for local and shared UI state, and TanStack Query for server state.

Use typed API clients and interfaces.

Avoid `any`, NgRx, excessive abstractions and duplicated components.

## 9. Coding conventions

Write a `CLAUDE.md` at the repo root that summarises these rules so future sessions follow them.

### 9.1 Angular conventions

**General rules (from the author's CLAUDE.md):**
- Strict type checking. Prefer type inference when obvious. Never use `any`; use `unknown` when unsure.
- Standalone components only. Do not set `standalone: true`; it is the default.
- Do not use `@HostBinding` or `@HostListener`. Use the `host` object in the decorator.
- Use `input()`, `input.required()`, `output()` and `computed()`. No decorator-based inputs or outputs.
- Every component sets `changeDetection: ChangeDetectionStrategy.OnPush`.
- Use `inject()`, never constructor injection.
- Do not use `ngClass` or `ngStyle`; use `class` and `style` bindings.
- Do not use `mutate` on signals; use `set` or `update`.
- Lazy load every feature route.
- Use `NgOptimizedImage` for static images. Product images come from presigned S3 URLs, so render them with a plain `img` inside Spartan Avatar.
- Singleton services use `providedIn: 'root'`.

**File and class naming (Angular 20+ style, no type suffixes):**
- Files: `products.ts`, `product-form.ts`, `product-add.ts`, `products-service.ts`, `product.model.ts`, `stock-level-pipe.ts`, `base-url-interceptor.ts`.
- Classes: `Products`, `ProductForm`, `ProductAdd`, `ProductsService`, `StockLevelPipe`.
- Selectors use the `app-` prefix.
- Routed components and dialog components use `export default class`, so routes use `loadComponent: () => import('./products')`.
- Feature route files export a default constant: `const PRODUCTS_ROUTES: Routes = [...]; export default PRODUCTS_ROUTES;` and are loaded with `loadChildren: () => import('./features/products/products.routes')`.

**Component structure:**
- Inline `template` and `styles: ''` in the same `.ts` file.
- Layout classes for the component itself go in `host: { class: '...' }`.
- Member naming: injected dependencies and internal state use `private readonly _name`. Members used by the template are `protected`. Services use ES private fields (`readonly #http = inject(HttpClient)`).
- Icons are registered per component with `providers: [provideIcons({ lucidePlus, ... })]` and rendered as `<ng-icon hlm name="lucidePlus" size="sm" />`.

**Folder structure (`apps/web/src/app`):**

```
core/
  auth/                  auth-service.ts, auth-interceptor.ts, auth-guard.ts, role-guard.ts
  components/            main-layout.ts, sidebar.ts, nav-main.ts, nav-user.ts, breadcrumb.ts, theme-toggle.ts
  config/                config.ts
  interceptors/          base-url-interceptor.ts
  services/              theme-service.ts
features/
  dashboard/
  products/
    products.routes.ts
    products.ts          (list page, extends BaseEntityList<Product>)
    data/
      product.model.ts
      internal/products-service.ts
    ui/                  product-form.ts, product-add.ts, product-edit.ts
    pipes/               stock-level-pipe.ts
  suppliers/
  inventory/
  payments/
    features/            (smart sub-flows, e.g. initiate-payment.ts)
shared/
  base/                  base-entity-list.ts
  constants/             table.constants.ts
  ui/data-table/         action-dropdown.ts, selection-column.ts, sort-header-button.ts
  ui/dialog/             dialog.ts, dialog-data.model.ts, base-add-dialog.ts, base-edit-dialog.ts
```

**Runtime config:**
- Load `public/config.json` at startup with `provideAppInitializer(() => inject(CONFIG).load())`.
- `CONFIG` is an `InjectionToken<ConfigToken>` backed by a `ConfigService` that validates required keys and throws a clear error if any are missing.
- Keys: `APP_BFF_API_URL` plus the public Cognito settings (domain, client ID, redirect URIs). No secrets.
- A functional `baseUrlInterceptor` prepends the BFF base URL to relative requests. Feature services call relative paths like `/products`.
- This lets the same build run locally, in Docker Compose and on the homelab by swapping `config.json` (mounted from a ConfigMap in Kubernetes), so do not use Angular `environment.ts` files for API URLs.

**`app.config.ts` providers:** app initializers for config and theme, `provideBrowserGlobalErrorListeners()`, `provideZonelessChangeDetection()`, `provideHttpClient(withInterceptors([baseUrlInterceptor, authInterceptor]))`, `provideRouter(routes)`, `provideConfig()`, `provideTanStackQuery(new QueryClient(), withDevtools(...))`.

**Data services:**
- One service per feature in `data/internal/<feature>-service.ts`.
- Methods return `Promise<T>` using `lastValueFrom(...)` so they plug straight into TanStack Query.
- Every call pipes `catchError((e: HttpErrorResponse) => throwError(() => new Error(e.error.errorMessage)))` so the backend error message reaches the UI. Match the property name to the backend error envelope in 9.2.
- Every public method has a JSDoc block with `@param`, `@returns` and `@throws`.
- Models are plain `interface`s in `data/<entity>.model.ts`, camelCase fields, ISO date strings, string literal unions for statuses (for example `type PaymentStatus = 'PENDING' | 'SUCCEEDED' | 'FAILED' | 'CANCELLED'`).

**Lists:**
- List pages extend the abstract `BaseEntityList<T>` directive, which owns sorting, filtering, pagination and column visibility signals and creates the table with `createAngularTable`.
- Data comes from `injectQuery(() => ({ queryKey: ['products'], queryFn: () => this._productsService.getAllProducts(), initialData: [] }))` and is exposed through `override get data()`.
- Columns are `ColumnDef<T>[]` using `flexRenderComponent` for the selection column, sortable headers and the row action dropdown.
- Render with Spartan Table (`hlmTable`, `hlmTHead`, `hlmTr`, `hlmTh`, `hlmTd`), a filter input, a Columns dropdown, an "Add New" button, a page size select and first/prev/next/last buttons, matching banking-system-ui's `accounts.ts`.
- Page size options come from `TABLE_PAGINATION` in `shared/constants/table.constants.ts`.

**Forms and dialogs:**
- Create and edit flows open in a Spartan dialog via `HlmDialogService.open(Component, { context, contentClass })`, passing a `DialogData<T>` context (`title`, `description`, `icon`, `data`).
- The dialog component renders the shared `app-dialog` shell, projecting `[content]` and `[actions]`.
- Add dialogs extend `BaseAddDialog<T>` and implement `formKey`, `entityName`, `addFn()` and `invalidateKeys()`. Edit dialogs extend `BaseEditDialog<T>` the same way. The base class owns `injectMutation`, query invalidation, success and error toasts, closing the dialog, and `isLoading`.
- Form fields live in a separate sub-form component (for example `ProductForm`) that takes `controlKey = input.required<string>()`, uses the `viewProviders` `ControlContainer` + `skipSelf` pattern, adds its `NonNullableFormBuilder` group to the parent in `ngOnInit` and removes it in `ngOnDestroy`.
- Use Spartan Field primitives: `hlmFieldSet`, `hlmFieldGroup`, `hlmField`, `hlmFieldLabel`, `hlmInput`, `brn-select` with `hlm-select-*`, and show validation errors with the Field error component.
- Submit buttons show `<hlm-spinner />` while `isLoading()` is true and are disabled during the request.
- Feedback uses `toast.success` and `toast.error` from `ngx-sonner`, with `<hlm-toaster />` in the root `App` template.

**Spartan and styling:**
- Generate helm components with the Spartan CLI into `libs/ui/<component>`, with `components.json` set to `"componentsPath": "libs/ui"` and `"importAlias": "@spartan-ng/helm"`. Add each `@spartan-ng/helm/<component>` path alias to `tsconfig.json` and the Vitest config.
- Import helm components through their `Hlm*Imports` arrays (for example `HlmButtonImports`, `HlmTableImports`).
- Before using a Spartan component, check the current docs at https://spartan.ng/components for its API. Do not guess selectors from older versions.
- `styles.scss` imports the Angular CDK overlay CSS, the Tailwind v4 theme, preflight and utilities layers, and `@spartan-ng/brain/hlm-tailwind-preset.css`, then defines the neutral oklch theme variables for `:root` and `:root.dark`, as in banking-system-ui.
- `.postcssrc.json` uses `@tailwindcss/postcss`. No `tailwind.config.js`.
- Prettier: `printWidth: 100`, `singleQuote: true`, Angular parser for HTML, and `.prettierrc` with `"tailwindFunctions": ["hlm", "cva"]`.

### 9.2 .NET conventions

**Solution and project layout:**

```
services/
  bff/StockFlow.Bff/
  inventory/
    StockFlow.Inventory.API/
    StockFlow.Inventory.Application/
    StockFlow.Inventory.Domain/
    StockFlow.Inventory.Infrastructure/
  payment/
    StockFlow.Payment.API/
    StockFlow.Payment.Application/
    StockFlow.Payment.Domain/
    StockFlow.Payment.Infrastructure/
StockFlow.sln
```

Project references: API -> Application + Infrastructure, Infrastructure -> Application, Application -> Domain. Every project has `<Nullable>enable</Nullable>` and `<ImplicitUsings>enable</ImplicitUsings>`.

**Domain:**
- Entities inherit `BaseDomainEntity` in `Domain/Common` (`Guid Id`, `DateTime CreatedAt`, `DateTime UpdatedAt`).
- Keep entities simple; put invariants that need data access in handlers.

**Application layer folders:**

```
Contracts/Infrastructure/   IProductRepository.cs, IPaymentProvider.cs
DTOs/                       ProductDTO.cs, CreateProductDTO.cs, UpdateProductDTO.cs, IProductDTO.cs
DTOs/Validators/            IProductDTOValidator.cs, CreateProductDTOValidator.cs, UpdateProductDTOValidator.cs
Exceptions/                 NotFoundException.cs, BadRequestException.cs, ValidationException.cs, ConflictException.cs
Features/Commands/Requests/ CreateProductCommand.cs, UpdateProductCommand.cs, DeleteProductCommand.cs, AdjustStockCommand.cs
Features/Commands/Handlers/ CreateProductCommandHandler.cs, ...
Features/Queries/Requests/  GetProductListRequest.cs, GetProductDetailRequest.cs
Features/Queries/Handlers/  GetProductListRequestHandler.cs, ...
Mappings/                   ProductMappings.cs
Responses/                  BaseCommandResponse.cs
ApplicationServicesRegistration.cs
```

**Naming:**
- DTOs use the uppercase `DTO` suffix: `ProductDTO`, `CreateProductDTO`, `UpdateProductDTO`, plus a shared `IProductDTO` interface for common fields.
- Commands are `<Verb><Entity>Command`. Queries are `Get<Entity>ListRequest` and `Get<Entity>DetailRequest`. Handlers append `Handler`.
- Commands carry the DTO as a property, for example `public CreateProductDTO CreateProductDto { get; set; }`.
- Private fields use `_camelCase` and are assigned in constructors (no primary constructors), matching project-management-system.

**Validation:**
- Shared rules live in `I<Entity>DTOValidator : AbstractValidator<I<Entity>DTO>`, pulled into create and update validators with `Include(...)`.
- Messages use `"{PropertyName} is required."` and `"{PropertyName} must not exceed {N} characters."`.
- Handlers create the validator, call `ValidateAsync`, and either return a failed `BaseCommandResponse` with `Errors` or throw `ValidationException`. Pick one approach per service and use it consistently: create commands return `BaseCommandResponse`; update, delete and stock adjustment commands throw.

**Responses and errors:**
- `BaseCommandResponse` has `Guid Id`, `bool Success`, `string Message`, `List<string> Errors`.
- Each API has an `ExceptionMiddleware` in `Middlewares/` registered first in the pipeline. It maps `BadRequestException` and `ValidationException` to 400, `NotFoundException` to 404, `ConflictException` (failed conditional write) to 409, and anything else to 500.
- The error body is `ErrorDetails { ErrorType, ErrorMessage, Errors }` serialised with System.Text.Json in camelCase. Never leak stack traces or exception messages from unexpected errors; return a generic message for 500s and log the exception with `ILogger`.
- The BFF passes downstream errors through in the same shape so Angular only knows one error envelope.

**Mapping:**
- No AutoMapper. Write static extension methods in `Mappings/` (`product.ToDTO()`, `dto.ToEntity()`). They are explicit, easy to test and remove a licensing concern.

**Infrastructure:**
- Typed repositories in `Repositories/`, DynamoDB entity configuration close to the repositories.
- `InfrastructureServicesRegistration.AddInfrastructureServices(IConfiguration)` registers the DynamoDB client, repositories and the payment provider.
- `ApplicationServicesRegistration.AddApplicationServices()` registers MediatR and validators from the executing assembly.

**API layer:**
- `Program.cs` follows project-management-system: `AddApplicationServices()`, `AddInfrastructureServices(builder.Configuration)`, `AddControllers()`, Swagger in Development, `UseMiddleware<ExceptionMiddleware>()`, authentication, authorization, `MapControllers()`.
- Add `/health/live` and `/health/ready` with `AddHealthChecks()` for Kubernetes probes.
- Controllers are thin: `[ApiController]`, `[Route("api/[controller]")]`, inject `IMediator`, send a request, return `Ok`, `NoContent` or `CreatedAtAction`. No logic in controllers.
- Keep an `.http` file per API project with sample requests.
- Config comes from `appsettings.json` with environment variable overrides (`Section__Key`). Never put secrets in `appsettings*.json`.
- CORS on the BFF allows only configured origins. Do not copy the `AllowAll` policy from the old gateway.

### 9.3 Docker Compose conventions
- Service names: `web`, `bff`, `inventory-service`, `payment-service`, `dynamodb-local`, `minio`.
- Each .NET Dockerfile lives in its API project folder and builds with the repo root as context. The Angular Dockerfile lives in `apps/web`.
- Containers listen on 8080. Host ports: web `8080`, BFF `5001`, Inventory `5002`, Payment `5003`, MinIO `9000` (console `9001`), Angular dev server `4200`.
- A one-shot init container creates the DynamoDB Local tables and the MinIO bucket on startup.
- Values like credentials come from a `.env` file that is git-ignored, with a committed `.env.example`.

## 10. Repository structure

Create the following monorepo:

```
stockflow/
├── apps/
│   └── web/                         (Angular app, libs/ui for Spartan helm components, Dockerfile, nginx.conf)
│
├── services/
│   ├── bff/
│   │   └── StockFlow.Bff/
│   ├── inventory/
│   │   ├── StockFlow.Inventory.API/
│   │   ├── StockFlow.Inventory.Application/
│   │   ├── StockFlow.Inventory.Domain/
│   │   └── StockFlow.Inventory.Infrastructure/
│   └── payment/
│       ├── StockFlow.Payment.API/
│       ├── StockFlow.Payment.Application/
│       ├── StockFlow.Payment.Domain/
│       └── StockFlow.Payment.Infrastructure/
│
├── tests/
│   ├── Bff.Tests/
│   ├── Inventory.Tests/
│   └── Payment.Tests/
│
├── infrastructure/
│   └── aws/
│       ├── s3/                  (images bucket, CORS, IAM policies)
│       ├── cognito/
│       └── dynamodb/
│
├── .github/
│   └── workflows/
│       ├── pr.yml
│       └── release.yml
│
├── docs/
│   ├── architecture.md
│   ├── database-design.md
│   ├── api-contracts.md
│   └── deployment.md
│
├── StockFlow.sln
├── .releaserc
├── CLAUDE.md
├── docker-compose.yml
├── .env.example
├── .gitignore
└── README.md
```

Kubernetes manifests do not live in this repo. They live in a separate GitOps repo, `stockflow-gitops-config`, described in section 11. Create it as a sibling directory (`../stockflow-gitops-config`) with its own `git init`.

## 11. Docker and Kubernetes

Each backend service must have its own Dockerfile (multi-stage, SDK build image and ASP.NET runtime image, running as a non-root user).

The Angular app has its own Dockerfile: a Node build stage, then an unprivileged nginx image serving the build output on port 8080. `nginx.conf` falls back to `index.html` for client-side routes, sets long cache headers on hashed assets, and sets `no-cache` on `index.html` and `config.json`.

### GitOps repo: `stockflow-gitops-config`

Mirror the layout of `news-api-gitops-config`: plain YAML manifests, no Helm, no Kustomize.

```
stockflow-gitops-config/
├── application.yaml        (Argo CD Application)
├── README.md
└── dev/
    ├── namespace.yaml      (Namespace + cert-manager Certificate, sync-wave 0)
    ├── web.yaml            (ServiceAccount, ConfigMap with config.json, Deployment, Service)
    ├── bff.yaml            (ServiceAccount, ConfigMap, Deployment, Service)
    ├── inventory.yaml      (ServiceAccount, ConfigMap, Deployment, Service)
    ├── payment.yaml        (ServiceAccount, ConfigMap, Deployment, Service)
    └── ingress.yaml        (Ingress, sync-wave 1)
```

**`application.yaml`:** `argoproj.io/v1alpha1` Application named `stockflow-application` in the `argocd` namespace, project `default`, `repoURL: https://github.com/khumozin/stockflow-gitops-config.git`, `targetRevision: HEAD`, `path: dev`, destination `https://kubernetes.default.svc` namespace `stockflow`, `syncOptions: [CreateNamespace=true]`, `automated: { selfHeal: true, prune: true }`.

**Namespace and TLS:** Namespace `stockflow` with `argocd.argoproj.io/sync-wave: "0"`. A cert-manager `Certificate` named `stockflow-ingress-certificate`, `secretName: stockflow-certificate-secret`, `issuerRef: { name: cloudflare-clusterissuer, kind: ClusterIssuer }`, `dnsNames: [stockflow.khumo.cloud]`.

**Deployments:**
- One ServiceAccount per workload (`stockflow-web-sa`, `stockflow-bff-sa`, `stockflow-inventory-sa`, `stockflow-payment-sa`), used by Vault for auth.
- Images: `khumo/stockflow-web`, `khumo/stockflow-bff`, `khumo/stockflow-inventory`, `khumo/stockflow-payment`, always pinned to a semver tag like `v1.2.0`. Never `latest`.
- `replicas: 1`, labels `app: stockflow-<name>`, container port 8080, Services on port 80 targeting 8080.
- Non-secret settings come from a ConfigMap through environment variables (`Section__Key`), including downstream service URLs like `http://stockflow-inventory` and `http://stockflow-payment`.
- Liveness and readiness probes on `/health/live` and `/health/ready`, with resource requests and limits on every container.
- The web ConfigMap holds `config.json` and is mounted over `/usr/share/nginx/html/config.json` with `subPath`.

**Secrets with Vault (same annotations as news-api):**
- `vault.hashicorp.com/agent-inject: "true"`, `agent-inject-status: "update"`, `role: "stockflow-<service>-role"`, secrets at `secret/data/stockflow/<service>`.
- Render secrets with `agent-inject-template-appsettings.Secrets.json` as a JSON file, not as shell `export` lines. Each .NET service loads it with `builder.Configuration.AddJsonFile("/vault/secrets/appsettings.Secrets.json", optional: true)`. This avoids the `/bin/sh` wrapper used in news-api (which breaks on values with spaces and needs a shell in the image) and keeps nested config keys like `Stitch:ClientSecret`.
- Vault holds: AWS access keys per service, Stitch client ID, client secret and webhook secret, the internal service-to-service signing key, and the Cognito client secret if the BFF uses one.
- Document the Vault setup in `README.md` of the GitOps repo: KV paths, one policy and one Kubernetes auth role per service, bound to its ServiceAccount and the `stockflow` namespace.

**Ingress:** One `networking.k8s.io/v1` Ingress named `stockflow` with `cert-manager.io/cluster-issuer: cloudflare-clusterissuer` and `argocd.argoproj.io/sync-wave: "1"`, TLS for `stockflow.khumo.cloud` using `stockflow-certificate-secret`, and these Prefix paths:
- `/api` -> `stockflow-bff:80`
- `/webhooks/stitch` -> `stockflow-payment:80`
- `/` -> `stockflow-web:80`

Serving web and API from one origin keeps auth cookies and CORS simple. Nothing else on the Inventory or Payment services is reachable from outside the cluster. Cloudflare DNS for `stockflow.khumo.cloud` points at the homelab, same as news-api.

## 12. CI/CD

### Reuse the workflow templates

StockFlow's workflows call the reusable workflows in `Khumozin/workflow-templates`, pinned to a release tag (for example `uses: khumozin/workflow-templates/.github/workflows/angular-lint-app.yml@<version>`). Do not copy their steps inline.

The current templates assume a single app at the repo root (`npm ci` at root, `dist/` at root, `./Dockerfile` with context `.`), and there is no .NET template. StockFlow is a monorepo, so first make these backward-compatible changes in `workflow-templates`. Clone it as a sibling directory, make the changes on a branch with conventional commit messages (`feat: ...`) so its semantic-release cuts a new minor version, and tell me to review and merge before StockFlow pins that version. Every new input has a default that keeps today's behaviour, so existing callers like news-api keep working.

1. `angular-lint-app.yml`, `angular-vitest-app.yml`, `angular-build-app.yml`: add an optional `working_directory` input (default `.`). Apply it with `defaults.run.working-directory`, set `cache-dependency-path` to `<working_directory>/package-lock.json`, and prefix the uploaded `dist/` and `coverage/` paths with it.
2. `docker-buildx-scan-and-publish.yml`: add optional `context` (default `.`) and `dockerfile` (default `./Dockerfile`) inputs, and include `image_name` in the layer cache key so parallel image builds don't overwrite each other's cache.
3. `semantic-release.yml`: add job outputs `new_release_published` and `new_release_version`. After semantic-release runs, `git fetch --tags` and read the tag pointing at `HEAD`. If there is one, set the version from it; if not, set `new_release_published=false`.
4. New `dotnet-build-and-test.yml`: inputs `dotnet_version` (default `8.0.x`) and `solution_path`. Steps: checkout, setup-dotnet with NuGet cache, `dotnet restore`, `dotnet format --verify-no-changes`, `dotnet build -c Release --no-restore`, `dotnet test -c Release --no-build --collect:"XPlat Code Coverage"`, fail if `dotnet list package --vulnerable --include-transitive` reports any vulnerable packages, and upload test results and coverage as artifacts.
5. Update the template repo's README with the new inputs and the .NET template.

### StockFlow workflows

**`.github/workflows/pr.yml`** (on `pull_request` to `main`):
- `gitleaks-secret-scan.yml`
- `angular-lint-app.yml`, `angular-vitest-app.yml` and `angular-build-app.yml` with `working_directory: apps/web` and `node_version: "['22.x']"`
- `dotnet-build-and-test.yml` with `solution_path: StockFlow.sln`
- All jobs after the secret scan run in parallel and `needs: secret-scan`.

**`.github/workflows/release.yml`** (on `push` to `main`, with a `concurrency` group so releases don't overlap):
1. Same checks as `pr.yml`.
2. `semantic-release.yml` (`needs` all checks), with `release_token: ${{ secrets.RELEASE_TOKEN }}`. Add `.releaserc` at the repo root, matching workflow-templates: branch `main`, plugins `commit-analyzer`, `release-notes-generator`, `github` with no assets, and `tagFormat: "${version}"`.
3. If `new_release_published == 'true'`, run `docker-buildx-scan-and-publish.yml` as a matrix over the four images, with `tag: ${{ needs.release.outputs.new_release_version }}` and secrets `DOCKER_USERNAME` and `DOCKER_PASSWORD`:
   - `stockflow-web`: context `apps/web`, dockerfile `apps/web/Dockerfile`
   - `stockflow-bff`: context `.`, dockerfile `services/bff/StockFlow.Bff/Dockerfile`
   - `stockflow-inventory`: context `.`, dockerfile `services/inventory/StockFlow.Inventory.API/Dockerfile`
   - `stockflow-payment`: context `.`, dockerfile `services/payment/StockFlow.Payment.API/Dockerfile`

   Trivy in the template fails the build on HIGH or CRITICAL vulnerabilities, so choose base images that pass.
4. `update-gitops` job (`needs` the image matrix): check out `khumozin/stockflow-gitops-config` with `secrets.GITOPS_TOKEN`, use `yq` to set each Deployment's image to `khumo/stockflow-<name>:v<version>` in `dev/<name>.yaml`, then commit as `github-actions[bot]` with the message `chore(release): stockflow v<version>` and push. Argo CD syncs from there.

The Angular templates run `npm run lint` and `npm test -- --watch=false --coverage`, so add `angular-eslint` (required by the lint template) and `@vitest/coverage-v8`, and make sure both commands work in `apps/web`.

All four container images share one version per release. That is deliberate: one semver tag describes the whole system, and rollback means reverting a single commit in the GitOps repo.

Repository secrets to document in the README: `RELEASE_TOKEN`, `DOCKER_USERNAME`, `DOCKER_PASSWORD`, `GITOPS_TOKEN`. CI does not touch AWS, so it needs no AWS credentials. Never hardcode credentials.

Do not add SonarCloud, Snyk or GitGuardian. They need extra accounts and tokens, and Gitleaks, Trivy and the NuGet vulnerability check cover this project.

## 13. Testing requirements

Implement meaningful tests.

### Frontend (Vitest)
- Use Vitest with jsdom, a `src/test-setup.ts` that initialises the Angular test environment and stubs `window.matchMedia`, and Spartan path aliases in `vitest.config.ts`.
- Import test functions explicitly: `import { describe, it, expect, beforeEach, vi } from 'vitest';`.
- Always add `provideZonelessChangeDetection()` to TestBed providers.
- Service tests use `provideHttpClient()`, `provideHttpClientTesting()` and `HttpTestingController`, call `httpMock.verify()` in `afterEach`, and nest a `describe('methodName()')` block per method.
- Test names start with "should" and describe behaviour, for example `it('should make a POST request with the product body and return the created product')`.
- Shared mock objects are typed constants at the top of the spec (`const mockProduct: Product = {...}`).
- Spec files sit next to the file they test (`products-service.spec.ts`).

Cover:
- Authentication behaviour (guards and interceptor).
- Product form validation.
- Product listing.
- Stock adjustment.
- Image file validation before upload.
- Payment status display.

### Backend (xUnit)
- Test handlers directly by constructing them with NSubstitute fakes for repositories and providers.
- Test validators directly with FluentValidation's `TestValidate`.
- Use `WebApplicationFactory` for JWT validation, authorization and middleware tests.
- Test names follow `MethodOrHandler_Scenario_ExpectedResult`.

Cover:
- JWT validation.
- Authorization.
- Product operations.
- Stock adjustment rules (including the conditional write conflict path).
- Payment initiation.
- Image upload URL generation and image confirmation (rejects missing objects, wrong content type, oversized files).
- Webhook idempotency.
- Error handling (status codes and error envelope).

Use DynamoDB Local for repository integration tests.

Do not write tests merely to inflate coverage.

## 14. Documentation

README must include:
- Project overview.
- Architecture diagram.
- Technology stack.
- Project structure.
- Local development instructions.
- AWS configuration.
- Cognito setup.
- DynamoDB setup.
- S3 images bucket setup.
- Stitch configuration.
- Docker instructions.
- Homelab deployment (GitOps repo, Argo CD, Vault setup, DNS).
- CI/CD explanation (workflow templates, semantic-release, conventional commits, required secrets).
- Testing.

Document architectural decisions:
- Why BFF?
- Why two microservices?
- Why Clean Architecture inside each service?
- Why DynamoDB?
- Why Cognito?
- Why presigned S3 URLs for images?
- Why one shared version for all container images?
- Why TanStack Query instead of NgRx?
- How are payment failures handled?
- How is service-to-service communication secured?

## 15. Strict scope constraints

This project must remain small.

Do not add:
- Kafka.
- RabbitMQ.
- Redis.
- Elasticsearch.
- API Gateway.
- CloudFront.
- EKS.
- RDS.
- NgRx.
- AutoMapper.
- Generic repositories or Unit of Work.
- YARP.
- Additional microservices.
- CQRS frameworks beyond the MediatR request and handler split described above (no separate read models, no event store).
- Event sourcing.
- Complex distributed transactions.
- Unnecessary design patterns.

Do not implement features outside the defined scope.

Prefer straightforward, readable code.

## 16. Implementation instructions

Work incrementally.

First:
1. Inspect the repository.
2. Read the reference repositories listed in section 1 if anything about the conventions is unclear.
3. Create the monorepo structure and `CLAUDE.md`.
4. Create the Angular application (zoneless, Tailwind v4, Spartan CLI setup, Vitest, Prettier, runtime config, layout shell).
5. Create the .NET solution and the BFF, Inventory and Payment projects with their layers.
6. Configure shared development tooling (Docker Compose, DynamoDB Local, `.env.example`).
7. Make the `workflow-templates` changes from section 12 on a branch and stop for my review.
8. Create `pr.yml`, `release.yml` and `.releaserc`, and scaffold `../stockflow-gitops-config`.
9. Document the architecture.

Then implement the application feature by feature, backend first and then the Angular feature that uses it:
1. Auth.
2. Suppliers.
3. Products.
4. Product images.
5. Inventory (stock adjustments and movements).
6. Payments.
7. Dashboard.

After each feature:
- Build.
- Run tests.
- Fix errors.
- Update documentation.

Do not leave placeholder implementations for core functionality.

Where external credentials are unavailable, provide a working local mock implementation.

Before introducing any dependency or infrastructure not listed in this prompt, explain why it is necessary.

The final result must be a working, demonstrable application that can be deployed to an existing k3s homelab.

Prioritise completion over architectural complexity.