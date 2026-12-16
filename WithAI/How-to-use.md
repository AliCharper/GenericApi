# How to use Create-Solution-Prompt.md

`Create-Solution-Prompt.md` is one prompt that makes an AI coding assistant create this whole solution under a name you choose.
When it is done you only add entity classes; repository, service, endpoints, request and response shapes, validation,
filtering and paging are generic.

## What you need

- The .NET 11 SDK (`dotnet --version` shows 11.0 or later).
- An AI assistant that can create files and run commands in a folder: Claude Code, Cursor, GitHub Copilot agent mode,
  Codex, Windsurf or similar. A plain chat window also works, but then it prints every file and you copy them by hand.
- A SQL Server database is needed to run the API, not to create it. The solution is set up for SQL Server LocalDB, which comes
  with Visual Studio. The assistant never asks about the database; see "The database" below.

## Steps

1. Open an empty folder in your assistant, for example `D:\Projects`.
2. Give it the file and tell it to follow it:

   ```
   Follow the instructions in Create-Solution-Prompt.md
   ```

   Attach the file, or reference it the way your tool does (`@Create-Solution-Prompt.md` in Claude Code and Cursor,
   `#file` in Copilot).
3. It asks one question:

   ```
   What should the solution be called? (PascalCase, letters and digits only, for example ShopApi)
   ```

   Answer with a name, for example `ClinicApi`.
4. Wait. It creates the folder `ClinicApi` with four projects, builds it, creates the first migration, starts the API,
   sends ten test requests and reports the result. If it asks permission to run `dotnet` commands, allow it.

## Run it

```powershell
cd ClinicApi
dotnet run --project src/ClinicApi.Api --launch-profile http
```

Or open `ClinicApi.slnx` in Visual Studio and run the `http` profile.
`http://localhost:5124/api/_meta` lists every entity with its fields and routes.

## Add your own entity

Create `src/ClinicApi.Domain/Entities/Patient.cs`:

```csharp
using System.ComponentModel.DataAnnotations;
using ClinicApi.Domain.Common;

namespace ClinicApi.Domain.Entities;

public class Patient : BaseEntity
{
    [Required, MaxLength(200), Filterable, Sortable, Searchable]
    public string FullName { get; set; } = string.Empty;

    [Required, MaxLength(10), Unique]
    public string NationalCode { get; set; } = string.Empty;

    [Filterable, Sortable]
    public DateOnly? BirthDate { get; set; }
}
```

Then:

```powershell
./migrate.ps1
dotnet run --project src/ClinicApi.Api --launch-profile http
```

`/api/patients` now supports list, get, create, update and delete, with filtering, sorting and search. Nothing else was written.

You can also ask the assistant in the same conversation:

```
Add an entity Patient with FullName, a unique NationalCode and BirthDate
```

The attributes and the rules are in `README.md` of the created solution, and in `docs/GenericApi-Entity-Guide.pdf` of this one.

## The database

The assistant does not ask for a connection string and does not change it.

- With LocalDB on the machine, everything works as it is: the database is created the first time the API starts.
- Without it, the assistant still creates and builds the solution and tells you it has not been run. Put your SQL Server
  connection string in `src/<Name>.Api/appsettings.json` under `ConnectionStrings:Default` and start the API; it creates the
  database itself.

## What you get, and what you do not

Included: the generic engine, eight example entities (Category, Product, Order, OrderItem, Customer, Supplier, Warehouse,
Employee), two business examples (`ProductService`, `OrderService`), central error handling and `migrate.ps1`.

Not included: authentication, OpenAPI/Swagger, automated tests, and the Entity designer artifact.

## If something goes wrong

- **The assistant shortened or "improved" files.** Weaker models do this with long prompts. Tell it to compare the named file
  with the prompt and copy it exactly, or use a stronger model.
- **The build fails.** Almost always a file that was not copied exactly. Give the assistant the error and the same instruction.
- **Port 5124 is in use.** Stop the other program, or change the port in `src/<Name>.Api/Properties/launchSettings.json`.
- **`PendingModelChangesWarning` at startup.** An entity changed and there is no migration. Run `./migrate.ps1`.

## Keeping the prompt up to date

The prompt contains a copy of the source code as it was when the file was generated. It does not follow later changes to this
solution; regenerate it after changing the engine.
