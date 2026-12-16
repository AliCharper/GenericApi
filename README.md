# GenericApi

A .NET 11 Web API with Clean Architecture where you write only entity classes.

Repository, service, endpoints, request and response shapes, mapping, validation, filtering, sorting, paging and error
handling are generic and driven by reflection. There are no DTO classes and no AutoMapper, MediatR or FluentValidation.
The only packages are EF Core. You write code only where the business needs a decision.

## One class, a full API

```csharp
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
```

That class is everything written for customers. It gives you:

| Request | Does |
|---------|------|
| `GET /api/customers` | List, with paging, sort, search and filters |
| `GET /api/customers/{id}` | One record |
| `POST /api/customers` | Create |
| `PUT /api/customers/{id}` | Replace |
| `PATCH /api/customers/{id}` | Change only the fields you send |
| `DELETE /api/customers/{id}` | Delete |

```
GET /api/customers?city=Tehran&isVip=true&sort=-birthDate&search=sara&page=1&pageSize=20
```

## Run it

You need the .NET 11 SDK and SQL Server LocalDB (installed with Visual Studio). For another SQL Server, change
`ConnectionStrings:Default` in `src/GenericApi.Api/appsettings.json`.

```powershell
git clone https://github.com/AliCharper/GenericApi.git
cd GenericApi
dotnet run --project src/GenericApi.Api --launch-profile http
```

Or open `GenericApi.slnx` in Visual Studio and run the `http` profile.

The API listens on `http://localhost:5124`. In Development the database is created and migrated at startup.
`GET /api/_meta` lists every entity with its fields, shapes and routes.

## Add an entity

1. Add a class that derives from `BaseEntity` to `src/GenericApi.Domain/Entities`. Nothing is registered by hand.
2. Add a migration. This needs the EF Core tool once: `dotnet tool install -g dotnet-ef`.

   ```powershell
   dotnet ef migrations add AddPatient -p src/GenericApi.Infrastructure -s src/GenericApi.Api -o Persistence/Migrations
   ```

3. Run. The new routes are there.

## Attributes

| Attribute | On | Effect |
|-----------|----|--------|
| `[Api(ApiIn.Create \| ApiIn.Update \| ApiIn.Response)]` | property | Which shapes the property is in. No attribute means all three. `ApiIn.Request` is create and update, `ApiIn.None` hides it. |
| `[Required]`, `[MaxLength]`, `[Range]`, `[EmailAddress]`, ... | property | Validation, with the standard DataAnnotations |
| `[Filterable]` | property | `?price.gte=10`, `?categoryId.in=1,2` |
| `[Sortable]` | property | `?sort=-price,name` |
| `[Searchable]` | string | Included in `?search=` |
| `[Unique]` | property | No duplicates: 409 and a unique index |
| `[Include]` | reference | The related record is returned inside the response |
| `[Children]` | `List<T>` | Owned list, nested in create, update and response, saved in one transaction |
| `[ApiEntity(...)]` | class | `Route`, `Operations`, `PageSize`, `DefaultSort` |
| `[Action]` | service method | `POST /api/{route}/{id}/{name}` |

Filter operators: `eq` (default), `ne`, `gt`, `gte`, `lt`, `lte`, `contains`, `startsWith`, `endsWith`, `in`.

The full guide, with examples for every attribute, is in [docs/GenericApi-Entity-Guide.pdf](docs/GenericApi-Entity-Guide.pdf).

## Request and response shapes without DTOs

```csharp
[Api(ApiIn.Create | ApiIn.Response)]      // set once on create, then fixed
public string Sku { get; set; } = string.Empty;

[Api(ApiIn.Request)]                      // accepted, never returned
public decimal CostPrice { get; set; }

[Api(ApiIn.Response)]                     // read-only for clients
public decimal TotalPrice { get; set; }
```

## Business rules

When a rule needs logic, add a class to `src/GenericApi.Application/Business` that derives from `GenericService<T>`.
It is found automatically and used for that entity only.

```csharp
public sealed class ProductService(...) : GenericService<Product>(...)
{
    protected override async Task BeforeCreateAsync(Product product, CancellationToken ct)
    {
        if (product.Price < product.CostPrice)
            throw new BusinessRuleException("Price cannot be below cost price.");
    }
}
```

Hooks: `BeforeCreateAsync`, `BeforeUpdateAsync(entity, original)`, `BeforeDeleteAsync`. Throw `ValidationException` (400),
`NotFoundException` (404), `ConflictException` (409) or `BusinessRuleException` (422); one central handler turns them into
problem-details responses.

An operation that is not CRUD is a method marked `[Action]`:

```csharp
[Action]
public async Task<Order> ConfirmAsync(int id, CancellationToken ct = default) { ... }
// POST /api/orders/{id}/confirm
```

See `ProductService` and `OrderService` for complete examples.

## Errors

Every error has the same shape:

```json
{
  "title": "One or more fields are invalid.",
  "status": 400,
  "code": "validation",
  "errors": {
    "name": ["The Name field is required."],
    "items[1].quantity": ["The field Quantity must be between 1 and 10000."]
  },
  "traceId": "0HNQR4MP05M3F:00000001"
}
```

## Structure

```
src/
  GenericApi.Domain          BaseEntity, the attributes, your entities
  GenericApi.Application     Metadata (reflection), mapper, querying, GenericService<T>, business rules
  GenericApi.Infrastructure  EF Core: DbContext built from the entities, repository, migrations
  GenericApi.Api             Generic endpoints and the central exception handler
docs/                        Entity guide (PDF)
WithAI/                      One prompt that recreates this solution under your own name
```

Example entities: Category, Product, Order with OrderItem, Customer, Supplier, Warehouse, Employee.

## Create your own copy with an AI assistant

[WithAI/Create-Solution-Prompt.md](WithAI/Create-Solution-Prompt.md) is a single prompt for any AI coding assistant. It asks
for a solution name, creates the whole solution under that name, builds it and checks it.
See [WithAI/How-to-use.md](WithAI/How-to-use.md).

## Not included

Authentication and authorization, OpenAPI/Swagger, automated tests. `[Include]` goes one level deep, and an `[Action]`
takes only an id. In Production, migrations are not applied automatically.
