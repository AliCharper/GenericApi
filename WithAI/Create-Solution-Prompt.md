# Build a generic .NET 11 Web API (Clean Architecture) from this file

You are an AI coding assistant. This file contains everything needed to create a complete, working solution: a .NET 11 Web API
in which the developer only writes entity classes. Repository, service, endpoints, request and response shapes, mapping,
validation, filtering, sorting, paging and error handling are generic and driven by reflection. There are no DTO classes and no
mapping, mediator or validation packages; the only packages are EF Core.

Your job is to reproduce the 45 files in the "Files" section exactly, under a name the user chooses, then build and
verify the result. You are not designing anything. The code is finished and tested.

## Step 1. Ask for the solution name, then wait

Before doing anything else, ask the user exactly one question:

> What should the solution be called? (PascalCase, letters and digits only, for example `ShopApi`)

Stop and wait for the answer. Do not pick a name yourself and do not use `GenericApi` or the placeholder as the name.
Accept the answer only if it starts with a letter and contains only letters and digits; otherwise explain and ask again.
If the user also names a folder, create the solution there. Otherwise create a folder with the solution's name in the current
directory. If that folder already exists and is not empty, tell the user and ask before writing into it.

## Step 2. Check the tools

- Run `dotnet --version`. It must be 11.0 or later. If it is not, stop and tell the user to install the .NET 11 SDK.
- The database is the user's concern, not yours. The solution is configured for SQL Server LocalDB
  (`appsettings.json`, `ConnectionStrings:Default`). Never ask the user for a connection string, never change that setting,
  and never install or start a database. If no database is reachable, you still create and build everything (see step 4).

## Step 3. Create the files

Every file is given below between a line `===== FILE: <path> =====` and a line `===== END FILE =====`.
The two marker lines are not part of the file.

- Wherever the text `__SOLUTION__` appears, in a path or inside a file, replace it with the user's name.
  For the name `ShopApi`, `src/__SOLUTION__.Api/Program.cs` becomes `src/ShopApi.Api/Program.cs` and
  `namespace __SOLUTION__.Domain.Common;` becomes `namespace ShopApi.Domain.Common;`.
- Apart from that replacement, write each file character for character. Do not reformat, rename, reorder, shorten, summarise,
  "improve", add comments, add packages, change versions, or leave anything out. Do not replace code with a placeholder such as
  "rest of the file unchanged".
- Create all 45 files. When you have finished, count them and search the folder for `__SOLUTION__`: there must be no match.

If you cannot create files and run commands yourself (a chat without tools), say so first. Then output every file in full,
one at a time, each with its final path and with the name already replaced, followed by the commands of step 4 for the user to
run. Do not abbreviate any file.

## Step 4. Build, create the database, verify

Run these from the solution folder, in this order. Stop at the first failure and show the user the output.
Items 1 to 3 need no database and are always done.

1. `dotnet tool restore`
2. `dotnet build` — must finish with 0 errors.
3. `dotnet ef migrations add Initial -p src/<Name>.Infrastructure -s src/<Name>.Api -o Persistence/Migrations`
4. Start the API: `dotnet run --project src/<Name>.Api --launch-profile http`. It listens on `http://localhost:5124` and, in
   Development, creates the database and applies the migration at startup. If the port is in use, tell the user; do not stop
   programs you did not start.
   If the API cannot start because the database is not reachable (no LocalDB on this machine, or a connection error at
   startup), that is not a failure of your work: skip items 5 and 6, do not try to fix it, and go to step 5.
5. Send these requests and compare. Use the ids returned by your own requests.

| # | Request | Expected |
|---|---------|----------|
| 1 | `GET /api/_meta` | 200. Lists the entities, among them routes `categories`, `customers`, `employees`, `orders`, `products`, `suppliers`, `warehouses` |
| 2 | `POST /api/categories` with `{"name":"Drinks"}` | 201, body has `id` |
| 3 | the same request again | 409, `"code":"conflict"` |
| 4 | `POST /api/products` with `{"name":"","price":-5,"categoryId":<category id>}` | 400, `"code":"validation"`, `errors` has `name`, `sku` and `price` |
| 5 | `POST /api/products` with `{"name":"Tea","sku":"TEA-1","price":10,"costPrice":4,"stock":5,"categoryId":<category id>}` | 201. Body has a nested `category` object and no `costPrice` |
| 6 | `POST /api/orders` with `{"customerName":"Sara","items":[{"productId":<product id>,"quantity":2}]}` | 201. `totalPrice` is 20, `status` is `Pending`, `items` has one element |
| 7 | `GET /api/products/<product id>` | 200, `stock` is 3 |
| 8 | `POST /api/orders/<order id>/confirm` (no body) | 200, `status` is `Confirmed` |
| 9 | `GET /api/products?price.gte=5&sort=-price` | 200, `totalCount` is 1 |
| 10 | `GET /api/order-items` | 404 |

6. Stop the API you started.

If a build error or a failed check appears, the most likely cause is a file that was not copied exactly. Compare it with this
document and correct the copy. Do not work around a problem by changing the design. If something still fails, report it to the
user as it is; do not claim success.

## Step 5. Tell the user what they have

Finish with a short message, in the language the user has been writing in, that says:

- where the solution is and how to run it (`dotnet run --project src/<Name>.Api --launch-profile http`, or open the `.slnx`
  in Visual Studio and run the `http` profile), and that `GET http://localhost:5124/api/_meta` shows every entity's contract;
- the result of the ten checks. If you skipped them because no database was reachable, say exactly that: the solution is
  created and builds, it has not been run, and the one thing left for them is to put their SQL Server connection string in
  `src/<Name>.Api/appsettings.json` under `ConnectionStrings:Default` and start the app, which then creates the database itself;
- that from now on they only add entities: a class deriving from `BaseEntity` in `src/<Name>.Domain/Entities`, then
  `./migrate.ps1`, then run. `README.md` in the solution folder lists the attributes and the rules;
- that code is written only for business rules, in `src/<Name>.Application/Business` (see `ProductService` and `OrderService`);
- that the example entities (Category, Product, Order, OrderItem, Customer, Supplier, Warehouse, Employee) can stay or be
  deleted. Deleting Product, Order or OrderItem also means deleting `ProductService` and `OrderService`;
- what is not included: authentication, OpenAPI/Swagger, automated tests.

## Later requests in the same conversation

When the user asks for a new entity, follow `README.md`: add one class to `Domain/Entities`, add a migration, build and try the
new routes. Never add a repository, service, endpoint, DTO or mapping class for an entity. A service class is added only when
the user states a business rule.

## Files

===== FILE: .gitignore =====
bin/
obj/
.vs/
*.user
===== END FILE =====

===== FILE: __SOLUTION__.slnx =====
<Solution>
  <Folder Name="/src/">
    <Project Path="src/__SOLUTION__.Api/__SOLUTION__.Api.csproj" />
    <Project Path="src/__SOLUTION__.Application/__SOLUTION__.Application.csproj" />
    <Project Path="src/__SOLUTION__.Domain/__SOLUTION__.Domain.csproj" />
    <Project Path="src/__SOLUTION__.Infrastructure/__SOLUTION__.Infrastructure.csproj" />
  </Folder>
</Solution>
===== END FILE =====

===== FILE: README.md =====
# __SOLUTION__

.NET 11 Web API, Clean Architecture. Entities are discovered by reflection; repository, service,
endpoints, request/response shapes and mapping are all generic. Code is written only for business rules.

No mapping/mediator/validation NuGet packages (no AutoMapper, MediatR, FluentValidation, ...). Only EF Core.

## Layers

- `src/__SOLUTION__.Domain` — `Common/BaseEntity.cs`, `Common/ApiAttributes.cs`, `Entities/*`
- `src/__SOLUTION__.Application` — `Metadata` (reflection), `Mapping/EntityMapper`, `Querying`, `Services/GenericService<T>`, `Business/*` (business rules), `Exceptions`
- `src/__SOLUTION__.Infrastructure` — EF Core: `AppDbContext` (model built from the registry, no DbSets), `EfRepository<T>`, `UnitOfWork`, migrations
- `src/__SOLUTION__.Api` — `Endpoints/EntityEndpoints` (generic CRUD + `[Action]` methods), `ErrorHandling/GlobalExceptionHandler`. No per-entity files belong here.

## Adding an entity

1. Add a class deriving from `BaseEntity` in `Domain/Entities`. Nothing else is registered by hand.
2. Property attributes:
   - `[Api(ApiIn.Create | ApiIn.Update | ApiIn.Response)]` — which shapes the property is in. No attribute = all. `ApiIn.Request` = Create|Update, `ApiIn.None` = hidden.
   - `[Filterable]`, `[Sortable]`, `[Searchable]` (strings), `[Unique]`
   - DataAnnotations for validation: `[Required]`, `[MaxLength]`, `[Range]`
   - Required strings: `[Required] public string Name { get; set; } = string.Empty;` (not the `required` keyword).
   - A reference is `public int CategoryId { get; set; }` plus `public Category? Category { get; set; }`.
     Put `[Include]` on the navigation to return the related record inside the response (`"category": { ... }`, flat).
   - Owned children: `[Children] public List<OrderItem> Items { get; set; } = [];`. The child class needs
     `public int OrderId { get; set; }` (named `{Parent}Id`; never exposed) and optionally `public Order? Order { get; set; }`.
     Children are nested in create/update/response, validated with paths like `items[1].quantity`, saved in one
     transaction and cascade-deleted. A child entity gets no endpoints of its own. In an update, `items` (when present)
     is the new full list: an element with `id` updates that child, without `id` adds one, missing ones are deleted.
     `[Unique]` is not checked on children by the service (the unique index still applies).
3. Business rules: a class in `Application/Business` deriving from `GenericService<T>`, overriding
   `BeforeCreateAsync` / `BeforeUpdateAsync(entity, original)` / `BeforeDeleteAsync`. It is picked up automatically.
   Throw `ValidationException`, `BusinessRuleException`, `ConflictException` or `NotFoundException`; never catch to shape a response.
   Non-CRUD operations: a public method on that service marked `[Action]`, shaped
   `Task<TEntity> NameAsync(int id, CancellationToken ct)`. It is mapped automatically as `POST /api/{route}/{id}/{name}`
   (see `OrderService.ConfirmAsync`). Do not write endpoint code for it. `IEndpointModule` is only for endpoints that fit neither.
4. Migration, from this folder:
   `dotnet ef migrations add <Name> -p src/__SOLUTION__.Infrastructure -s src/__SOLUTION__.Api -o Persistence/Migrations`
   Migrations are applied at startup in Development (SQL Server LocalDB, connection string `Default`).
5. `dotnet build`, run (`dotnet run --project src/__SOLUTION__.Api --launch-profile http`, port 5124) and exercise the new routes. `GET /api/_meta` shows every entity's contract.

## Entity-level settings

`[ApiEntity(Route = "...", Operations = ApiOps.List | ApiOps.Get, PageSize = 50, DefaultSort = "-createdAt")]` on the class.
All optional. An operation left out of `Operations` is not mapped (405). `DefaultSort` fields must be `[Sortable]`.

## Migrations

After adding or changing an entity run `./migrate.ps1` (PowerShell) from this folder. It names and creates the migration;
`./migrate.ps1 -Apply` also updates the database. Without PowerShell, use the `dotnet ef migrations add` command above.
===== END FILE =====

===== FILE: dotnet-tools.json =====
{
  "version": 1,
  "isRoot": true,
  "tools": {
    "dotnet-ef": {
      "version": "11.0.1",
      "commands": [
        "dotnet-ef"
      ],
      "rollForward": false
    }
  }
}
===== END FILE =====

===== FILE: migrate.ps1 =====
<#
.SYNOPSIS
    Run this after adding or changing an entity. It creates the EF Core migration.

.EXAMPLE
    ./migrate.ps1                  # name is chosen for you: AddCustomer, AddCustomerAndSupplier, Update_20261216_1042
    ./migrate.ps1 AddCustomerCity  # your own name
    ./migrate.ps1 -Apply           # also update the database now (otherwise it happens when the app starts)
#>
param(
    [Parameter(Position = 0)]
    [string] $Name,
    [switch] $Apply
)

$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot

$ef = @('--project', 'src/__SOLUTION__.Infrastructure', '--startup-project', 'src/__SOLUTION__.Api')

dotnet tool restore | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }

Write-Host 'Building and comparing the entities with the last migration...' -ForegroundColor Cyan
$check = dotnet ef migrations has-pending-model-changes @ef 2>&1
if ($LASTEXITCODE -eq 0) {
    Write-Host 'Nothing to do: the entities match the last migration.' -ForegroundColor Green
    return
}
if (($check -join "`n") -match 'Build failed') {
    $check | Write-Host
    throw 'The build failed. Fix the errors above and run again.'
}

if (-not $Name) {
    # Entities in the code that the last migration does not know yet.
    $inCode = Get-ChildItem 'src/__SOLUTION__.Domain/Entities' -Filter *.cs |
        Select-String -Pattern 'class\s+(\w+)\s*:\s*BaseEntity' -AllMatches |
        ForEach-Object { $_.Matches } | ForEach-Object { $_.Groups[1].Value }

    $snapshot = Get-ChildItem 'src/__SOLUTION__.Infrastructure/Persistence/Migrations' -Filter *ModelSnapshot.cs |
        Get-Content -Raw
    $known = [regex]::Matches("$snapshot", 'modelBuilder\.Entity\("[\w.]*\.(\w+)"') |
        ForEach-Object { $_.Groups[1].Value } | Sort-Object -Unique

    $new = @($inCode | Where-Object { $_ -notin $known } | Sort-Object)
    $Name = if ($new.Count -gt 0 -and $new.Count -le 3) { 'Add' + ($new -join 'And') }
            elseif ($new.Count -gt 3) { "Add$($new.Count)Entities_" + (Get-Date -Format 'yyyyMMdd_HHmm') }
            else { 'Update_' + (Get-Date -Format 'yyyyMMdd_HHmm') }
}

Write-Host "Creating migration '$Name'..." -ForegroundColor Cyan
dotnet ef migrations add $Name @ef --output-dir Persistence/Migrations --no-build
if ($LASTEXITCODE -ne 0) { throw "Migration '$Name' was not created." }

if ($Apply) {
    Write-Host 'Updating the database...' -ForegroundColor Cyan
    dotnet ef database update @ef
    if ($LASTEXITCODE -ne 0) { throw 'The database was not updated.' }
    Write-Host "Done: '$Name' created and applied." -ForegroundColor Green
}
else {
    Write-Host "Done: '$Name' created. It is applied when the app starts (or run ./migrate.ps1 -Apply)." -ForegroundColor Green
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Api/Endpoints/EndpointModules.cs =====
using __SOLUTION__.Application.Abstractions;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Api.Endpoints;

/// <summary>
/// For the rare endpoint that is neither CRUD nor an <c>[Action]</c> on a business service
/// (a report, a file download, ...). Implement this anywhere in the Api project; every
/// implementation is found by reflection and mapped under <c>/api</c>.
/// </summary>
public interface IEndpointModule
{
    void Map(IEndpointRouteBuilder api);
}

public static class EndpointModules
{
    public static IEndpointRouteBuilder MapEndpointModules(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        var modules = typeof(EndpointModules).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsAssignableTo(typeof(IEndpointModule)));

        foreach (var module in modules)
            ((IEndpointModule)Activator.CreateInstance(module)!).Map(api);

        return app;
    }
}

/// <summary><c>GET /api/_meta</c> — the contract of every entity, as derived from its attributes.</summary>
public sealed class MetaEndpoints : IEndpointModule
{
    public void Map(IEndpointRouteBuilder api)
    {
        api.MapGet("/_meta", (EntityRegistry registry) => registry.Entities.Where(e => !e.IsChild).Select(e => new
        {
            entity = e.Name,
            route = $"/api/{e.Route}",
            operations = e.Operations.ToString(),
            pageSize = e.DefaultPageSize,
            defaultSort = e.DefaultSort,
            create = Describe(e, ApiIn.Create),
            update = Describe(e, ApiIn.Update),
            response = Describe(e, ApiIn.Response),
            filterable = Names(e, f => f.IsFilterable),
            sortable = Names(e, f => f.IsSortable),
            searchable = Names(e, f => f.IsSearchable),
            actions = EntityAction.Find(e.Type).Select(a => $"POST /api/{e.Route}/{{id}}/{a.Name}"),
        })).WithTags("Meta");
    }

    private static Dictionary<string, object> Describe(EntityMetadata entity, ApiIn where, System.Reflection.PropertyInfo? skip = null, bool deep = true)
    {
        var shape = new Dictionary<string, object>();
        foreach (var f in entity.FieldsIn(where).Where(f => f.Property != skip))
            shape[f.JsonName] = f.TypeName + (f.IsRequired ? ", required" : f.AllowsNull ? ", nullable" : string.Empty);

        if (!deep) return shape;

        if (where == ApiIn.Response)
            foreach (var include in entity.Includes)
                shape[include.JsonName] = Describe(include.Target, where, deep: false);

        foreach (var children in entity.Children.Where(c => c.In.HasFlag(where)))
        {
            // In an update, an element with an id changes that child; without one it is added.
            var item = Describe(children.Target, where, children.ForeignKey);
            if (where == ApiIn.Update)
                item = new Dictionary<string, object>(item.Prepend(KeyValuePair.Create("id", (object)"int, omit to add a new one")));
            shape[children.JsonName] = new[] { item };
        }

        return shape;
    }

    private static IEnumerable<string> Names(EntityMetadata entity, Func<FieldMetadata, bool> predicate)
        => entity.FieldsIn(ApiIn.Response).Where(predicate).Select(f => f.JsonName);
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Api/Endpoints/EntityEndpoints.cs =====
using System.Reflection;
using System.Text.Json;
using __SOLUTION__.Application.Abstractions;
using __SOLUTION__.Application.Mapping;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Application.Querying;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Api.Endpoints;

/// <summary>Maps list / get / create / replace / patch / delete for every entity in the registry.</summary>
public static class EntityEndpoints
{
    public static IEndpointRouteBuilder MapEntityEndpoints(this IEndpointRouteBuilder app)
    {
        var registry = app.ServiceProvider.GetRequiredService<EntityRegistry>();
        var api = app.MapGroup("/api");
        var mapEntity = typeof(EntityEndpoints).GetMethod(nameof(MapEntity), BindingFlags.NonPublic | BindingFlags.Static)!;

        // Children are reached through their parent only.
        foreach (var meta in registry.Entities.Where(e => !e.IsChild))
            mapEntity.MakeGenericMethod(meta.Type).Invoke(null, [api, meta]);

        return app;
    }

    private static void MapEntity<T>(RouteGroupBuilder api, EntityMetadata meta) where T : BaseEntity, new()
    {
        var group = api.MapGroup("/" + meta.Route).WithTags(meta.Name);
        var ops = meta.Operations; // [ApiEntity(Operations = ...)]; an endpoint left out is simply not mapped

        if (ops.HasFlag(ApiOps.List)) group.MapGet("/", async (HttpRequest request, IService<T> service, EntityMapper mapper, CancellationToken ct) =>
        {
            var query = request.Query.Select(q => KeyValuePair.Create(q.Key, (string?)q.Value.ToString()));
            var page = await service.ListAsync(QueryOptionsParser.Parse(meta, query), ct);

            return Results.Ok(new PagedResult<Dictionary<string, object?>>(
                page.Items.Select(mapper.ToResponse).ToList(), page.Page, page.PageSize, page.TotalCount));
        });

        if (ops.HasFlag(ApiOps.Get)) group.MapGet("/{id:int}", async (int id, IService<T> service, EntityMapper mapper, CancellationToken ct) =>
            Results.Ok(mapper.ToResponse(await service.GetAsync(id, ct))));

        if (ops.HasFlag(ApiOps.Create)) group.MapPost("/", async (JsonElement body, IService<T> service, EntityMapper mapper, CancellationToken ct) =>
        {
            var created = await service.CreateAsync(mapper.Create<T>(body), ct);
            return Results.Created($"/api/{meta.Route}/{created.Id}", mapper.ToResponse(created));
        });

        // PUT replaces every updatable field; PATCH changes only the fields that are sent.
        if (ops.HasFlag(ApiOps.Update)) group.MapPut("/{id:int}", async (int id, JsonElement body, IService<T> service, EntityMapper mapper, CancellationToken ct) =>
            Results.Ok(mapper.ToResponse(await service.UpdateAsync(id, e => mapper.Update(e, body, partial: false), ct))));

        if (ops.HasFlag(ApiOps.Update)) group.MapPatch("/{id:int}", async (int id, JsonElement body, IService<T> service, EntityMapper mapper, CancellationToken ct) =>
            Results.Ok(mapper.ToResponse(await service.UpdateAsync(id, e => mapper.Update(e, body, partial: true), ct))));

        if (ops.HasFlag(ApiOps.Delete)) group.MapDelete("/{id:int}", async (int id, IService<T> service, CancellationToken ct) =>
        {
            await service.DeleteAsync(id, ct);
            return Results.NoContent();
        });

        // Business operations: every [Action] method of the entity's business service.
        foreach (var action in EntityAction.Find<T>())
        {
            group.MapPost($"/{{id:int}}/{action.Name}", async (int id, HttpContext context, EntityMapper mapper, CancellationToken ct) =>
            {
                var service = context.RequestServices.GetRequiredService(action.ServiceType);
                var run = action.Method.CreateDelegate<Func<int, CancellationToken, Task<T>>>(service);
                return Results.Ok(mapper.ToResponse(await run(id, ct)));
            });
        }
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Api/ErrorHandling/GlobalExceptionHandler.cs =====
using __SOLUTION__.Application.Exceptions;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace __SOLUTION__.Api.ErrorHandling;

/// <summary>
/// The single place where exceptions become HTTP responses (RFC 9457 ProblemDetails).
/// Nothing else in the solution catches exceptions to shape a response.
/// </summary>
internal sealed class GlobalExceptionHandler(
    IProblemDetailsService problemDetails,
    IHostEnvironment environment,
    ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        // The client went away; there is nobody to answer.
        if (exception is OperationCanceledException && context.RequestAborted.IsCancellationRequested)
            return true;

        var (status, code, title) = exception switch
        {
            AppException app => (app.StatusCode, app.Code, app.Message),
            BadHttpRequestException bad => (bad.StatusCode, "bad_request", "The request could not be read. Check that the body is valid JSON."),
            _ => (StatusCodes.Status500InternalServerError, "internal_error", "An unexpected error occurred."),
        };

        if (status >= 500)
            logger.LogError(exception, "Unhandled exception on {Method} {Path}", context.Request.Method, context.Request.Path);
        else
            logger.LogInformation("{Code} on {Method} {Path}: {Message}", code, context.Request.Method, context.Request.Path, exception.Message);

        var problem = new ProblemDetails { Status = status, Title = title };
        problem.Extensions["code"] = code;

        if (exception is ValidationException validation)
            problem.Extensions["errors"] = validation.Errors;

        // Internal details only ever leave the machine in Development.
        if (status >= 500 && environment.IsDevelopment())
            problem.Detail = exception.ToString();

        context.Response.StatusCode = status;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Api/__SOLUTION__.Api.csproj =====
<Project Sdk="Microsoft.NET.Sdk.Web">

  <ItemGroup>
    <ProjectReference Include="..\__SOLUTION__.Infrastructure\__SOLUTION__.Infrastructure.csproj" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.Design" Version="11.0.1">
      <IncludeAssets>runtime; build; native; contentfiles; analyzers; buildtransitive</IncludeAssets>
      <PrivateAssets>all</PrivateAssets>
    </PackageReference>
  </ItemGroup>

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

</Project>
===== END FILE =====

===== FILE: src/__SOLUTION__.Api/Program.cs =====
using System.Text.Json.Serialization;
using __SOLUTION__.Api.Endpoints;
using __SOLUTION__.Api.ErrorHandling;
using __SOLUTION__.Application;
using __SOLUTION__.Domain.Common;
using __SOLUTION__.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Entities are discovered in the Domain assembly; everything else follows from them.
builder.Services.AddApplication(typeof(BaseEntity).Assembly);
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddProblemDetails(options => options.CustomizeProblemDetails = context =>
    context.ProblemDetails.Extensions["traceId"] = context.HttpContext.TraceIdentifier);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages(); // 404/405 for unknown routes are ProblemDetails too

if (app.Environment.IsDevelopment())
    await app.Services.MigrateDatabaseAsync();

app.MapEntityEndpoints();
app.MapEndpointModules();

app.Run();
===== END FILE =====

===== FILE: src/__SOLUTION__.Api/Properties/launchSettings.json =====
{
  "$schema": "https://json.schemastore.org/launchsettings.json",
  "profiles": {
    "http": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "applicationUrl": "http://localhost:5124",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    },
    "https": {
      "commandName": "Project",
      "dotnetRunMessages": true,
      "launchBrowser": true,
      "applicationUrl": "https://localhost:7207;http://localhost:5124",
      "environmentVariables": {
        "ASPNETCORE_ENVIRONMENT": "Development"
      }
    }
  }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Api/appsettings.Development.json =====
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Api/appsettings.json =====
{
  "ConnectionStrings": {
    "Default": "Server=(localdb)\\MSSQLLocalDB;Database=__SOLUTION__;Trusted_Connection=True;TrustServerCertificate=True"
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning",
      "Microsoft.EntityFrameworkCore.Database.Command": "Warning"
    }
  },
  "AllowedHosts": "*"
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Abstractions/ActionAttribute.cs =====
using System.Reflection;
using System.Text;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Abstractions;

/// <summary>
/// Marks a method of a business service as an operation on one record. It is exposed automatically as
/// <c>POST /api/{entities}/{id}/{name}</c> — no endpoint code needed. The method must look like
/// <c>Task&lt;TEntity&gt; NameAsync(int id, CancellationToken ct)</c>.
/// </summary>
/// <param name="name">Route segment; default is the method name in kebab-case without "Async".</param>
[AttributeUsage(AttributeTargets.Method)]
public sealed class ActionAttribute(string? name = null) : Attribute
{
    public string? Name { get; } = name;
}

/// <summary>An <see cref="ActionAttribute"/> method found on the business service of an entity.</summary>
public sealed record EntityAction(string Name, Type ServiceType, MethodInfo Method)
{
    /// <summary>Finds the actions of <typeparamref name="T"/> by scanning the Application assembly.</summary>
    public static IReadOnlyList<EntityAction> Find<T>() where T : BaseEntity => Find(typeof(T));

    public static IReadOnlyList<EntityAction> Find(Type entityType)
    {
        var contract = typeof(IService<>).MakeGenericType(entityType);
        var returnType = typeof(Task<>).MakeGenericType(entityType);
        var actions = new List<EntityAction>();

        var services = typeof(EntityAction).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false } && t.IsAssignableTo(contract));

        foreach (var service in services)
        {
            foreach (var method in service.GetMethods(BindingFlags.Public | BindingFlags.Instance))
            {
                var attribute = method.GetCustomAttribute<ActionAttribute>();
                if (attribute is null) continue;

                var parameters = method.GetParameters().Select(p => p.ParameterType);
                if (method.ReturnType != returnType || !parameters.SequenceEqual([typeof(int), typeof(CancellationToken)]))
                    throw new InvalidOperationException(
                        $"[Action] {service.Name}.{method.Name} must be 'Task<{entityType.Name}> {method.Name}(int id, CancellationToken ct)'.");

                actions.Add(new EntityAction(attribute.Name ?? ToKebab(method.Name), service, method));
            }
        }

        return actions;
    }

    // ConfirmAsync -> confirm, MarkAsPaidAsync -> mark-as-paid
    private static string ToKebab(string methodName)
    {
        if (methodName.EndsWith("Async", StringComparison.Ordinal)) methodName = methodName[..^5];
        var sb = new StringBuilder();
        for (var i = 0; i < methodName.Length; i++)
        {
            if (char.IsUpper(methodName[i]) && i > 0) sb.Append('-');
            sb.Append(char.ToLowerInvariant(methodName[i]));
        }

        return sb.ToString();
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Abstractions/IRepository.cs =====
using System.Linq.Expressions;
using __SOLUTION__.Application.Querying;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Abstractions;

/// <summary>Data access for one entity type. Implemented once, generically, in Infrastructure.</summary>
public interface IRepository<T> where T : BaseEntity
{
    /// <summary>
    /// Returns the tracked entity, with its children and included references loaded,
    /// so changes to it are saved by <see cref="IUnitOfWork"/>.
    /// </summary>
    Task<T?> GetByIdAsync(int id, CancellationToken ct = default);

    /// <summary>Loads the included references that are not loaded yet (after an insert, or after a foreign key changed).</summary>
    Task LoadRelationsAsync(T entity, CancellationToken ct = default);

    Task<PagedResult<T>> ListAsync(QueryOptions options, CancellationToken ct = default);

    Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);

    Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default);

    void Add(T entity);

    void Remove(T entity);
}

/// <summary>Commits everything changed through the repositories in this request as one transaction.</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Abstractions/IService.cs =====
using __SOLUTION__.Application.Querying;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Abstractions;

/// <summary>
/// The use cases of one entity type. Resolved as <c>GenericService&lt;T&gt;</c> unless
/// a business class for <typeparamref name="T"/> exists in Application/Business.
/// </summary>
public interface IService<T> where T : BaseEntity
{
    Task<PagedResult<T>> ListAsync(QueryOptions options, CancellationToken ct = default);

    /// <exception cref="Exceptions.NotFoundException">No row has this id.</exception>
    Task<T> GetAsync(int id, CancellationToken ct = default);

    Task<T> CreateAsync(T entity, CancellationToken ct = default);

    /// <param name="applyChanges">Mutates the loaded entity (the API passes the request mapper here).</param>
    Task<T> UpdateAsync(int id, Action<T> applyChanges, CancellationToken ct = default);

    Task DeleteAsync(int id, CancellationToken ct = default);
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Business/OrderService.cs =====
using __SOLUTION__.Application.Abstractions;
using __SOLUTION__.Application.Exceptions;
using __SOLUTION__.Application.Mapping;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Application.Services;
using __SOLUTION__.Domain.Entities;

namespace __SOLUTION__.Application.Business;

/// <summary>
/// Business example 2 — hooks plus operations that are not CRUD (<see cref="ConfirmAsync"/>, <see cref="CancelAsync"/>).
/// Receiving, validating and saving the nested items is generic; only these rules are written here:
///   • a product appears on an order once
///   • placing an order reserves stock and fixes each line's price at that moment
///   • only pending orders can be changed; changing the items re-reserves stock
///   • confirming is one-way; cancelling returns the stock
///   • a confirmed order cannot be deleted
/// Stock and order are saved by one SaveChanges, so they can never disagree.
/// </summary>
public sealed class OrderService(
    IRepository<Order> orders,
    IRepository<Product> products,
    IUnitOfWork unitOfWork,
    EntityRegistry registry,
    EntityMapper mapper)
    : GenericService<Order>(orders, unitOfWork, registry, mapper)
{
    protected override Task BeforeCreateAsync(Order order, CancellationToken ct)
    {
        order.Status = OrderStatus.Pending;
        return ReserveAsync(order, ct);
    }

    protected override async Task BeforeUpdateAsync(Order order, Order original, CancellationToken ct)
    {
        EnsurePending(original, "changed");

        // Put back what the order held before, then take what it holds now.
        await ReleaseAsync(original, ct);
        await ReserveAsync(order, ct);
    }

    protected override async Task BeforeDeleteAsync(Order order, CancellationToken ct)
    {
        if (order.Status == OrderStatus.Confirmed)
            throw new BusinessRuleException("A confirmed order cannot be deleted. Cancel it instead.");

        if (order.Status == OrderStatus.Pending)
            await ReleaseAsync(order, ct);
    }

    [Action]
    public async Task<Order> ConfirmAsync(int id, CancellationToken ct = default)
    {
        var order = await GetAsync(id, ct);
        EnsurePending(order, "confirmed");

        order.Status = OrderStatus.Confirmed;
        await UnitOfWork.SaveChangesAsync(ct);
        return order;
    }

    [Action]
    public async Task<Order> CancelAsync(int id, CancellationToken ct = default)
    {
        var order = await GetAsync(id, ct);
        if (order.Status == OrderStatus.Cancelled)
            throw new BusinessRuleException("The order is already cancelled.");

        await ReleaseAsync(order, ct);
        order.Status = OrderStatus.Cancelled;
        await UnitOfWork.SaveChangesAsync(ct);
        return order;
    }

    /// <summary>Takes every line out of stock, prices new lines and recalculates the totals.</summary>
    private async Task ReserveAsync(Order order, CancellationToken ct)
    {
        var repeated = order.Items.GroupBy(i => i.ProductId).FirstOrDefault(g => g.Count() > 1);
        if (repeated is not null)
            throw new BusinessRuleException($"Product {repeated.Key} is on the order more than once. Use one line with the total quantity.");

        for (var i = 0; i < order.Items.Count; i++)
        {
            var item = order.Items[i];
            var product = await products.GetByIdAsync(item.ProductId, ct)
                ?? throw new ValidationException($"items[{i}].productId", $"Product {item.ProductId} does not exist.");

            if (item.Id == 0) // a new line: check availability and fix its price now
            {
                if (!product.IsActive)
                    throw new BusinessRuleException($"'{product.Name}' is not available for sale.");
                item.UnitPrice = product.Price;
            }

            if (item.Quantity > product.Stock)
                throw new BusinessRuleException($"Only {product.Stock} of '{product.Name}' left in stock.");

            product.Stock -= item.Quantity;
            item.LineTotal = item.UnitPrice * item.Quantity;
        }

        order.TotalPrice = order.Items.Sum(i => i.LineTotal);
    }

    /// <summary>Puts every line of the order back in stock.</summary>
    private async Task ReleaseAsync(Order order, CancellationToken ct)
    {
        foreach (var item in order.Items)
        {
            var product = await products.GetByIdAsync(item.ProductId, ct)
                ?? throw new NotFoundException(nameof(Product), item.ProductId);
            product.Stock += item.Quantity;
        }
    }

    private static void EnsurePending(Order order, string action)
    {
        if (order.Status != OrderStatus.Pending)
            throw new BusinessRuleException($"A {order.Status.ToString().ToLowerInvariant()} order cannot be {action}.");
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Business/ProductService.cs =====
using __SOLUTION__.Application.Abstractions;
using __SOLUTION__.Application.Exceptions;
using __SOLUTION__.Application.Mapping;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Application.Services;
using __SOLUTION__.Domain.Entities;

namespace __SOLUTION__.Application.Business;

/// <summary>
/// Business example 1 — rules on top of the generic CRUD, by overriding hooks only:
///   • a product's category must exist
///   • a product cannot be priced below its cost
///   • a product with pending orders cannot be deactivated
///   • a product that has orders cannot be deleted
/// </summary>
public sealed class ProductService(
    IRepository<Product> products,
    IRepository<Category> categories,
    IRepository<OrderItem> orderItems,
    IUnitOfWork unitOfWork,
    EntityRegistry registry,
    EntityMapper mapper)
    : GenericService<Product>(products, unitOfWork, registry, mapper)
{
    protected override Task BeforeCreateAsync(Product product, CancellationToken ct)
        => CheckAsync(product, ct);

    protected override async Task BeforeUpdateAsync(Product product, Product original, CancellationToken ct)
    {
        await CheckAsync(product, ct);

        if (original.IsActive && !product.IsActive
            && await orderItems.AnyAsync(i => i.ProductId == product.Id && i.Order!.Status == OrderStatus.Pending, ct))
        {
            throw new BusinessRuleException($"'{product.Name}' has pending orders and cannot be deactivated.");
        }
    }

    protected override async Task BeforeDeleteAsync(Product product, CancellationToken ct)
    {
        if (await orderItems.AnyAsync(i => i.ProductId == product.Id, ct))
            throw new BusinessRuleException($"'{product.Name}' has orders and cannot be deleted. Deactivate it instead.");
    }

    private async Task CheckAsync(Product product, CancellationToken ct)
    {
        if (!await categories.AnyAsync(c => c.Id == product.CategoryId, ct))
            throw new ValidationException("categoryId", $"Category {product.CategoryId} does not exist.");

        if (product.Price < product.CostPrice)
            throw new BusinessRuleException($"Price ({product.Price}) cannot be below cost price ({product.CostPrice}).");
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/DependencyInjection.cs =====
using System.Reflection;
using __SOLUTION__.Application.Abstractions;
using __SOLUTION__.Application.Mapping;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace __SOLUTION__.Application;

public static class DependencyInjection
{
    /// <param name="entityAssemblies">Assemblies to scan for entities (normally just the Domain assembly).</param>
    public static IServiceCollection AddApplication(this IServiceCollection services, params Assembly[] entityAssemblies)
    {
        services.AddSingleton(new EntityRegistry(entityAssemblies));
        services.AddSingleton<EntityMapper>();

        // Every entity gets the generic service...
        services.AddScoped(typeof(IService<>), typeof(GenericService<>));

        // ...unless a business class implements IService<ThatEntity>. A closed registration
        // wins over the open generic one, and the class is also resolvable by its own type
        // for its extra operations (e.g. OrderService.ConfirmAsync).
        var businessServices =
            from type in typeof(DependencyInjection).Assembly.GetTypes()
            where type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
            from contract in type.GetInterfaces()
            where contract.IsGenericType && contract.GetGenericTypeDefinition() == typeof(IService<>)
            select (type, contract);

        foreach (var (type, contract) in businessServices)
        {
            services.AddScoped(type);
            services.AddScoped(contract, provider => provider.GetRequiredService(type));
        }

        return services;
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Exceptions/AppExceptions.cs =====
namespace __SOLUTION__.Application.Exceptions;

/// <summary>Base of every expected failure. The API turns it into a ProblemDetails response.</summary>
public abstract class AppException(string message, int statusCode, string code) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
    public string Code { get; } = code;
}

public sealed class NotFoundException(string entity, object id)
    : AppException($"{entity} with id '{id}' was not found.", 404, "not_found");

public sealed class ConflictException(string message) : AppException(message, 409, "conflict");

/// <summary>A business rule rejected an otherwise well-formed request.</summary>
public sealed class BusinessRuleException(string message) : AppException(message, 422, "business_rule");

public sealed class ValidationException : AppException
{
    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more fields are invalid.", 400, "validation")
        => Errors = errors;

    public ValidationException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = [message] })
    {
    }

    /// <summary>Messages per field (camelCase field name).</summary>
    public IReadOnlyDictionary<string, string[]> Errors { get; }
}

/// <summary>Collects field errors and throws once.</summary>
public sealed class ValidationErrors
{
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.OrdinalIgnoreCase);

    public bool Any => _errors.Count > 0;

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var list))
            _errors[field] = list = [];
        list.Add(message);
    }

    public void ThrowIfAny()
    {
        if (Any)
            throw new ValidationException(_errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/__SOLUTION__.Application.csproj =====
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <ProjectReference Include="..\__SOLUTION__.Domain\__SOLUTION__.Domain.csproj" />
  </ItemGroup>

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Mapping/EntityMapper.cs =====
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using __SOLUTION__.Application.Exceptions;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Mapping;

/// <summary>
/// The only mapper in the solution. There are no DTO classes: the request and response
/// shapes of an entity are derived from its properties and their attributes.
/// </summary>
public sealed class EntityMapper(EntityRegistry registry)
{
    public static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(namingPolicy: null, allowIntegerValues: false) },
    };

    /// <summary>Builds a new entity (with its children) from a create request. Only <see cref="ApiIn.Create"/> members are read.</summary>
    public T Create<T>(JsonElement body) where T : BaseEntity, new()
    {
        var entity = new T();
        var errors = new ValidationErrors();
        Bind(entity, registry.Get<T>(), body, ApiIn.Create, partial: true, path: string.Empty, skip: null, errors);
        errors.ThrowIfAny();
        return entity;
    }

    /// <summary>
    /// Applies an update request onto an existing entity. Only <see cref="ApiIn.Update"/> members are touched.
    /// With <paramref name="partial"/> false (PUT) a scalar field missing from the body is reset to its default;
    /// with true (PATCH) it is left alone.
    /// A children list is only changed when it is present in the body, and then it is the new full list:
    /// an element with an <c>id</c> updates that child, one without is added, children left out are deleted.
    /// </summary>
    public void Update<T>(T entity, JsonElement body, bool partial) where T : BaseEntity
    {
        var errors = new ValidationErrors();
        Bind(entity, registry.Get<T>(), body, ApiIn.Update, partial, path: string.Empty, skip: null, errors);
        errors.ThrowIfAny();
    }

    /// <summary>Projects an entity to its response shape: scalar fields, included references and children.</summary>
    public Dictionary<string, object?> ToResponse(BaseEntity entity)
        => ToResponse(entity, registry.Get(entity.GetType()), skip: null, deep: true);

    /// <summary>
    /// A detached copy of the entity's values and of its children (a "before" picture for business rules).
    /// Included references point to the same objects as the original.
    /// </summary>
    public T Snapshot<T>(T entity) where T : BaseEntity, new()
        => (T)Snapshot(entity, registry.Get<T>());

    private static Dictionary<string, object?> ToResponse(BaseEntity entity, EntityMetadata meta, PropertyInfo? skip, bool deep)
    {
        var response = new Dictionary<string, object?>();
        foreach (var field in meta.FieldsIn(ApiIn.Response))
            if (field.Property != skip)
                response[field.JsonName] = field.GetValue(entity);

        // An included record is rendered flat (its own fields only), which also rules out cycles.
        if (!deep) return response;

        foreach (var include in meta.Includes)
        {
            var related = include.GetReference(entity);
            response[include.JsonName] = related is null ? null : ToResponse(related, include.Target, skip: null, deep: false);
        }

        foreach (var children in meta.Children.Where(c => c.In.HasFlag(ApiIn.Response)))
        {
            response[children.JsonName] = children.GetList(entity).Cast<BaseEntity>()
                .OrderBy(child => child.Id == 0 ? int.MaxValue : child.Id)
                .Select(child => ToResponse(child, children.Target, children.ForeignKey, deep: true))
                .ToList();
        }

        return response;
    }

    private static BaseEntity Snapshot(BaseEntity entity, EntityMetadata meta)
    {
        var copy = (BaseEntity)Activator.CreateInstance(meta.Type)!;
        foreach (var field in meta.Fields)
            field.SetValue(copy, field.GetValue(entity));

        foreach (var include in meta.Includes)
            include.Property.SetValue(copy, include.GetReference(entity));

        foreach (var children in meta.Children)
        {
            var list = children.GetList(copy);
            foreach (BaseEntity child in children.GetList(entity))
                list.Add(Snapshot(child, children.Target));
        }

        return copy;
    }

    private static void Bind(BaseEntity entity, EntityMetadata meta, JsonElement body, ApiIn mode, bool partial, string path, PropertyInfo? skip, ValidationErrors errors)
    {
        if (body.ValueKind != JsonValueKind.Object)
        {
            errors.Add(path.Length == 0 ? "body" : path.TrimEnd('.'), "Must be a JSON object.");
            return;
        }

        var values = new Dictionary<string, JsonElement>(StringComparer.OrdinalIgnoreCase);
        foreach (var property in body.EnumerateObject())
            values[property.Name] = property.Value;

        object? defaults = null;

        // Anything in the body that is not writable in this mode is ignored,
        // so a client can never set Id, audit fields or response-only values.
        foreach (var field in meta.FieldsIn(mode))
        {
            if (field.Property == skip) continue;

            if (!values.TryGetValue(field.JsonName, out var json))
            {
                if (!partial)
                    field.SetValue(entity, field.GetValue(defaults ??= Activator.CreateInstance(meta.Type)!));
                continue;
            }

            if (json.ValueKind == JsonValueKind.Null)
            {
                if (field.AllowsNull) field.SetValue(entity, null);
                else errors.Add(path + field.JsonName, "Must not be null.");
                continue;
            }

            try
            {
                field.SetValue(entity, json.Deserialize(field.Type, JsonOptions));
            }
            catch (JsonException)
            {
                errors.Add(path + field.JsonName, $"Invalid value. Expected {field.TypeName}.");
            }
        }

        foreach (var children in meta.Children.Where(c => c.In.HasFlag(mode)))
            if (values.TryGetValue(children.JsonName, out var json))
                BindChildren(entity, children, json, mode, partial, path + children.JsonName, errors);
    }

    private static void BindChildren(BaseEntity parent, RelationMetadata relation, JsonElement json, ApiIn mode, bool partial, string path, ValidationErrors errors)
    {
        if (json.ValueKind != JsonValueKind.Array)
        {
            errors.Add(path, "Must be an array.");
            return;
        }

        var list = relation.GetList(parent);
        var existing = list.Cast<BaseEntity>().Where(c => c.Id != 0).ToDictionary(c => c.Id);
        var result = new List<BaseEntity>();
        var index = 0;

        foreach (var element in json.EnumerateArray())
        {
            var itemPath = $"{path}[{index++}].";
            var id = mode == ApiIn.Update ? ReadId(element) : 0;

            if (id == 0)
            {
                var child = (BaseEntity)Activator.CreateInstance(relation.TargetType)!;
                Bind(child, relation.Target, element, ApiIn.Create, partial: true, itemPath, relation.ForeignKey, errors);
                result.Add(child);
            }
            else if (!existing.Remove(id, out var child))
            {
                errors.Add(itemPath + "id", $"No item with id {id} belongs to this {parent.GetType().Name} (or it is listed twice).");
            }
            else
            {
                Bind(child, relation.Target, element, ApiIn.Update, partial, itemPath, relation.ForeignKey, errors);
                result.Add(child);
            }
        }

        // The body is the new full list: whatever was not sent back is removed (and deleted on save).
        list.Clear();
        foreach (var child in result)
            list.Add(child);
    }

    private static int ReadId(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object) return 0;
        foreach (var property in element.EnumerateObject())
            if (property.Name.Equals("id", StringComparison.OrdinalIgnoreCase)
                && property.Value.ValueKind == JsonValueKind.Number && property.Value.TryGetInt32(out var id))
                return id;
        return 0;
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Metadata/EntityMetadata.cs =====
using System.ComponentModel.DataAnnotations;
using System.Reflection;
using System.Text;
using System.Text.Json;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Metadata;

/// <summary>One scalar property of an entity and its role in the API.</summary>
public sealed class FieldMetadata
{
    internal FieldMetadata(PropertyInfo property)
    {
        Property = property;
        Name = property.Name;
        JsonName = JsonNamingPolicy.CamelCase.ConvertName(property.Name);
        Type = property.PropertyType;
        UnderlyingType = Nullable.GetUnderlyingType(Type) ?? Type;
        In = property.GetCustomAttribute<ApiAttribute>()?.In ?? ApiIn.All;
        IsFilterable = property.IsDefined(typeof(FilterableAttribute));
        IsSortable = property.IsDefined(typeof(SortableAttribute));
        IsSearchable = UnderlyingType == typeof(string) && property.IsDefined(typeof(SearchableAttribute));
        IsUnique = property.IsDefined(typeof(UniqueAttribute));
        IsRequired = property.IsDefined(typeof(RequiredAttribute));
    }

    public PropertyInfo Property { get; }
    public string Name { get; }
    public string JsonName { get; }
    public Type Type { get; }
    public Type UnderlyingType { get; }
    public ApiIn In { get; }
    public bool IsFilterable { get; }
    public bool IsSortable { get; }
    public bool IsSearchable { get; }
    public bool IsUnique { get; }
    public bool IsRequired { get; }

    /// <summary>True when null can be assigned (reference type or Nullable&lt;T&gt;).</summary>
    public bool AllowsNull => !Type.IsValueType || Nullable.GetUnderlyingType(Type) is not null;

    /// <summary>Human-readable type for error messages and the metadata endpoint.</summary>
    public string TypeName => UnderlyingType.IsEnum
        ? $"one of {string.Join(", ", Enum.GetNames(UnderlyingType))}"
        : UnderlyingType.Name switch
        {
            nameof(String) => "string",
            nameof(Int32) => "int",
            nameof(Int64) => "long",
            nameof(Boolean) => "bool",
            nameof(Decimal) => "decimal",
            nameof(Double) => "double",
            nameof(DateTime) => "datetime",
            nameof(Guid) => "guid",
            var other => other.ToLowerInvariant(),
        };

    public object? GetValue(object entity) => Property.GetValue(entity);
    public void SetValue(object entity, object? value) => Property.SetValue(entity, value);

    internal static bool IsScalar(Type type)
    {
        var t = Nullable.GetUnderlyingType(type) ?? type;
        return t.IsPrimitive || t.IsEnum
            || t == typeof(string) || t == typeof(decimal) || t == typeof(Guid)
            || t == typeof(DateTime) || t == typeof(DateTimeOffset)
            || t == typeof(DateOnly) || t == typeof(TimeOnly) || t == typeof(TimeSpan);
    }
}

/// <summary>Everything the generic pipeline needs to know about one entity, read once by reflection.</summary>
public sealed class EntityMetadata
{
    private readonly Dictionary<string, FieldMetadata> _byName;

    internal EntityMetadata(Type type)
    {
        Type = type;
        Name = type.Name;
        var api = type.GetCustomAttribute<ApiEntityAttribute>();
        Route = api?.Route ?? ToRoute(type.Name);
        Operations = api?.Operations ?? ApiOps.All;
        DefaultPageSize = api is { PageSize: > 0 } ? Math.Min(api.PageSize, MaxPageSize) : 20;
        DefaultSort = string.IsNullOrWhiteSpace(api?.DefaultSort) ? null : api.DefaultSort;

        // Id first, then the entity's own properties, then the audit fields.
        Fields = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p is { CanRead: true, CanWrite: true } && FieldMetadata.IsScalar(p.PropertyType))
            .OrderBy(p => p.Name == nameof(BaseEntity.Id) ? 0 : p.DeclaringType == typeof(BaseEntity) ? 2 : 1)
            .ThenBy(p => p.MetadataToken)
            .Select(p => new FieldMetadata(p))
            .ToArray();

        _byName = Fields.ToDictionary(f => f.Name, StringComparer.OrdinalIgnoreCase);

        // A wrong default sort would break every list request, so fail at startup instead.
        foreach (var part in (DefaultSort ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            if (Find(part.TrimStart('-', '+')) is not { IsSortable: true })
                throw new InvalidOperationException($"[ApiEntity(DefaultSort = \"{DefaultSort}\")] on {Name}: '{part}' is not a [Sortable] field.");

        var relations = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Select(p => RelationMetadata.TryCreate(type, p))
            .OfType<RelationMetadata>()
            .ToArray();
        Includes = relations.Where(r => !r.IsCollection).ToArray();
        Children = relations.Where(r => r.IsCollection).ToArray();
    }

    public Type Type { get; }
    public string Name { get; }
    public const int MaxPageSize = 200;

    public string Route { get; }

    /// <summary>The CRUD endpoints this entity exposes.</summary>
    public ApiOps Operations { get; }

    /// <summary>Page size when the client sends none.</summary>
    public int DefaultPageSize { get; }

    /// <summary>Sort when the client sends none (query syntax), or null for "by Id".</summary>
    public string? DefaultSort { get; }

    public IReadOnlyList<FieldMetadata> Fields { get; }

    /// <summary><c>[Include]</c> references: related records returned inside the response.</summary>
    public IReadOnlyList<RelationMetadata> Includes { get; }

    /// <summary><c>[Children]</c> lists: owned records nested in requests and responses.</summary>
    public IReadOnlyList<RelationMetadata> Children { get; }

    /// <summary>True when another entity owns this one through <c>[Children]</c>; it then has no endpoints of its own.</summary>
    public bool IsChild { get; internal set; }

    /// <summary>Navigation paths to load with this entity, e.g. <c>Items</c>, <c>Items.Product</c>.</summary>
    public IReadOnlyList<string> IncludePaths => _includePaths ??= BuildPaths([]).ToArray();
    private string[]? _includePaths;

    private IEnumerable<string> BuildPaths(HashSet<Type> visiting)
    {
        foreach (var include in Includes)
            yield return include.Name;

        if (!visiting.Add(Type)) yield break; // self-owning chain: stop
        foreach (var children in Children)
        {
            yield return children.Name;
            foreach (var path in children.Target.BuildPaths(visiting))
                yield return $"{children.Name}.{path}";
        }

        visiting.Remove(Type);
    }

    /// <summary>Finds a field by its C# or JSON name (case-insensitive).</summary>
    public FieldMetadata? Find(string name) => _byName.GetValueOrDefault(name);

    public IEnumerable<FieldMetadata> FieldsIn(ApiIn where) => Fields.Where(f => f.In.HasFlag(where));

    // OrderItem -> order-items, Category -> categories
    private static string ToRoute(string name)
    {
        var sb = new StringBuilder();
        for (var i = 0; i < name.Length; i++)
        {
            if (char.IsUpper(name[i]) && i > 0) sb.Append('-');
            sb.Append(char.ToLowerInvariant(name[i]));
        }

        var s = sb.ToString();
        if (s.Length > 1 && s[^1] == 'y' && !"aeiou".Contains(s[^2])) return s[..^1] + "ies";
        if (s.EndsWith('s') || s.EndsWith('x') || s.EndsWith('z') || s.EndsWith("ch") || s.EndsWith("sh")) return s + "es";
        return s + "s";
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Metadata/EntityRegistry.cs =====
using System.Reflection;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Metadata;

/// <summary>
/// Scans assemblies for <see cref="BaseEntity"/> subclasses. This list drives everything:
/// the EF model, the generic repositories/services and the CRUD endpoints.
/// </summary>
public sealed class EntityRegistry
{
    private readonly Dictionary<Type, EntityMetadata> _byType;

    public EntityRegistry(params Assembly[] assemblies)
    {
        Entities = assemblies
            .SelectMany(a => a.GetTypes())
            .Where(t => t is { IsClass: true, IsAbstract: false } && t.IsSubclassOf(typeof(BaseEntity)))
            .OrderBy(t => t.Name, StringComparer.Ordinal)
            .Select(t => new EntityMetadata(t))
            .ToArray();

        _byType = Entities.ToDictionary(e => e.Type);

        // Second pass: relations can only be resolved once every entity is known.
        foreach (var entity in Entities)
        {
            foreach (var relation in entity.Includes.Concat(entity.Children))
            {
                relation.Target = Get(relation.TargetType);
                if (relation.IsCollection) relation.Target.IsChild = true;
            }
        }

        var duplicate = Entities.Where(e => !e.IsChild).GroupBy(e => e.Route).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
            throw new InvalidOperationException(
                $"Entities {string.Join(", ", duplicate.Select(e => e.Name))} share the route '{duplicate.Key}'. Set [ApiEntity(\"...\")] on one of them.");
    }

    public IReadOnlyList<EntityMetadata> Entities { get; }

    public EntityMetadata Get(Type type) => _byType.TryGetValue(type, out var meta)
        ? meta
        : throw new InvalidOperationException($"{type.Name} is not a registered entity.");

    public EntityMetadata Get<T>() where T : BaseEntity => Get(typeof(T));
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Metadata/RelationMetadata.cs =====
using System.Collections;
using System.Reflection;
using System.Text.Json;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Metadata;

/// <summary>
/// A navigation that takes part in the API: an <c>[Include]</c> reference (one related record,
/// response only) or a <c>[Children]</c> list (owned records, nested in requests and responses).
/// </summary>
public sealed class RelationMetadata
{
    private RelationMetadata(PropertyInfo property, Type targetType, bool isCollection, ApiIn @in, PropertyInfo? foreignKey, string? inverseName)
    {
        Property = property;
        Name = property.Name;
        JsonName = JsonNamingPolicy.CamelCase.ConvertName(property.Name);
        TargetType = targetType;
        IsCollection = isCollection;
        In = @in;
        ForeignKey = foreignKey;
        InverseName = inverseName;
    }

    public PropertyInfo Property { get; }
    public string Name { get; }
    public string JsonName { get; }
    public Type TargetType { get; }
    public bool IsCollection { get; }
    public ApiIn In { get; }

    /// <summary>Children only: the child's property that holds the parent's id. Never exposed or bindable.</summary>
    public PropertyInfo? ForeignKey { get; }

    /// <summary>Children only: the child's navigation back to the parent, if it has one.</summary>
    public string? InverseName { get; }

    /// <summary>Set by the registry once every entity is known.</summary>
    public EntityMetadata Target { get; internal set; } = null!;

    public BaseEntity? GetReference(object entity) => (BaseEntity?)Property.GetValue(entity);

    public IList GetList(object entity) => (IList?)Property.GetValue(entity)
        ?? throw new InvalidOperationException($"{Property.DeclaringType!.Name}.{Name} is null. Initialize it: '= [];'.");

    internal static RelationMetadata? TryCreate(Type owner, PropertyInfo property)
    {
        var type = property.PropertyType;

        if (property.IsDefined(typeof(IncludeAttribute)))
        {
            if (!type.IsSubclassOf(typeof(BaseEntity)))
                throw new InvalidOperationException($"[Include] on {owner.Name}.{property.Name}: the property must be an entity.");

            return new RelationMetadata(property, type, isCollection: false, ApiIn.Response, null, null);
        }

        if (property.IsDefined(typeof(ChildrenAttribute)))
        {
            if (!type.IsGenericType || type.GetGenericTypeDefinition() != typeof(List<>) || !type.GetGenericArguments()[0].IsSubclassOf(typeof(BaseEntity)))
                throw new InvalidOperationException($"[Children] on {owner.Name}.{property.Name}: the property must be a List<TEntity>.");

            var child = type.GetGenericArguments()[0];
            var foreignKey = child.GetProperty(owner.Name + "Id");
            if (foreignKey?.PropertyType != typeof(int))
                throw new InvalidOperationException(
                    $"[Children] on {owner.Name}.{property.Name}: {child.Name} needs 'public int {owner.Name}Id {{ get; set; }}'.");

            var inverse = child.GetProperties().FirstOrDefault(p => p.PropertyType == owner)?.Name;
            var @in = property.GetCustomAttribute<ApiAttribute>()?.In ?? ApiIn.All;
            return new RelationMetadata(property, child, isCollection: true, @in, foreignKey, inverse);
        }

        return null;
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Querying/QueryOptions.cs =====
using __SOLUTION__.Application.Metadata;

namespace __SOLUTION__.Application.Querying;

public enum FilterOperator
{
    Eq,
    Ne,
    Gt,
    Gte,
    Lt,
    Lte,
    Contains,
    StartsWith,
    EndsWith,
    In,
}

/// <param name="Value">A value of the field's type, or for <see cref="FilterOperator.In"/> an array of it.</param>
public sealed record FilterClause(FieldMetadata Field, FilterOperator Operator, object Value);

public sealed record SortClause(FieldMetadata Field, bool Descending);

/// <summary>A validated list query: paging, sorting, filtering and free-text search.</summary>
public sealed class QueryOptions
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public string? Search { get; set; }
    public List<FilterClause> Filters { get; } = [];
    public List<SortClause> Sorts { get; } = [];
}

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Querying/QueryOptionsParser.cs =====
using System.Globalization;
using __SOLUTION__.Application.Exceptions;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Querying;

/// <summary>
/// Turns a query string into <see cref="QueryOptions"/>, checked against the entity's metadata:
/// <c>?page=2&amp;pageSize=50&amp;sort=-price,name&amp;search=tea&amp;price.gte=10&amp;categoryId.in=1,2</c>
/// </summary>
public static class QueryOptionsParser
{
    private static readonly Dictionary<string, FilterOperator> Operators = new(StringComparer.OrdinalIgnoreCase)
    {
        ["eq"] = FilterOperator.Eq,
        ["ne"] = FilterOperator.Ne,
        ["gt"] = FilterOperator.Gt,
        ["gte"] = FilterOperator.Gte,
        ["lt"] = FilterOperator.Lt,
        ["lte"] = FilterOperator.Lte,
        ["contains"] = FilterOperator.Contains,
        ["startsWith"] = FilterOperator.StartsWith,
        ["endsWith"] = FilterOperator.EndsWith,
        ["in"] = FilterOperator.In,
    };

    public static QueryOptions Parse(EntityMetadata meta, IEnumerable<KeyValuePair<string, string?>> query)
    {
        var options = new QueryOptions { PageSize = meta.DefaultPageSize };
        var errors = new ValidationErrors();
        var sorted = false;

        foreach (var (key, raw) in query)
        {
            var value = raw ?? string.Empty;
            switch (key.ToLowerInvariant())
            {
                case "page":
                    if (int.TryParse(value, out var page) && page >= 1) options.Page = page;
                    else errors.Add("page", "Must be an integer of 1 or more.");
                    break;

                case "pagesize":
                    if (int.TryParse(value, out var size) && size is >= 1 and <= EntityMetadata.MaxPageSize) options.PageSize = size;
                    else errors.Add("pageSize", $"Must be an integer from 1 to {EntityMetadata.MaxPageSize}.");
                    break;

                case "search":
                    if (!meta.Fields.Any(f => f.IsSearchable))
                        errors.Add("search", $"{meta.Name} has no searchable fields.");
                    else if (!string.IsNullOrWhiteSpace(value))
                        options.Search = value.Trim();
                    break;

                case "sort":
                    sorted = true;
                    ParseSort(meta, value, options, errors);
                    break;

                default:
                    ParseFilter(meta, key, value, options, errors);
                    break;
            }
        }

        if (!sorted && meta.DefaultSort is not null)
            ParseSort(meta, meta.DefaultSort, options, errors);

        errors.ThrowIfAny();
        return options;
    }

    private static void ParseSort(EntityMetadata meta, string value, QueryOptions options, ValidationErrors errors)
    {
        foreach (var part in value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var descending = part.StartsWith('-');
            var name = part.TrimStart('-', '+');
            var field = meta.Find(name);

            if (field is { IsSortable: true } && field.In.HasFlag(ApiIn.Response))
                options.Sorts.Add(new SortClause(field, descending));
            else
                errors.Add("sort", $"Cannot sort by '{name}'. Sortable fields: {Names(meta, f => f.IsSortable)}.");
        }
    }

    private static void ParseFilter(EntityMetadata meta, string key, string value, QueryOptions options, ValidationErrors errors)
    {
        var name = key;
        var op = FilterOperator.Eq;

        var dot = key.LastIndexOf('.');
        if (dot > 0)
        {
            name = key[..dot];
            if (!Operators.TryGetValue(key[(dot + 1)..], out op))
            {
                errors.Add(key, $"Unknown operator. Use one of: {string.Join(", ", Operators.Keys)}.");
                return;
            }
        }

        var field = meta.Find(name);
        if (field is not { IsFilterable: true } || !field.In.HasFlag(ApiIn.Response))
        {
            errors.Add(key, $"Unknown filter. Filterable fields: {Names(meta, f => f.IsFilterable)}.");
            return;
        }

        var type = field.UnderlyingType;
        var isText = op is FilterOperator.Contains or FilterOperator.StartsWith or FilterOperator.EndsWith;
        var isRange = op is FilterOperator.Gt or FilterOperator.Gte or FilterOperator.Lt or FilterOperator.Lte;

        if (isText && type != typeof(string))
        {
            errors.Add(key, $"'{key[(dot + 1)..]}' only works on string fields.");
            return;
        }

        if (isRange && (type == typeof(string) || type == typeof(bool) || type == typeof(Guid) || type.IsEnum))
        {
            errors.Add(key, $"'{key[(dot + 1)..]}' only works on number and date fields.");
            return;
        }

        if (op == FilterOperator.In)
        {
            var parts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var array = Array.CreateInstance(field.Type, parts.Length);
            for (var i = 0; i < parts.Length; i++)
            {
                if (!TryConvert(parts[i], type, out var item))
                {
                    errors.Add(key, $"'{parts[i]}' is not valid. Expected {field.TypeName}.");
                    return;
                }

                array.SetValue(item, i);
            }

            options.Filters.Add(new FilterClause(field, op, array));
            return;
        }

        if (TryConvert(value, type, out var converted))
            options.Filters.Add(new FilterClause(field, op, converted));
        else
            errors.Add(key, $"'{value}' is not valid. Expected {field.TypeName}.");
    }

    private static string Names(EntityMetadata meta, Func<FieldMetadata, bool> predicate)
    {
        var names = meta.FieldsIn(ApiIn.Response).Where(predicate).Select(f => f.JsonName).ToArray();
        return names.Length == 0 ? "none" : string.Join(", ", names);
    }

    private static bool TryConvert(string text, Type type, out object value)
    {
        var culture = CultureInfo.InvariantCulture;
        try
        {
            if (type == typeof(string)) value = text;
            else if (type.IsEnum)
            {
                // Names only: "1" would otherwise parse as an (maybe undefined) numeric value.
                if (!Enum.TryParse(type, text, ignoreCase: true, out var parsed) || !Enum.IsDefined(type, parsed!) || char.IsAsciiDigit(text[0]))
                {
                    value = null!;
                    return false;
                }

                value = parsed!;
            }
            else if (type == typeof(Guid)) value = Guid.Parse(text);
            else if (type == typeof(DateTime)) value = DateTime.Parse(text, culture, DateTimeStyles.RoundtripKind);
            else if (type == typeof(DateTimeOffset)) value = DateTimeOffset.Parse(text, culture);
            else if (type == typeof(DateOnly)) value = DateOnly.Parse(text, culture);
            else if (type == typeof(TimeOnly)) value = TimeOnly.Parse(text, culture);
            else if (type == typeof(TimeSpan)) value = TimeSpan.Parse(text, culture);
            else value = Convert.ChangeType(text, type, culture);
            return true;
        }
        catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException or ArgumentException)
        {
            value = null!;
            return false;
        }
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Querying/QueryableExtensions.cs =====
using System.Linq.Expressions;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Querying;

/// <summary>Translates <see cref="QueryOptions"/> into LINQ expressions. Provider-agnostic: no EF types here.</summary>
public static class QueryableExtensions
{
    public static IQueryable<T> ApplyFilters<T>(this IQueryable<T> query, EntityMetadata meta, QueryOptions options)
        where T : BaseEntity
    {
        var entity = Expression.Parameter(typeof(T), "e");
        Expression? predicate = null;

        foreach (var filter in options.Filters)
        {
            var condition = Build(entity, filter);
            predicate = predicate is null ? condition : Expression.AndAlso(predicate, condition);
        }

        if (options.Search is { Length: > 0 } term)
        {
            Expression? search = null;
            foreach (var field in meta.Fields.Where(f => f.IsSearchable))
            {
                var match = Expression.Call(Expression.Property(entity, field.Property), nameof(string.Contains), null, Value(term, typeof(string)));
                search = search is null ? match : Expression.OrElse(search, match);
            }

            if (search is not null)
                predicate = predicate is null ? search : Expression.AndAlso(predicate, search);
        }

        return predicate is null ? query : query.Where(Expression.Lambda<Func<T, bool>>(predicate, entity));
    }

    /// <summary>Applies the requested sort, always ending on Id so paging is stable.</summary>
    public static IQueryable<T> ApplySort<T>(this IQueryable<T> query, QueryOptions options)
        where T : BaseEntity
    {
        IOrderedQueryable<T>? ordered = null;

        foreach (var sort in options.Sorts)
        {
            var entity = Expression.Parameter(typeof(T), "e");
            var key = Expression.Lambda(Expression.Property(entity, sort.Field.Property), entity);
            var method = (ordered is null ? "OrderBy" : "ThenBy") + (sort.Descending ? "Descending" : string.Empty);
            var source = ordered ?? query;

            ordered = (IOrderedQueryable<T>)source.Provider.CreateQuery<T>(Expression.Call(
                typeof(Queryable), method, [typeof(T), sort.Field.Type], source.Expression, Expression.Quote(key)));
        }

        return ordered is null ? query.OrderBy(e => e.Id) : ordered.ThenBy(e => e.Id);
    }

    /// <summary><c>e => e.Field == value &amp;&amp; e.Id != exceptId</c> — used for uniqueness checks.</summary>
    public static Expression<Func<T, bool>> OtherWithSameValue<T>(FieldMetadata field, object value, int exceptId)
        where T : BaseEntity
    {
        var entity = Expression.Parameter(typeof(T), "e");
        var body = Expression.AndAlso(
            Expression.Equal(Expression.Property(entity, field.Property), Value(value, field.Type)),
            Expression.NotEqual(Expression.Property(entity, nameof(BaseEntity.Id)), Value(exceptId, typeof(int))));
        return Expression.Lambda<Func<T, bool>>(body, entity);
    }

    private static Expression Build(ParameterExpression entity, FilterClause filter)
    {
        var member = Expression.Property(entity, filter.Field.Property);

        if (filter.Operator == FilterOperator.In)
            return Expression.Call(typeof(Enumerable), nameof(Enumerable.Contains), [filter.Field.Type], Expression.Constant(filter.Value), member);

        var value = Value(filter.Value, filter.Field.Type);
        return filter.Operator switch
        {
            FilterOperator.Eq => Expression.Equal(member, value),
            FilterOperator.Ne => Expression.NotEqual(member, value),
            FilterOperator.Gt => Expression.GreaterThan(member, value),
            FilterOperator.Gte => Expression.GreaterThanOrEqual(member, value),
            FilterOperator.Lt => Expression.LessThan(member, value),
            FilterOperator.Lte => Expression.LessThanOrEqual(member, value),
            FilterOperator.Contains => Expression.Call(member, nameof(string.Contains), null, value),
            FilterOperator.StartsWith => Expression.Call(member, nameof(string.StartsWith), null, value),
            FilterOperator.EndsWith => Expression.Call(member, nameof(string.EndsWith), null, value),
            _ => throw new NotSupportedException(filter.Operator.ToString()),
        };
    }

    // A member access on a holder object (rather than a bare constant) is what a C# closure
    // compiles to, so query providers send the value as a SQL parameter instead of a literal.
    private static Expression Value(object value, Type type)
    {
        var holder = Activator.CreateInstance(typeof(Holder<>).MakeGenericType(type), value)!;
        return Expression.Property(Expression.Constant(holder), nameof(Holder<int>.Value));
    }

    private sealed class Holder<TValue>(TValue value)
    {
        public TValue Value { get; } = value;
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Services/GenericService.cs =====
using __SOLUTION__.Application.Abstractions;
using __SOLUTION__.Application.Exceptions;
using __SOLUTION__.Application.Mapping;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Application.Querying;
using __SOLUTION__.Application.Validation;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Services;

/// <summary>
/// CRUD for any entity: validation, uniqueness, persistence. To add business rules for an entity,
/// derive from this in Application/Business and override the hooks — the derived class is picked up
/// automatically and replaces this one for that entity.
/// </summary>
public class GenericService<T>(IRepository<T> repository, IUnitOfWork unitOfWork, EntityRegistry registry, EntityMapper mapper)
    : IService<T> where T : BaseEntity, new()
{
    protected IRepository<T> Repository { get; } = repository;
    protected IUnitOfWork UnitOfWork { get; } = unitOfWork;
    protected EntityMetadata Metadata { get; } = registry.Get<T>();

    public virtual Task<PagedResult<T>> ListAsync(QueryOptions options, CancellationToken ct = default)
        => Repository.ListAsync(options, ct);

    public virtual async Task<T> GetAsync(int id, CancellationToken ct = default)
        => await Repository.GetByIdAsync(id, ct) ?? throw new NotFoundException(Metadata.Name, id);

    public virtual async Task<T> CreateAsync(T entity, CancellationToken ct = default)
    {
        EntityValidator.Validate(entity, Metadata);
        await EnsureUniqueAsync(entity, ct);
        await BeforeCreateAsync(entity, ct);

        Repository.Add(entity);
        await UnitOfWork.SaveChangesAsync(ct);
        await Repository.LoadRelationsAsync(entity, ct);
        return entity;
    }

    public virtual async Task<T> UpdateAsync(int id, Action<T> applyChanges, CancellationToken ct = default)
    {
        var entity = await GetAsync(id, ct);
        var original = mapper.Snapshot(entity);

        applyChanges(entity);

        EntityValidator.Validate(entity, Metadata);
        await EnsureUniqueAsync(entity, ct);
        await BeforeUpdateAsync(entity, original, ct);

        await UnitOfWork.SaveChangesAsync(ct);
        await Repository.LoadRelationsAsync(entity, ct);
        return entity;
    }

    public virtual async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await GetAsync(id, ct);
        await BeforeDeleteAsync(entity, ct);

        Repository.Remove(entity);
        await UnitOfWork.SaveChangesAsync(ct);
    }

    // ---- Business hooks. Throw an AppException to reject; change other entities freely:
    // ---- everything is committed together by the single SaveChanges that follows.

    /// <summary>Runs after validation, before the insert.</summary>
    protected virtual Task BeforeCreateAsync(T entity, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Runs after validation, before the update. <paramref name="original"/> holds the values before the change.</summary>
    protected virtual Task BeforeUpdateAsync(T entity, T original, CancellationToken ct) => Task.CompletedTask;

    /// <summary>Runs before the delete.</summary>
    protected virtual Task BeforeDeleteAsync(T entity, CancellationToken ct) => Task.CompletedTask;

    private async Task EnsureUniqueAsync(T entity, CancellationToken ct)
    {
        foreach (var field in Metadata.Fields.Where(f => f.IsUnique))
        {
            var value = field.GetValue(entity);
            if (value is null) continue;

            if (await Repository.AnyAsync(QueryableExtensions.OtherWithSameValue<T>(field, value, entity.Id), ct))
                throw new ConflictException($"Another {Metadata.Name} already has {field.JsonName} '{value}'.");
        }
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Application/Validation/EntityValidator.cs =====
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using __SOLUTION__.Application.Exceptions;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Application.Validation;

/// <summary>
/// Runs the DataAnnotations ([Required], [MaxLength], [Range], ...) on an entity and on its
/// children, reporting each error under its path (<c>items[1].quantity</c>).
/// </summary>
public static class EntityValidator
{
    public static void Validate(BaseEntity entity, EntityMetadata meta)
    {
        var errors = new ValidationErrors();
        Collect(entity, meta, string.Empty, errors);
        errors.ThrowIfAny();
    }

    private static void Collect(BaseEntity entity, EntityMetadata meta, string path, ValidationErrors errors)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(entity, new ValidationContext(entity), results, validateAllProperties: true);

        foreach (var result in results)
            foreach (var member in result.MemberNames.DefaultIfEmpty("body"))
                errors.Add(path + JsonNamingPolicy.CamelCase.ConvertName(member), result.ErrorMessage ?? "Invalid value.");

        foreach (var children in meta.Children)
        {
            var index = 0;
            foreach (BaseEntity child in children.GetList(entity))
                Collect(child, children.Target, $"{path}{children.JsonName}[{index++}].", errors);
        }
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Domain/Common/ApiAttributes.cs =====
namespace __SOLUTION__.Domain.Common;

/// <summary>Where a property takes part in the HTTP contract.</summary>
[Flags]
public enum ApiIn
{
    None = 0,
    Create = 1,
    Update = 2,
    Response = 4,
    Request = Create | Update,
    All = Create | Update | Response,
}

/// <summary>
/// Controls in which request/response shapes a property appears.
/// A property without this attribute is in all of them (<see cref="ApiIn.All"/>).
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ApiAttribute(ApiIn @in) : Attribute
{
    public ApiIn In { get; } = @in;
}

/// <summary>The CRUD endpoints an entity can have.</summary>
[Flags]
public enum ApiOps
{
    None = 0,
    List = 1,
    Get = 2,
    Create = 4,
    /// <summary>PUT and PATCH.</summary>
    Update = 8,
    Delete = 16,
    All = List | Get | Create | Update | Delete,
}

/// <summary>
/// Optional entity-level settings. Without it an entity gets every endpoint,
/// the route "kebab-case plural of the class name", page size 20 and sort by Id.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class ApiEntityAttribute : Attribute
{
    public ApiEntityAttribute()
    {
    }

    public ApiEntityAttribute(string route) => Route = route;

    /// <summary>Route segment, e.g. "people".</summary>
    public string? Route { get; set; }

    /// <summary>Which CRUD endpoints exist. Leaving one out removes that endpoint.</summary>
    public ApiOps Operations { get; set; } = ApiOps.All;

    /// <summary>Page size when the client sends none (0 = the global default).</summary>
    public int PageSize { get; set; }

    /// <summary>Sort when the client sends none, in query syntax: "-createdAt" or "name,-price". Fields must be [Sortable].</summary>
    public string? DefaultSort { get; set; }
}

/// <summary>
/// On a reference to another entity (<c>public Category? Category</c>): the related record
/// is returned inside the response, as <c>"category": { ... }</c>.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class IncludeAttribute : Attribute;

/// <summary>
/// On a <c>List&lt;TChild&gt;</c>: the children belong to this entity. They are sent and returned
/// nested (<c>"items": [ ... ]</c>), saved in the same transaction and deleted with their parent.
/// The child needs an <c>int {Parent}Id</c> property, and gets no endpoints of its own.
/// Combine with <see cref="ApiAttribute"/> to limit where the list appears.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class ChildrenAttribute : Attribute;

/// <summary>The property can be used as a filter in list queries (<c>?price.gte=10</c>).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class FilterableAttribute : Attribute;

/// <summary>The property can be used in <c>?sort=</c>.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SortableAttribute : Attribute;

/// <summary>The (string) property is matched by <c>?search=</c>.</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class SearchableAttribute : Attribute;

/// <summary>The value must be unique across all rows (checked by the service and enforced by a unique index).</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class UniqueAttribute : Attribute;
===== END FILE =====

===== FILE: src/__SOLUTION__.Domain/Common/BaseEntity.cs =====
using System.ComponentModel.DataAnnotations;

namespace __SOLUTION__.Domain.Common;

/// <summary>
/// Every class that derives from this is discovered by reflection and gets
/// a table, a repository, a service and CRUD endpoints automatically.
/// </summary>
public abstract class BaseEntity
{
    [Api(ApiIn.Response), Filterable, Sortable]
    public int Id { get; set; }

    [Api(ApiIn.Response), Sortable]
    public DateTime CreatedAt { get; set; }

    [Api(ApiIn.Response)]
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Optimistic concurrency token; never exposed.</summary>
    [Timestamp]
    public byte[] RowVersion { get; set; } = [];
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Domain/Entities/Category.cs =====
using System.ComponentModel.DataAnnotations;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Domain.Entities;

/// <summary>An entity with no business class: everything about it is generic.</summary>
public class Category : BaseEntity
{
    [Required, MaxLength(100), Unique, Filterable, Sortable, Searchable]
    public string Name { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Description { get; set; }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Domain/Entities/Customer.cs =====
using System.ComponentModel.DataAnnotations;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Domain.Entities;

public class Customer : BaseEntity
{
    [Required, MaxLength(200), Filterable, Sortable, Searchable]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(20), Unique, Filterable, Searchable]
    public string Phone { get; set; } = string.Empty;

    [MaxLength(200), Filterable]
    public string? City { get; set; }

    [Filterable, Sortable]
    public DateOnly? BirthDate { get; set; }

    [Filterable]
    public bool IsVip { get; set; }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Domain/Entities/Employee.cs =====
using System.ComponentModel.DataAnnotations;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Domain.Entities;

public class Employee : BaseEntity
{
    [Required, MaxLength(200), Filterable, Sortable, Searchable]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(10), Unique, Filterable]
    public string NationalCode { get; set; } = string.Empty;

    [Range(0, 1_000_000_000), Filterable, Sortable]
    public decimal Salary { get; set; }

    [Filterable, Sortable]
    public DateOnly? HireDate { get; set; }

    [Filterable]
    public bool IsActive { get; set; } = true;
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Domain/Entities/Order.cs =====
using System.ComponentModel.DataAnnotations;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Domain.Entities;

public enum OrderStatus
{
    Pending,
    Confirmed,
    Cancelled,
}

public class Order : BaseEntity
{
    [Required, MaxLength(200), Filterable, Searchable]
    public string CustomerName { get; set; } = string.Empty;

    [MaxLength(500)]
    public string? Note { get; set; }

    /// <summary>Sent and returned inside the order as <c>"items": [ ... ]</c>.</summary>
    [Children]
    [MinLength(1, ErrorMessage = "An order needs at least one item.")]
    public List<OrderItem> Items { get; set; } = [];

    // Computed by OrderService; clients can only read them.
    [Api(ApiIn.Response), Sortable]
    public decimal TotalPrice { get; set; }

    [Api(ApiIn.Response), Filterable]
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
}

/// <summary>A line of an order. Owned by <see cref="Order"/>, so it has no endpoints of its own.</summary>
public class OrderItem : BaseEntity
{
    public int OrderId { get; set; }

    public Order? Order { get; set; }

    /// <summary>Chosen when the line is added; a line cannot move to another product.</summary>
    [Api(ApiIn.Create | ApiIn.Response)]
    public int ProductId { get; set; }

    [Include]
    public Product? Product { get; set; }

    [Range(1, 10_000)]
    public int Quantity { get; set; }

    // Computed by OrderService.
    [Api(ApiIn.Response)]
    public decimal UnitPrice { get; set; }

    [Api(ApiIn.Response)]
    public decimal LineTotal { get; set; }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Domain/Entities/Product.cs =====
using System.ComponentModel.DataAnnotations;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Domain.Entities;

public class Product : BaseEntity
{
    [Required, MaxLength(200), Filterable, Sortable, Searchable]
    public string Name { get; set; } = string.Empty;

    /// <summary>Set once on create, immutable afterwards.</summary>
    [Api(ApiIn.Create | ApiIn.Response)]
    [Required, MaxLength(50), Unique, Filterable, Searchable]
    public string Sku { get; set; } = string.Empty;

    [Range(0, 1_000_000_000), Filterable, Sortable]
    public decimal Price { get; set; }

    /// <summary>Accepted in requests, never returned.</summary>
    [Api(ApiIn.Request)]
    [Range(0, 1_000_000_000)]
    public decimal CostPrice { get; set; }

    [Range(0, int.MaxValue), Filterable, Sortable]
    public int Stock { get; set; }

    [Filterable]
    public bool IsActive { get; set; } = true;

    [Filterable]
    public int CategoryId { get; set; }

    /// <summary>Returned inside the product as <c>"category": { ... }</c>.</summary>
    [Include]
    public Category? Category { get; set; }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Domain/Entities/Supplier.cs =====
using System.ComponentModel.DataAnnotations;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Domain.Entities;

public class Supplier : BaseEntity
{
    [Required, MaxLength(200), Unique, Filterable, Sortable, Searchable]
    public string CompanyName { get; set; } = string.Empty;

    [MaxLength(200), Searchable]
    public string? ContactName { get; set; }

    [MaxLength(20)]
    public string? Phone { get; set; }

    [Range(0, 5), Filterable, Sortable]
    public int Rating { get; set; }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Domain/Entities/Warehouse.cs =====
using System.ComponentModel.DataAnnotations;
using __SOLUTION__.Domain.Common;

namespace __SOLUTION__.Domain.Entities;

public enum WarehouseKind
{
    Main,
    Cold,
    Transit,
}

public class Warehouse : BaseEntity
{
    [Required, MaxLength(100), Unique, Filterable, Sortable, Searchable]
    public string Name { get; set; } = string.Empty;

    [MaxLength(300)]
    public string? Address { get; set; }

    [Filterable]
    public WarehouseKind Kind { get; set; }

    [Range(0, 1_000_000), Filterable, Sortable]
    public int Capacity { get; set; }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Domain/__SOLUTION__.Domain.csproj =====
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
===== END FILE =====

===== FILE: src/__SOLUTION__.Infrastructure/DependencyInjection.cs =====
using __SOLUTION__.Application.Abstractions;
using __SOLUTION__.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace __SOLUTION__.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'Default' is missing.");

        services.AddSingleton(TimeProvider.System);
        services.AddDbContext<AppDbContext>(options => options.UseSqlServer(connectionString));

        services.AddScoped(typeof(IRepository<>), typeof(EfRepository<>));
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        return services;
    }

    /// <summary>Applies pending EF migrations (used at startup in Development).</summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services)
    {
        await using var scope = services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Infrastructure/__SOLUTION__.Infrastructure.csproj =====
<Project Sdk="Microsoft.NET.Sdk">

  <ItemGroup>
    <ProjectReference Include="..\__SOLUTION__.Application\__SOLUTION__.Application.csproj" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="Microsoft.EntityFrameworkCore.SqlServer" Version="11.0.1" />
  </ItemGroup>

  <PropertyGroup>
    <TargetFramework>net11.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
  </PropertyGroup>

</Project>
===== END FILE =====

===== FILE: src/__SOLUTION__.Infrastructure/Persistence/AppDbContext.cs =====
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Domain.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace __SOLUTION__.Infrastructure.Persistence;

/// <summary>
/// Has no DbSet properties: the model is built from the <see cref="EntityRegistry"/>,
/// so a new entity class becomes a table without touching this file.
/// </summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options, EntityRegistry registry, TimeProvider clock)
    : DbContext(options)
{
    protected override void ConfigureConventions(ModelConfigurationBuilder configuration)
    {
        configuration.Properties<decimal>().HavePrecision(18, 2);
        configuration.Properties<DateTime>().HaveConversion<UtcDateTimeConverter>();
    }

    /// <summary>All dates are stored as UTC; SQL Server drops the kind, so it is put back on read.</summary>
    private sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
        value => value.Kind == DateTimeKind.Local ? value.ToUniversalTime() : value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        foreach (var meta in registry.Entities)
        {
            var entity = modelBuilder.Entity(meta.Type);

            foreach (var field in meta.Fields)
            {
                if (field.UnderlyingType.IsEnum)
                    entity.Property(field.Name).HasConversion<string>().HasMaxLength(50);

                if (field.IsUnique)
                    entity.HasIndex(field.Name).IsUnique();
            }
        }

        // Deleting a row never silently deletes the rows that point to it.
        foreach (var foreignKey in modelBuilder.Model.GetEntityTypes().SelectMany(e => e.GetForeignKeys()))
            foreignKey.DeleteBehavior = DeleteBehavior.Restrict;

        // ...except [Children]: they belong to their parent and go with it.
        foreach (var meta in registry.Entities)
        {
            foreach (var children in meta.Children)
            {
                modelBuilder.Entity(meta.Type)
                    .HasMany(children.TargetType, children.Name)
                    .WithOne(children.InverseName)
                    .HasForeignKey(children.ForeignKey!.Name)
                    .OnDelete(DeleteBehavior.Cascade);
            }
        }
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var now = clock.GetUtcNow().UtcDateTime;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added) entry.Entity.CreatedAt = now;
            else if (entry.State == EntityState.Modified) entry.Entity.UpdatedAt = now;
        }

        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Infrastructure/Persistence/EfRepository.cs =====
using System.Linq.Expressions;
using __SOLUTION__.Application.Abstractions;
using __SOLUTION__.Application.Metadata;
using __SOLUTION__.Application.Querying;
using __SOLUTION__.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace __SOLUTION__.Infrastructure.Persistence;

public sealed class EfRepository<T>(AppDbContext db, EntityRegistry registry) : IRepository<T> where T : BaseEntity
{
    private readonly DbSet<T> _set = db.Set<T>();
    private readonly EntityMetadata _meta = registry.Get<T>();

    public Task<T?> GetByIdAsync(int id, CancellationToken ct = default)
        => WithRelations(_set).FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<PagedResult<T>> ListAsync(QueryOptions options, CancellationToken ct = default)
    {
        var query = _set.AsNoTracking().ApplyFilters(_meta, options);

        var total = await query.CountAsync(ct);
        var items = await WithRelations(query)
            .ApplySort(options)
            .Skip((options.Page - 1) * options.PageSize)
            .Take(options.PageSize)
            .ToListAsync(ct);

        return new PagedResult<T>(items, options.Page, options.PageSize, total);
    }

    public Task LoadRelationsAsync(T entity, CancellationToken ct = default) => LoadAsync(entity, _meta, ct);

    public Task<List<T>> FindAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => _set.Where(predicate).ToListAsync(ct);

    public Task<bool> AnyAsync(Expression<Func<T, bool>> predicate, CancellationToken ct = default)
        => _set.AnyAsync(predicate, ct);

    public void Add(T entity) => _set.Add(entity);

    public void Remove(T entity) => _set.Remove(entity);

    private IQueryable<T> WithRelations(IQueryable<T> query)
    {
        foreach (var path in _meta.IncludePaths)
            query = query.Include(path);

        // One query per children list instead of one huge join.
        return _meta.Children.Count > 0 ? query.AsSplitQuery() : query;
    }

    private async Task LoadAsync(BaseEntity entity, EntityMetadata meta, CancellationToken ct)
    {
        foreach (var include in meta.Includes)
        {
            var reference = db.Entry(entity).Reference(include.Name);
            if (reference.CurrentValue is null)
                await reference.LoadAsync(ct);
        }

        foreach (var children in meta.Children)
            foreach (BaseEntity child in children.GetList(entity))
                await LoadAsync(child, children.Target, ct);
    }
}
===== END FILE =====

===== FILE: src/__SOLUTION__.Infrastructure/Persistence/UnitOfWork.cs =====
using __SOLUTION__.Application.Abstractions;
using __SOLUTION__.Application.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace __SOLUTION__.Infrastructure.Persistence;

/// <summary>Saves the request's changes and turns database failures into application exceptions.</summary>
public sealed class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    public async Task<int> SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            return await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("The record was changed by someone else at the same time. Reload and try again.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            throw new ConflictException("A record with the same unique value already exists.");
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            throw new ConflictException("The record refers to a record that does not exist, or other records still refer to it.");
        }
    }
}
===== END FILE =====
