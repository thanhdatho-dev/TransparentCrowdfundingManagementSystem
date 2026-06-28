---
name: architecture-conventions
description: Clean Architecture + CQRS conventions the user requires all code to follow in this crowdfunding WebAPI
metadata:
  type: feedback
---

The user explicitly required (2026-06-09) a firm commitment to follow this project's architecture for all work. It is Clean Architecture + CQRS (MediatR), vertical-slice feature folders, dependencies pointing inward.

**Why:** The user cares strongly about architectural consistency and asked me to commit before writing any code.

**How to apply:**
- **Domain** (no outward deps): rich entities extend `BaseEntity`/`AuditableBaseEntity`, private setters, private ctor + static factory methods (e.g. `User.Register`) that `RaiseDomainEvent`. Value objects (`Email`, `WalletAddress`) = private ctor + static `Create`/`TryCreate`, validate by throwing `ArgumentException`. Domain events (`IDomainEvent`/`BaseDomainEvent`), domain exceptions (`BusinessRuleViolationException`, `EntityNotFoundException`) + `ErrorCodes`. Repository **interfaces** only (`IUnitOfWork`, `IUserRepository`, `IGenericRepositoryAsync`).
- **Application**: one folder per use-case `Features/<Area>/Commands|Queries/<Name>/` with a `record` Command/Query (`IRequest<T>`), a `…Handler` (`IRequestHandler`), and a FluentValidation `…Validator`. Event handlers under `Features/<Area>/Events`. Pipeline behaviors (Validation, Logging). Service interfaces (`IEmailService` etc.) defined here. Handlers throw exceptions instead of returning error codes; use `IUnitOfWork` + service interfaces.
- **Infrastructure**: implementations only. Repositories behind `IUnitOfWork`; `SaveChangesAsync` dispatches domain events after persistence. EF `DbContext` + `IEntityTypeConfiguration`, Identity (`AppUser`/`UserManager`), `Mappers` (domain ↔ persistence), strongly-typed `Options` bound via `services.Configure<T>(section)`, DI in `AddInfrastructure`.
- **API**: thin controllers use `ISender` to dispatch; map `Models/Requests/*` → commands; return `IActionResult`; no business logic. `ExceptionHandlingMiddleware` maps exceptions → HTTP.

Email is provider-agnostic MailKit SMTP ([[gmail-smtp-email-config]]); SES→Gmail was a config-only change.
