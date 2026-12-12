# Dloizides.ArchitectureTests

The house architecture rules, run as xUnit tests over [ArchUnitNET](https://github.com/TNG/ArchUnitNET).

| Rule | Fails when |
|---|---|
| PAT-LAYER-1 "Clean Architecture layer direction" | a Domain type uses an Application, Infrastructure or Web type; an Application type uses an Infrastructure or Web type; an Infrastructure type uses a Web type |

## Adopt

```xml
<PackageReference Include="Dloizides.ArchitectureTests" Version="1.0.0" />
```

Add one class to a test project that references every layer of the service:

```csharp
public sealed class HouseArchitectureTests : HouseRules<Program>;
```

The type argument is any type in the service's web assembly. Layers are found by assembly name next to
that assembly: the web assembly is `<Prefix>.Web` or `<Prefix>.API`, and the others are
`<Prefix>.Domain` or `<Prefix>.Core`, `<Prefix>.Application` or `<Prefix>.UseCases`, and
`<Prefix>.Infrastructure`. A missing layer is skipped. Other assemblies (`<Prefix>.Contracts`,
`<Prefix>.ServiceDefaults`) are not checked. The architecture is loaded once per test class type.

Built for xUnit 2.9.

## Clean Architecture layout and mappers (2.0.0, breaking)

`HouseRules<T>` adds three tests:
- `Layout_WhenLayersChecked_HasAllFourLayers`: ARCH-LAYER-1 needs Domain (alias Core), Application (alias UseCases), Infrastructure and Web (alias API or Api) next to the web assembly.
- `WebLayer_WhenDependenciesChecked_UsesInfrastructureOnlyInCompositionRoot`: only `Program` and `*ServiceCollectionExtensions` (and their nested types) may use Infrastructure types.
- `AllLayers_WhenMappingChecked_UseNoReflectionMapper`: MAP-1 fails any type using AutoMapper, Mapster, ExpressMapper or TinyMapper; map by hand or with Mapperly.

A service missing a layer or using a reflection mapper turns red on upgrade.

## Validator per request and tenant query filters

`HouseRules<T>` also fails when a type used as the request of an endpoint (`Endpoint<TRequest, ...>`) in the service's layer assemblies has a property not named `*Id` and no FastEndpoints `Validator<T>` (PAT-REVIEW-15). A bare FluentValidation `AbstractValidator<T>` does not count: FastEndpoints only registers it with `IncludeAbstractValidators = true`, so it never runs. For tenant data, add `public sealed class TenantFilterTests : TenantFilterRules<WebMarker> { protected override IReadOnlyModel CreateModel() => ...context.Model; }`: it fails for every root entity declared in the service's own layer assemblies (package entities are skipped) with a `TenantId` property and no query filter (PAT-REVIEW-12).

For an MVC service, add `public sealed class ControllerValidatorTests : ControllerRequestValidatorRules { protected override IEnumerable<Assembly> ServiceAssemblies => [typeof(Program).Assembly]; }`: it fails for every complex parameter of a public controller action (not `[NonAction]`, not `[FromRoute]`/`[FromHeader]`/`[FromServices]`) declared in those assemblies with a property not named `*Id` and no concrete class implementing FluentValidation `IValidator<T>`, the set `AddValidatorsFromAssembly` registers and a per-argument action filter resolves. A service built as one assembly without `.Domain`/`.Web` suffixes overrides `ServiceAssemblies` on `TenantFilterRules<T>` the same way.

To skip a type on purpose, override `Exemptions` (tenant filter, MVC validator) or `RequestValidatorExemptions` (validator) with `new ArchitectureExemption(typeof(T), "why it is safe")`; the reason is required. An exempted type that gains a filter or validator fails the `...Exemptions_..._EachStill...` test, so a stale exemption cannot linger.

## Repository composition and one controller per route

Both rules are opt-in, so adopting a new package version never turns a service red on its own.

`public sealed class RepositoryTests : RepositoryCompositionRules { protected override IEnumerable<Assembly> ServiceAssemblies => [typeof(Program).Assembly]; }` fails for every concrete class named `*Repository` (or implementing an interface named `*Repository`, generic ones included) whose public constructor takes another repository (C2 "A repository never takes another repository; combining is a service's job"). A decorator that takes only the repository interface it implements (`CachedOrderRepository : IOrderRepository` taking `IOrderRepository`) passes. A service that needs two repositories takes both.

`public sealed class RouteTests : ControllerRouteRules { protected override IEnumerable<Assembly> ServiceAssemblies => [typeof(Program).Assembly]; }` fails for every MVC controller (derives from `ControllerBase`) whose class-level `[Route]` template another controller also declares (C3 "One controller per route prefix; new actions on a resource join its controller"). `[controller]` is replaced by the class name minus `Controller`; the comparison ignores case and leading/trailing `/`. A `[Route]` inherited from a base controller counts. A FastEndpoints service has no controllers, so the rule passes with nothing to check. Templates are compared whole: `api/parks` and `api/parks/{id}/reports` do not clash, and `[area]` is not substituted. A template that is only a version segment (`v1`, `v2`, `api/v1`) counts as no class route and is never flagged (RT-C3-AML-2); `v1/jobs` on two controllers still fails.

`public sealed class DatabaseAccessTests : RepositoryOnlyDatabaseRules { protected override IEnumerable<Assembly> ServiceAssemblies => [typeof(Program).Assembly]; }` fails for every class not named `*Repository` or `*Store` whose constructor (primary constructors included) or field takes a `DbContext` subclass or `IDbContextFactory<T>` (REPO-ONLY-1 "Only repositories touch the database"). Not checked: `DbContext` subclasses, `IEntityTypeConfiguration<T>` and `IDesignTimeDbContextFactory<T>` implementations, `Migration` and `ModelSnapshot` subclasses, compiler-generated types. Types are matched by EF Core type name, so any EF Core version works. The analyzer twin is DLZ0015 in `Dloizides.Analyzers`. Freeze today's offenders in `Exemptions`; the list only shrinks.

`public sealed class ControllerServiceTests : ControllerServiceRules { protected override IEnumerable<Assembly> ServiceAssemblies => [typeof(Program).Assembly]; }` fails for every MVC controller (derives from `ControllerBase`) or FastEndpoints endpoint (derives from `Endpoint<...>` or `EndpointWithoutRequest`) whose public constructor (primary constructors included) takes a type named `*Repository` or implementing an interface named `*Repository` (CONTROLLER-SERVICE-1 "A controller calls a service, never a repository"). The controller calls a service; the service takes the repository. Not checked: property injection and `Resolve<T>()` inside a handler. Freeze today's offenders in `Exemptions`; the list only shrinks.

All four take `Exemptions` as a baseline of known offenders (`new ArchitectureExemption(typeof(T), "why")`); an exempted type that stops offending fails the `...Exemptions_..._EachStill...` test.

## Re-implemented packages

`ReimplementedPackageRules.AssertNone(typeof(Program).Assembly)` fails for every type in that assembly that re-implements a shared package listed in `ReimplementedPackages.All` (QUAL-ADOPT-1 "Fail lint/arch tests when an app re-implements an existing package"): a local `RealmAuthorizationHandler`/`RealmAuthorizationExtensions` (use `Identity.Keycloak`), an own `ApiKeyAuthMiddleware`/`ApiKeyAuthenticationHandler` (use `Dloizides.ApiKeys`), a method body that builds an NSwag `OpenApiOAuthFlow` (the Swagger OAuth2/PKCE block, owned by `ApiDocs.AspNetCore`), and the `LogStress` debug endpoint (delete it). `ReimplementedPackageRules.MissingIn(assembly)` returns the findings. Pass `new ArchitectureExemption(typeof(T), "why")` for a type kept on purpose; an exemption that matches nothing fails too.

```csharp
[Fact]
public void Service_WhenPackagesChecked_ReimplementsNone() => ReimplementedPackageRules.AssertNone(typeof(Program).Assembly);
```

## Third-party scope and shrink-only baseline (2.0.0)

`ThirdParty_WhenScopesChecked_IsUsedOnlyInItsScopedLayers` (rule `ThirdParty_OnlyThroughWrapper`, DEP-GOV-1 wrapper rule): a `dependency-allowlist.json` nuget entry may carry `"scope": ["Infrastructure"]` (values `Domain`, `Application`, `Infrastructure`, `Web`); any type in another layer that uses a type of that package fails. A key ending in `*` matches type names by prefix, any other key by namespace. Wire it with `protected override IEnumerable<ThirdPartyScope> ThirdPartyScopes => ThirdPartyScope.FromAllowlist(File.ReadAllText(path));`.

Baseline: `protected override string? BaselinePath => "<repo>/architecture-baseline.json";` freezes today's findings per rule. A finding not in the file fails its rule; an entry no longer found fails `Baseline_WhenFindingsChecked_HasNoStaleEntry`, so the file only shrinks. Generate or shrink it with:

`DLOIZIDES_ARCH_BASELINE_WRITE_ENABLED=true dotnet test --filter "FullyQualifiedName~Baseline_WhenWriteEnabled_WritesEveryCurrentFinding"`
