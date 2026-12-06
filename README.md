# Orta — Student Management

Orta is an ASP.NET Core MVC student community and management application. Students can register, sign in, browse and search the student directory, and view a personal dashboard. Administrators can manage student profiles and photos.

## Technologies

- ASP.NET Core MVC / .NET 10
- ASP.NET Core Identity roles and cookie authentication
- Entity Framework Core 10 with SQLite
- Razor Views, Bootstrap-compatible responsive styling, custom CSS

## Features

- Registration with Identity password policy, sign-in lockout, logout, anti-forgery validation
- Student and Admin role authorization
- Admin CRUD for student profiles
- Search by first name, last name, or specialty; pagination preserves the query
- JPEG and PNG profile photos with extension, file-size, and signature checks
- Production exception handling, HSTS, HTTPS redirection, structured server logging
- Explicit EF Core migrations; the app does not migrate the database on every launch

## Project layout

- `Controllers/` MVC endpoints and authorization
- `Models/` Identity user and error view model
- `ViewModels/` validated form and paginated-list models
- `Data/` Identity DbContext and EF design-time factory
- `Migrations/` versioned database schema changes
- `Services/IdentitySeeder.cs` idempotent role and optional administrator bootstrap
- `Views/` Razor UI
- `wwwroot/` CSS, JavaScript and uploaded student photos

## Requirements and setup

Install the .NET 10 SDK and EF Core CLI (`dotnet tool install --global dotnet-ef --version 10.0.14`). From this directory:

```sh
dotnet restore
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Data Source=campus.db"
```

For development, SQLite creates the database file when migrations are applied. Before the first launch and after schema updates, apply migrations explicitly:

```sh
dotnet ef database update
```

To launch locally:

```sh
dotnet run
```

Use the HTTPS URL printed by ASP.NET Core. The project targets `net10.0`; the host needs the .NET 10 ASP.NET Core runtime.

## Configuration and secrets

Do not commit passwords, connection strings containing credentials, or private keys. Development values belong in .NET User Secrets. In production, set environment variables through the hosting platform's protected configuration store. Environment-variable names use double underscores:

```text
ConnectionStrings__DefaultConnection=Data Source=/var/lib/orta/campus.db
Admin__Email=admin@example.invalid
Admin__Password=<set-a-unique-secret-in-the-host-secret-store>
ASPNETCORE_ENVIRONMENT=Production
```

The admin values are optional. If present, the startup seeder creates that administrator once and ensures the `Admin` and `Student` roles exist. Never place the real values in this README, source files, screenshots, or shell history. Configure a durable writable database path and grant the app process write access to both that path and `wwwroot/uploads/students`.

## Roles and accounts

Registration creates a `Student` account. To provision an administrator, set `Admin__Email` and `Admin__Password` in User Secrets for local development or the hosting secret store for deployment, then start the application. The seeder is idempotent. To remove bootstrap credentials after provisioning, unset those values; the account and role remain in the database. Never use a default or shared administrator password.

## Database operations

The checked-in migrations include the original Identity schema and `AddStudentProfileFields`. The app deliberately does not run `Database.Migrate()` during startup.

1. Stop the application and take a SQLite backup: `sqlite3 campus.db ".backup 'campus-pre-update.db'"`.
2. Review the checked-in SQL migration `scripts/202612_AddStudentProfileFields.sql` (it moves the schema from `InitialIdentity` to `AddStudentProfileFields`).
3. Apply that SQL file once to the backed-up production SQLite database, for example: `sqlite3 /path/to/production/campus.db < scripts/202612_AddStudentProfileFields.sql`. For a single-host setup with source and SDK installed, `dotnet ef database update` reads the configured connection string and is also available.
4. Start the app and verify sign-in and the student directory.
5. Keep the backup until verification is complete. To roll back, stop the app, restore the backup, and redeploy the previous application version. A migration `Down` method is available, but restoring the backup is the safer recovery for user data.

Do not delete `campus.db` to fix a migration problem. The copied development database is intentionally excluded by `.gitignore`; keep independent backups outside the repository.

## Tests

There is no automated test project in this repository. The manual acceptance plan and truthful execution record are in [`TEST-REPORT.md`](TEST-REPORT.md). Run any future automated tests with `dotnet test` from the solution directory.

## Release and publish

```sh
dotnet build -c Release
dotnet publish -c Release -o ./publish
```

The output in `publish/` is framework-dependent. Install the .NET 10 runtime on the target host, configure environment variables, apply the reviewed migration SQL artifact, then launch with `dotnet CampusIdentity.dll`. For IIS, install the .NET 10 Hosting Bundle, use an Application Pool with **No Managed Code**, grant the identity write access to the database and photo-upload directory, configure HTTPS, and set the environment variables in the host configuration. Back up the app files and database before replacing a release; restore both on rollback.

For a local production-mode smoke run:

```sh
ASPNETCORE_ENVIRONMENT=Production dotnet ./publish/CampusIdentity.dll
```

Production uses `/Home/Error`, HSTS, HTTPS redirection, and ASP.NET Core logging. Keep `ASPNETCORE_ENVIRONMENT` set to `Production` in the deployed environment.

## Repository state

This delivered workspace has no `.git` directory or configured remote, so it has no GitHub URL or commit ID to report. Initialize or connect the intended remote repository only after reviewing its access settings; keep database files, upload files, publish output, and secrets excluded.
