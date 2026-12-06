# Manual acceptance plan and execution record

Status is `NOT RUN` unless the behavior was exercised end to end. A successful compile is not a functional test. Browser-driven registration, role, CRUD, upload, and database scenarios are still awaiting execution in a configured environment.

| ID | Scenario | Preconditions | Steps | Expected result | Actual result | Status |
|---|---|---|---|---|---|---|
| T01 | Valid registration | Database migrated; unique email | Open Register; submit valid name, email, matching compliant password | Student account is created, assigned Student, and signed in | Not run in browser | NOT RUN |
| T02 | Login with wrong password | Existing account | Submit its email with an incorrect password | Generic credential error; no session created | Not run in browser | NOT RUN |
| T03 | Student cannot access Admin | Student account; signed in | Request `/Admin/Index` and Admin-only student edit URL | Access denied (403 page); no data changes | Not run in browser | NOT RUN |
| T04 | Admin creates student | Admin account; Student role seeded | Create profile with valid details and password | Student appears in directory and can sign in | Not run in browser | NOT RUN |
| T05 | Admin edits student | Admin account; student exists | Change name and specialty; save | New values persist and display | Not run in browser | NOT RUN |
| T06 | Search by name | At least two distinct student records | Search for a known first or last name | Matching rows only | Not run in browser | NOT RUN |
| T07 | Search by specialty | Students have different specialties | Search for an existing specialty | Matching rows only | Not run in browser | NOT RUN |
| T08 | Search survives pagination | More than eight matching records | Search; navigate to page 2 | `search` query is retained and results remain filtered | Not run in browser | NOT RUN |
| T09 | Upload JPEG | Admin account; valid JPEG <= 5 MB | Create/edit student and upload `.jpg` | Randomly named photo is stored and displayed | Not run in browser | NOT RUN |
| T10 | Upload PNG | Admin account; valid PNG <= 5 MB | Create/edit student and upload `.png` | Randomly named photo is stored and displayed | Not run in browser | NOT RUN |
| T11 | Reject forbidden image | Admin account | Upload a `.gif`, `.svg`, text file renamed `.jpg`, or file > 5 MB | Validation error; no file is accepted | Not run in browser | NOT RUN |
| T12 | Production exception response | Production environment | Trigger a controlled server error in an isolated test instance | Generic error page, no stack trace; exception logged with request ID | Not run against published app | NOT RUN |
| T13 | Clean Release launch | Release publish output; configured empty test DB | Start published DLL under Production and open home page | Process launch was attempted; localhost HTTP request could not connect under sandbox restrictions | Not verified | NOT RUN |
| T14 | Migration preserves records | Two existing accounts; backup saved before migration | Applied `dotnet ef database update`; compared user count and inspected schema/history | Both users remain; profile columns are added and migration recorded | 2 users before and after; IDs/emails match backup (0 mismatches); `Specialty` and `PhotoPath` present; migration history updated | PASS |
| T15 | Admin deletes student | Admin account; test student | Submit Delete with antiforgery token | Student removed; success notice shown | Not run in browser | NOT RUN |

## Static and build checks actually performed

- `dotnet restore` completed with a warning because the NuGet vulnerability feed at `api.nuget.org` could not be reached.
- `dotnet build --no-restore` succeeded for `net10.0` (0 errors; NU1900 feed warning).
- `dotnet publish -c Release -o ./publish --no-restore` succeeded. The output folder contains the executable, assemblies, runtime config, and static assets. A Production launch was attempted; the sandbox would not allow connecting to its localhost listener, so homepage verification remains NOT RUN.
- Initial EF tooling calls stalled while the project targeted .NET 8 with global EF CLI 10. The project was moved to .NET 10, aligned with the installed SDK/tooling; `dotnet ef migrations list --no-build` succeeded and showed the additive migration pending. `dotnet ef database update --no-build` then applied it successfully to the copied workspace database. `dotnet ef migrations has-pending-model-changes --no-build` reports no changes.
- No interactive debugger was available in this CLI session; no breakpoint/step/watch/call-stack exercise is claimed. `ILogger` is used for deletion and photo persistence failures; production exception middleware logs unhandled exceptions.
- There is no test project, Git remote, IIS instance, or browser test harness in this workspace.

## Debugging findings and fixes

1. **Schema migration ran on every application start.** `Program.cs` called `Database.MigrateAsync()` unconditionally, which could apply schema changes during deployment startup and obscure rollout/rollback control. Removed automatic migration. Deploy schema explicitly with `dotnet ef database update`; an additive migration adds `Specialty` and `PhotoPath` while preserving existing user rows. The copied database was backed up before applying the additive migration; user count remained 2 before and after. The `AspNetUsers` columns and migration history were checked.
2. **Student directory had no CRUD edit/create, query filter, or paging.** `StudentsController.Index` returned all student users and had only Admin deletion. Added Admin-only create/edit/delete, role-filtered directory queries, search across names/specialty, and pagination that carries the search term. Build succeeds; browser behavior remains untested.
3. **Production error view could throw while rendering an error.** `HomeController.Error` returned the view without its required `ErrorViewModel`; the view reads `Model.ShowRequestId`. It now passes a request ID, logs the exception through `ILogger<HomeController>`, and renders only a generic message. The updated app builds; an induced HTTP error could not be exercised in the sandbox.
4. **Photo uploads were absent.** Added JPEG/PNG extension and signature validation, 5 MB limit, randomized stored filenames, and path-constrained cleanup. Build succeeds; no upload was executed in a browser.

The target was upgraded from .NET 8 (out of support as of 2026-11-10) to .NET 10, which matches the installed SDK and supported LTS line.

A debugger-specific discovery narrative is not fabricated: the requested Visual Studio breakpoint and watch workflow cannot be run from this non-interactive command-line session.
