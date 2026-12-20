# UniversitySIS

UniversitySIS is a backend for university student information systems. Each university runs its own application and SQL Server database. The first release targets academic administration in Yemen.

**Status** — Foundation under development. The current API exposes health checks and development documentation. Academic modules and production sign-in are pending. Test-only identities are confined to the integration test project.

## Architecture

| Project | Responsibility |
| --- | --- |
| UniversitySIS.Domain | Entities and business rules |
| UniversitySIS.Application | Use cases, validation, results and persistence contracts |
| UniversitySIS.Infrastructure | EF Core, SQL Server, audit fields and external adapters |
| UniversitySIS.API | Controllers, versioning, authorization and Problem Details |
| UniversitySIS.UnitTests | Domain and application tests |
| UniversitySIS.IntegrationTests | HTTP pipeline and infrastructure tests |

See the [architecture decisions](docs/decisions/README.md) for implementation status and design choices.

## Verify the solution

Use the .NET 10 SDK selected by `global.json` and PowerShell. Run the following from the solution root. The current tests use an intentionally unreachable SQL Server for the readiness failure case. They do not require a production connection or verify successful SQL persistence.

```powershell
./scripts/Verify.ps1
```

The script restores local tools and packages, builds Release with warnings as errors and runs both suites. It prints a unique path to the HTML coverage report under `TestResults`. The initial discovery checks require at least 82 unit tests and 52 integration tests, including 10 security cases. Keep the counts current when reorganizing tests. There is no minimum coverage percentage. Restore and Release build treat warnings as errors. See the [foundation follow-up checklist](docs/decisions/foundation-follow-up.md).

## Run the development API

On Windows, this example uses a local SQL Server LocalDB instance. Change the server name if you use a different local instance. Use synthetic data. Do not store production credentials in source control.

```powershell
dotnet dev-certs https --trust
dotnet user-secrets set "ConnectionStrings:DefaultConnection" 'Server=(localdb)\MSSQLLocalDB;Database=UniversitySIS_Dev;Integrated Security=True;Encrypt=True;TrustServerCertificate=True' --project UniversitySIS.API
dotnet run --project UniversitySIS.API --launch-profile https
```

| Local route | Expected behavior |
| --- | --- |
| `https://localhost:7272/health/live` | Anonymous process check, independent of SQL Server |
| `https://localhost:7272/health/ready` | Requires the `health.ready` permission. Anonymous requests return 401. |
| `https://localhost:7272/swagger` | Swagger UI in Development |
| `https://localhost:7272/openapi/v1.json` | Development OpenAPI document |

The temporary authentication handler accepts no credentials. Until identity integration is available, only the isolated test host can exercise authorized readiness. Keep production deployment disabled. Grant access to new endpoints with explicit named policies.

## Contributing

Create a focused branch, update tests, run verification and open a pull request into `main`. CI runs on pull requests to main and pushes to main or chore/project-foundation. GitHub displays the combined coverage summary in the workflow run. Raw reports stay on the runner. This workflow does not deploy the API.

Keep dependency versions in `Directory.Packages.props`. Review Dependabot changes before merging. Keep development secrets, student records, local reports and database backups out of commits.
