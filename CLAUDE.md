# CLAUDE.md

Guidance for Claude Code when working in the `harley-core` repository.

## Language rules (important)

- **All code comments MUST be written in English.** This includes `//` comments, `/* */` blocks, XML doc comments (`///`), SQL comments, YAML/Dockerfile comments, and comments in `.csproj` / `.props` files.
- Log messages, exception messages, commit messages, and PR descriptions are also in English.
- Identifiers (classes, methods, variables, files) are in English.
- Do not leave Vietnamese text in code comments.
- **Conversation language**: reply to the maintainer in the same language they write in (usually Vietnamese). This applies only to chat. Everything written into the repository (code, comments, logs, exception messages, commit messages, docs) stays in English, even when the maintainer's request is in Vietnamese.

## Comment policy (important)

Default to **no comment**. Readable names and small methods come first.

- Write a comment only when the code genuinely needs one:
  - a non-obvious **why** (workaround, trade-off, ordering that matters),
  - a security-critical decision,
  - a concurrency or atomicity subtlety,
  - behavior that would surprise a reader,
  - a constraint imposed by an external spec or library.
- Never restate what the code does. Do not comment obvious lines, simple assignments, DI registrations, DTO/record properties, thin endpoint handlers, or self-explanatory EF mappings.
- Use XML `<summary>` **only on special methods and types**:
  - security-sensitive code (token handling, authorization handlers, HTML sanitizer, key handling),
  - concurrency or atomic operations,
  - methods with a non-obvious contract (idempotency, what is returned on failure, side effects),
  - the public API of `BuildingBlocks.Common`, which other services depend on.
- **Basic methods get no summary**: CRUD operations, simple mappers, getters, constructors, straightforward service methods, and endpoint handlers.
- Keep a summary to one to three sentences stating the purpose and the contract. Do not write a walkthrough. Skip `<param>` and `<returns>` unless they add information the name does not.
- When you touch a file, delete stale or noise comments. Never leave commented-out code.
- Tests: no comments unless a scenario setup is non-obvious. The test name carries the meaning.

## Project overview

`harley-core` is a personal platform built as a set of .NET microservices. Planned services:

| Service | Purpose | Status |
|---|---|---|
| Identity | Registration, login, JWT issuing, refresh tokens, roles | Done (core flows, validation, roles, integration tests) |
| Gateway (YARP) | Single entry point, CORS, rate limiting | Done |
| BuildingBlocks.Common | Shared JWT validation via JWKS, role names, super-admin bypass, Result, ToProblem, validation filter | Done |
| Blog | Blog features | In progress (Phase 3 done: categories, tags) |
| Finance (`lazy-finance`) | Money management | Planned |
| English | English learning features | Planned |

The maintainer is building this project step by step and wants to **understand** the code. Prefer clear, simple solutions over clever ones. Explain non-obvious design decisions briefly in chat (not in code comments, see the comment policy).

## Tech stack

- .NET 9 / ASP.NET Core 9 (Minimal APIs, no MVC controllers)
- EF Core 9 with `Npgsql.EntityFrameworkCore.PostgreSQL`
- ASP.NET Core Identity (`UserManager`, `RoleManager`, password hashing, lockout)
- JWT access tokens signed with **RS256**; opaque refresh tokens stored hashed in the DB
- YARP (reverse proxy) for the Gateway
- FluentValidation for request validation
- Serilog for logging, Scalar + built-in OpenAPI for API docs (Development only)
- xUnit + Testcontainers (real PostgreSQL) for tests
- PostgreSQL 17 and Docker Compose for local infrastructure

## Repository layout

```
harley-core/
├── src/
│   ├── Gateway/
│   │   └── Gateway.Api/                  # YARP reverse proxy, CORS, rate limiting (port 8080)
│   ├── BuildingBlocks/
│   │   └── BuildingBlocks.Common/        # JWT validation via JWKS, AppKeys/AppRoles, super-admin handler
│   │   └── BuildingBlocks.Outcomes/      # Result, Error
│   │   └── BuildingBlocks.Http/          # ToProblem, ValidationFilter, WithValidation
│   └── Services/
│       └── Identity/
│           ├── Identity.Domain/          # Entities only, no business dependencies
│           ├── Identity.Application/     # Use cases, DTOs, validators, abstractions
│           ├── Identity.Infrastructure/  # EF Core, JWT signing, stores, seeding
│           └── Identity.Api/             # Program.cs, endpoints, Dockerfile (port 5001 locally)
│       └── Blog/
│           ├── Blog.Domain/              # Entities
│           │   └── Slugs/                # SlugGenerator
│           ├── Blog.Application/         # Use cases and abstractions
│           ├── Blog.Infrastructure/      # EF Core (schema "blog"), stores
│           └── Blog.Api/                 # Program.cs, endpoints, policies, Dockerfile (port 5002 locally)
├── tests/
│   └── Identity.Tests/                   # Validator unit tests + integration tests (Testcontainers)
│   └── Blog.Tests/                       # Integration tests with a fake token issuer (Testcontainers)
├── docker/postgres/init.sql              # Creates one database per service
├── docker-compose.yml
├── Directory.Build.props                 # Shared settings (net9.0, nullable, implicit usings)
├── Directory.Packages.props              # Central package version management
├── global.json
├── keys/                                 # RSA keys, NEVER commit, NEVER read
└── .env                                  # Secrets, NEVER commit, NEVER read
```

Future services follow the same pattern under `src/Services/<Name>/`. Very simple services may collapse into fewer projects.

## Architecture rules

1. **Dependency direction**: `Domain` <- `Application` <- `Infrastructure` and `Api`. `Domain` references nothing internal. `Application` references only `Domain` (Identity.Application additionally references `BuildingBlocks.Common` for role constants). Never reference `Infrastructure` from `Application`. Blog.Application also references BuildingBlocks.Common for Result.
2. **Interfaces live in Application, implementations live in Infrastructure.** Example: `ITokenService` and `IRefreshTokenStore` are in Application; `JwtTokenService` and `RefreshTokenStore` are in Infrastructure.
3. **Database per service.** One PostgreSQL instance, one database per service (`identity_db`, `blog_db`, `finance_db`, `english_db`). A service never reads another service's database.
4. **Only Identity owns users.** Other services store only a `UserId` (Guid) taken from the `sub` claim of the JWT. They validate tokens with `BuildingBlocks.Common` (`AddJwtAuthentication`), which downloads Identity's public key through the OIDC discovery document and the JWKS endpoint, then caches it. They never call Identity per request.
5. **Share infrastructure, not domain.** `BuildingBlocks.Common` may contain auth setup, role name constants (`AppKeys`, `AppRoles`), the super-admin authorization handler, logging, and error handling helpers. It must never contain entities or domain logic. Identity references it only for the role constants and the super-admin handler; it validates tokens with its own signing key and does not use `AddJwtAuthentication`.
6. **Use cases return `Result<T>` or `Result`** (`BuildingBlocks.Common.Outcomes`) instead of throwing exceptions for expected failures. Endpoints convert failures with `ToProblem()` (`BuildingBlocks.Common.Http`). Do not name a namespace `Results` inside Common: it would hide `Microsoft.AspNetCore.Http.Results`.
7. **Endpoints stay thin**: bind the request, call the application service, map the result to an HTTP response. No business logic in endpoints.
8. Do not add a message broker (RabbitMQ, etc.) until there is a concrete need for async cross-service communication.
9. **Services validate JWTs themselves.** The Gateway does not validate tokens; it only routes, applies CORS, and rate limits. Never assume the Gateway is the only way to reach a service.
10. **Internal endpoints are not routed by the Gateway** (`/health`, `/.well-known/*`). Add a Gateway route only when an endpoint must be public.
Because services expose resources at their root, the Gateway also blocks `/api/<app>/health`, `/.well-known`, `/openapi` and `/scalar` with a middleware (404).

## Identity service

Endpoints served by Identity itself (unprefixed). Publicly, the `/auth/*` ones are reached as `/api/auth/*` through the Gateway:

```
POST   /auth/register                       -> creates user, returns access + refresh token
POST   /auth/login                          -> validates credentials, returns access + refresh token
POST   /auth/refresh                        -> rotates the refresh token, returns a new pair
POST   /auth/logout                         -> revokes the refresh token family (always returns 204)
GET    /auth/me                             -> requires a valid access token
POST   /auth/apps/{appKey}/activate         -> signed-in user gets the member role of that app
GET    /auth/roles                          -> super-admin only
GET    /auth/users?email=                   -> super-admin only
PUT    /auth/users/{userId}/roles/{role}    -> super-admin only
DELETE /auth/users/{userId}/roles/{role}    -> super-admin only
GET    /.well-known/jwks.json               -> public signing key (internal only)
GET    /.well-known/openid-configuration    -> OIDC discovery document (internal only)
GET    /health                              -> health check including PostgreSQL (internal only)
```

Design decisions that must be preserved:

- **Access token**: JWT, RS256, short-lived (`Jwt:AccessTokenMinutes`, default 15). Claims: `sub`, `email`, `jti`, `name` (the `DisplayName`), and one `role` claim per role. `MapInboundClaims` is disabled so claim names stay short.
- **DisplayName** is required (2 to 50 characters, trimmed). It is the public name shown to other people. `FullName` no longer exists. Never expose the email publicly.
- **Refresh token**: 32 random bytes (base64url). Only its **SHA-256 hash** is stored; the raw token is never persisted or logged.
- **Rotation**: every refresh token is single-use. A refresh marks the old token as used and issues a new one in the same family. Roles are reloaded from the database on each refresh.
- **Reuse detection**: presenting an already-used token revokes the **entire family**. Keep the "used" check before the "expired" check.
- **Atomic use**: `TryMarkUsedAsync` is a single `UPDATE ... WHERE UsedAtUtc IS NULL AND RevokedAtUtc IS NULL` (via `ExecuteUpdateAsync`). Do not replace it with a read-then-write sequence; that would introduce a race condition.
- **Uniform errors**: wrong email, wrong password, and locked account all return the same `InvalidCredentials` error. All refresh failures return the same `InvalidRefreshToken` error. The real reason is only logged server-side.
- **Lockout**: handled by ASP.NET Identity (`AccessFailedAsync`, `IsLockedOutAsync`).
- **JWKS**: build the JWK manually from `ExportParameters(includePrivateParameters: false)`. Never serialize the private key or use helpers that may include private parameters.

## Gateway design

- The Gateway is a YARP reverse proxy (`src/Gateway/Gateway.Api`). Routes and clusters live in `appsettings.json` under `ReverseProxy`.
- It only routes, applies CORS, and rate limits. It contains no business logic and does not validate JWTs.
- Rate limiting uses the built-in ASP.NET Core rate limiter (sliding window, partitioned by client IP). Policies: `auth-credentials` (login and register) and `auth-refresh`. Limits come from the `RateLimiting` config section. Counters live in memory, per instance.
- CORS uses one named policy, `frontend`. Allowed origins come from `Cors:AllowedOrigins` (exact origins, no trailing slash). Never use `*` together with credentials. Allowed methods are `GET`, `POST`, `PUT`, `DELETE`, `OPTIONS`.
- Middleware order matters: `UseCors` comes before `UseRateLimiter`, so preflight requests do not consume permits.
- Behind a reverse proxy in production, configure `ForwardedHeaders` with explicit trusted proxies. Otherwise every client appears with the proxy's IP and they all share one rate limit.
- Adding a new service means adding a cluster and its routes to the Gateway configuration.
- Public API routes live under `/api/<app>/...` (for example `/api/auth/*`, `/api/blog/*`, `/api/lazy-finance/*`, `/api/english/*`). The Gateway strips the prefix with the YARP `PathRemovePrefix` transform, so services expose unprefixed paths such as `/auth/login` and `/posts` and never know about `/api`.
- Route `Path` values, including the ones carrying rate limit policies, always use the full public path (for example `/api/auth/login`). The most specific route wins over `{**catch-all}`.
- The Gateway's own `/` and `/health` stay outside `/api` (infrastructure endpoints).
- Services must not emit absolute or prefixed URLs (for example `Location` headers), because they do not know their public path. Media URLs inside post HTML are stored as relative paths (`/api/blog/media/{id}`).
- The frontend lives in a **separate repository**. In production the frontend and `/api` are served from the same domain through a reverse proxy, so no CORS is needed there. In development the frontend dev server proxies `/api` to the Gateway (`http://localhost:8080`). The Gateway's CORS policy remains for development setups that use a different origin.
- Routes per app: `/api/auth/*` to Identity, `/api/blog/*` to Blog (prefix `/api/blog` stripped). A middleware in `Program.cs` returns 404 for infrastructure paths under `/api/<app>/` (see rule 10). Add a cluster and a catch-all route for every new service, and keep the middleware regex in sync if new infrastructure paths appear.

## Roles and apps

- Roles live in **Identity** (ASP.NET Identity role table) and are issued in the access token as `role` claims. Other services only read claims; they never assign roles.
- App keys: `blog`, `lazy-finance`, `english`. The same key is used in public paths (`/api/lazy-finance`), in the activation endpoint, and in role names.
- Roles: `blog-member`, `blog-writer`, `blog-admin`, `lazy-finance-member`, `english-member`, and `super-admin`.
- Role names live in `BuildingBlocks.Common` (`AppRoles`). The activation whitelist is `AppRoles.MemberRoleByApp`; the role is chosen by the server, never by the client.
- Hierarchy is expressed in **policies inside each service**, not by assigning several roles to one user. Example for Blog: `blog.comment` = member, writer, or admin; `blog.write` = writer or admin; `blog.moderate` = admin.
- `super-admin` satisfies every policy through one shared authorization handler in `BuildingBlocks.Common`. `AddJwtAuthentication` registers it automatically. Ownership checks written in code ("only my own post") must check `IsSuperAdmin()` explicitly.
- `super-admin` cannot be granted or removed through the API. It is created by the seeder, or by editing the database.
- Seeding (`Seeding:Enabled`) runs after migrations on startup. It creates every role and, when no super-admin exists, creates one from `SuperAdmin:Email`, `SuperAdmin:Password`, `SuperAdmin:DisplayName` (user-secrets locally, environment variables in Docker). It never promotes an existing account. `Seeding:Enabled` must be true at least on the first deployment, otherwise roles do not exist and activation fails.
- Activation: `POST /auth/apps/{app}/activate` (authenticated, allowed app keys only, assigns only the `*-member` role of that app, idempotent). The client then calls `/auth/refresh` to get a token containing the new role.
- Every role grant and removal writes an `AUDIT:` log line.
- Adding a role: add it to `AppRoles` (and to `MemberRoleByApp` if it is an activatable member role). The seeder creates it on the next start.
- Blog shows `DisplayName`, never the email. App-specific data in other services is created lazily on the first request, keyed by `UserId`.

## Blog service

- Ports: Blog 5002 locally (8080 inside Docker). Database `blog_db`, EF schema `blog`.
- Authentication through `AddJwtAuthentication` (Common). Policies live in `Blog.Api/Authorization/BlogPolicies.cs`: `blog.comment` (member, writer, admin), `blog.write` (writer, admin), `blog.moderate` (admin). Super-admin passes all of them.
- Use `IAuthorizationService` or `RequireAuthorization(policy)` with these policy names; never hard-code role names in endpoints.
- `GET /me` returns user id, display name, roles and `permissions` (`canComment`, `canWrite`, `canModerate`). The frontend uses it to decide which actions to show.
- `AuthorProfile (UserId, DisplayName)` is a local copy of the display name so Blog never calls Identity. It is created lazily and only for users who can comment, through the atomic upsert in `AuthorProfileStore.EnsureAsync`. Every write use case (posts, comments) must call `IAuthorProfileService.EnsureAsync` so author names stay fresh.
- Never store or return emails. Author names always come from `AuthorProfile`.
- Docker: `Jwt__MetadataAddress` points to `http://identity-api:8080/...` (internal host), never to the Gateway.
- Categories and tags (Phase 3). Public: `GET /categories`, `GET /tags?q=&limit=`. `blog.write`: `POST /tags` (get-or-create, 201 when created, 200 when it already existed). `blog.moderate`: category create/update/delete, tag rename/delete.
- Slugs come from `Blog.Domain.Slugs.SlugGenerator` (diacritics stripped, `đ` to `d`, `#` to `sharp`, `+` to `plus`, max 80). The **unique index on `Slug`** is the dedupe key, so names that differ only by case or diacritics collide. An empty slug (no letters or digits) is a validation error on `Name`. Renaming regenerates the slug. Lists are ordered by slug.
- Stores return `WriteOutcome` (`Success`, `NotFound`, `Conflict`) and translate the PostgreSQL unique violation themselves, so Application never sees Npgsql. Writes are atomic (`ExecuteUpdate`, `ExecuteDelete`, insert with conflict handling); never check existence first and write afterwards.
- Tag search matches the slug prefix of the generated slug, so queries work with or without diacritics.
- Do not enable `InvariantGlobalization` in Blog: slug generation relies on Unicode normalization (covered by `SlugGeneratorTests`).

## BuildingBlocks.Common: JWT validation for downstream services

Usage in a service:

```csharp
builder.Services.AddJwtAuthentication(builder.Configuration);
// ...
app.UseAuthentication();
app.UseAuthorization();
```

- Required config section `Jwt`: `Issuer`, `Audience`, `MetadataAddress` (Identity's `/.well-known/openid-configuration`), and `RequireHttpsMetadata` (false only for local plain HTTP).
- Identity publishes a minimal OIDC discovery document that points to `/.well-known/jwks.json`. The JwtBearer handler downloads and caches the keys and refreshes them when it sees an unknown `kid` (key rotation).
- Only RS256 is accepted (`ValidAlgorithms`). Signature, issuer, audience, and lifetime are always validated.
- `ClaimsPrincipal.GetUserId()` returns the user id from the `sub` claim. `ClaimsPrincipal.IsSuperAdmin()` tells whether the caller is a super-admin.
- Inside Docker, `MetadataAddress` uses the internal host name (for example `http://identity-api:8080/...`), never the Gateway.
- A service's Dockerfile must copy the `BuildingBlocks.Common` csproj before `dotnet restore`.

## Common commands

Run from the repository root.

```bash
# Build everything
dotnet build

# Start infrastructure only (recommended while developing)
docker compose up -d postgres

# Run the Identity API locally (http://localhost:5001)
dotnet run --project src/Services/Identity/Identity.Api

# Run the Gateway locally (http://localhost:8080); Identity must be running on port 5001
dotnet run --project src/Gateway/Gateway.Api

# Run the whole stack in Docker
docker compose up -d --build

# Add an EF Core migration
dotnet ef migrations add <MigrationName> \
  -p src/Services/Identity/Identity.Infrastructure \
  -s src/Services/Identity/Identity.Api \
  -o Persistence/Migrations

# Run the Blog API locally (http://localhost:5002); Identity must be running for token validation
dotnet run --project src/Services/Blog/Blog.Api

# Add a Blog migration
dotnet ef migrations add <MigrationName> \
  -p src/Services/Blog/Blog.Infrastructure \
  -s src/Services/Blog/Blog.Api \
  -o Persistence/Migrations

# Quick checks (internal, directly against Identity)
curl http://localhost:5001/health
curl http://localhost:5001/.well-known/jwks.json

# Quick check through the Gateway (public path)
curl -i http://localhost:8080/api/auth/me

# Run all tests (Docker must be running)
dotnet test
```

Notes:

- Inside Docker the database host is `postgres`; locally it is `localhost`.
- `Database:AutoMigrate` is enabled in Development and in the Docker Compose setup. Production migrations must be run as a separate, controlled step.
- `docker/postgres/init.sql` only runs when the Postgres volume is first created. Changing it or the DB password later requires `docker compose down -v`.
- Super-admin credentials: `dotnet user-secrets set "SuperAdmin:Email" ...` and `"SuperAdmin:Password" ...` on `Identity.Api` locally; `SUPERADMIN_EMAIL` and `SUPERADMIN_PASSWORD` in `.env` for Docker.

## Coding conventions

- Target `net9.0`, nullable reference types enabled, implicit usings enabled (set in `Directory.Build.props`).
- **Package versions are managed centrally** in `Directory.Packages.props`. Never put a `Version` attribute on a `PackageReference` in a `.csproj`. Add packages with `dotnet add package`, then verify the version landed in `Directory.Packages.props`.
- Use file-scoped namespaces and primary constructors for dependency injection.
- Use `async`/`await` end to end and pass a `CancellationToken` where a method touches I/O and the signature allows it.
- Use `DateTime.UtcNow` only; store and compare all times in UTC.
- Prefer small, focused classes. Do not introduce MediatR, AutoMapper, or similar libraries unless the maintainer asks.
- Validation: request shape checks (required, max length, format) use FluentValidation. Validators live in `Application` and are attached to endpoints with `.WithValidation<T>()` (an endpoint filter in `BuildingBlocks.Common.Http`). Business rules (duplicate email, password complexity) stay in the application service and ASP.NET Identity. Do not duplicate the password policy in validators. Each service must call AddValidatorsFromAssembly in AddApplication.
- Never swallow exceptions silently. Log with Serilog structured logging (`{UserId}` placeholders, not string concatenation).
- Follow the comment policy above: few comments, summaries only on special methods.

## Security rules

- **Never read, print, or commit** anything under `keys/`, the `.env` file, or user-secrets. Do not paste secret values into code, comments, logs, or commit messages.
- Never log passwords, raw refresh tokens, access tokens, or password hashes.
- Do not weaken security settings (token lifetime, lockout, password rules, signature validation) to make something "just work".
- Configuration values that are secrets go through user-secrets (local) or environment variables (Docker). Non-secret defaults go in `appsettings.json`.
- Treat all data from requests as untrusted.

## Testing

- Tests live under `tests/`. Currently: `tests/Identity.Tests`.
- Unit tests for pure logic (for example validators). Integration tests use **Testcontainers + real PostgreSQL**; no in-memory database.
- Integration tests share one `IdentityApiFactory` (one API host, one PostgreSQL container) through the `Identity API` xUnit collection. Every test class must carry `[Collection(ApiCollection.Name)]`.
- The test host receives its configuration through **environment variables**, because `Program.cs` reads configuration eagerly. It runs in the `Testing` environment with a throwaway RSA key.
- The test factory seeds roles and a super-admin from environment variables (`TestData.SuperAdminEmail`, `TestData.SuperAdminPassword`). Use `LoginSuperAdminAsync()` and `GrantRoleAsync()` in tests instead of touching the database. A role granted after a token was issued only appears in tokens obtained by refreshing.
- Every test creates its own user with a unique email. Never rely on database state left by another test.
- Tests call Identity directly, so they use unprefixed paths (`/auth/...`). The `/api` prefix exists only at the Gateway.
- `JwksConsumerTests` is a contract test: it starts a tiny host that uses `BuildingBlocks.Common` and validates tokens issued by Identity, including role-protected endpoints and the super-admin bypass, so changes to the JWKS, discovery, or role claims cannot silently break downstream services.
- Critical Identity scenarios covered: register, login, lockout, `/auth/me`, refresh rotation, reuse detection, concurrent refresh, logout, JWKS, role seeding, app activation, role management.
- `dotnet test` requires Docker to be running.
- `Blog.Tests` does not run Identity. `TestJwtIssuer` signs tokens with a throwaway key and serves the discovery document and JWKS through a stub `BackchannelHttpHandler`, so tests can also craft bad tokens (expired, wrong audience, foreign key). The contract between the real Identity and `BuildingBlocks.Common` is covered by `Identity.Tests/JwksConsumerTests`. Use `NewToken(userId, displayName, roles)` in tests instead of calling Identity. Tests call Blog directly with unprefixed paths (`/me`).
- Blog tests use UniqueSuffix() in names so tests never collide on the shared database, and the helpers AdminToken(), WriterToken(), MemberToken(), CreateCategoryAsync(), CreateTagAsync(). Never assert exact list counts for categories or tags, because other tests add rows.

## Known issues

- Refresh token race: if a losing concurrent request revokes the family before the winning request inserts its new token, the new token stays valid. Fix: after inserting the new token, re-check whether the family was revoked; if so, revoke the new token and return 401.
- Expired and used refresh tokens are never deleted (a cleanup job is planned).
- Role changes do not revoke access tokens that were already issued; they take effect after at most one access token lifetime (15 minutes), or immediately on the next refresh.
- Deleting a category will need to be blocked (409) once posts reference it: map the foreign key violation to WriteOutcome.Conflict in CategoryStore.DeleteAsync (Phase 4). Unused tags are never cleaned up.

## Git workflow

- Keep commits small and focused; one logical change per commit.
- Commit messages in English, imperative mood, for example: `Add refresh token rotation`.
- Do not commit build output (`bin/`, `obj/`), `.env`, or `keys/`.
- If a change adds an EF migration, commit the migration files together with the model change.

## How to work in this repo

1. Before large changes, briefly state the plan and which files will be touched.
2. Make the smallest change that fully solves the task. Do not refactor unrelated code.
3. After changing code, run `dotnet build` and fix all errors and new warnings.
4. If you change an entity or `DbContext` mapping, create a migration and review the generated file. A migration should only contain the intended changes.
5. If you add or change behavior, add or update tests when a `tests/` project exists.
6. Keep this file up to date when architecture decisions change.

## Roadmap

0. Phase 0 (done): public API under `/api`, Gateway strips the prefix.
1. Phase 1 (done): role system in Identity (`DisplayName`, role seeding, super-admin seeding, app activation, role management endpoints, super-admin handler and `AppRoles` in `BuildingBlocks.Common`).
2. Phase 2 (done): Blog service skeleton (four projects, `blog_db`, Dockerfile, Compose, Gateway route `/api/blog`, JWT via `BuildingBlocks.Common`, policies `blog.comment`, `blog.write`, `blog.moderate`, test infrastructure).
3. Phase 3 (next): categories and tags.
4. Phase 4: posts (workflow Draft, PendingReview, Published, Rejected, Unpublished; server-side HTML sanitizer; Vietnamese-aware slugs; pagination and filtering).
5. Phase 5: image upload (magic-byte validation, EXIF stripping, `IMediaStorage`).
6. Phase 6: comments (plain text, soft delete, moderation, rate limiting at the Gateway).
7. Phase 7: polish (full-text search, orphan media cleanup, edit-after-publish).
8. Later: fix the refresh token family race, cleanup of expired tokens, Gateway tests, CI, observability.