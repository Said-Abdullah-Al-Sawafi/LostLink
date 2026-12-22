# LostLink · COMP4701 Phase 3

LostLink helps campus users report lost and found items, compare likely matches, and verify claims before a handover. Phase 3 rebuilds the Phase 2 application with ASP.NET Core MVC, Entity Framework Core and a Web API, and adds a separate web application that uses the API remotely.

| Project | What it is |
| --- | --- |
| `LostLink.Web` | The MVC application and the Web API. The only project that opens the database. |
| `LostLink.Remote` | A separate web application. It has no database and calls the Web API with `HttpClient`. |
| `Database/Setup.sql` | The SQL Server tables, constraints, view and sample data. |

## Run locally

You need Windows with Visual Studio 2022 or later, including the **ASP.NET and web development** and **Data storage and processing** workloads. The second one installs SQL Server LocalDB. The first build downloads packages, so it needs internet.

1. Extract the zip to a normal folder, such as `Documents\LostLink`. Do not run it from inside the zip.
2. Open PowerShell in that folder and run the setup once. It builds the code, creates the database, asks you to choose a password for the demo accounts, and trusts the local HTTPS certificate:

   ~~~powershell
   powershell -ExecutionPolicy Bypass -File setup.ps1
   ~~~

3. Start both applications:

   ~~~powershell
   powershell -ExecutionPolicy Bypass -File start.ps1
   ~~~

The main website opens at https://localhost:7165 and the remote application at https://localhost:7265. Sign in as `campus-student`, `campus-finder` or `campus-admin` with the password you chose.

The password is visible while you type it, so do not reuse a real one. To run `setup.ps1` again, close both application windows first.

`Setup.sql` creates `LostLinkPhase2`, the same database as Phase 2. If you already have it, your rows are kept and the Phase 3 sample data is added once.

To start from Visual Studio instead, open `LostLink.sln`, right-click the solution, choose **Configure Startup Projects**, then **Multiple startup projects**, and set both to **Start**.

To use another SQL Server, set `ConnectionStrings__LostLink`. To point the remote application at another address, change `ApiBaseUrl` in `LostLink.Remote/appsettings.json`.

## Where each requirement is

| Requirement | Implementation |
| --- | --- |
| Q1a Model | `Data/LostLinkContext.cs` maps the four tables and the `ReportDirectory` view. All queries are LINQ in `Services/`. No page uses SQL commands. |
| Q1a Sharing data | View models in `ViewModels/`, collections passed to views, `ViewBag`, `TempData`, session, cookie and cache. |
| Q1b Controllers | Members: `LostItemsController`, `FoundItemsController`, `ClaimsController`. Administrators: `AdminController`. Each one searches, adds, updates and deletes. |
| Q1c Views | One folder per controller in `Views/`, a common `_Layout.cshtml`, and validation on every data-entry form in the browser and on the server. |
| Q2a Web API | `Controllers/Api/`: `api/lostitems`, `api/founditems`, `api/claims` and `api/account`. |
| Q2b Remote application | `LostLink.Remote`. Each page lists the API requests it sent and their status codes. |

## Web API

| Request | Purpose | Success |
| --- | --- | --- |
| `POST api/account/register` | Create a member account | 201 |
| `POST api/account/login` | Get a bearer token, valid for one hour | 200 |
| `GET api/lostitems?q=&category=&status=&mine=` | Search | 200 |
| `GET api/lostitems/{id}` and `/{id}/matches` | One report, and its scored matches | 200 |
| `POST api/lostitems` | Add | 201 |
| `PUT api/lostitems/{id}` | Update your own report | 204 |
| `DELETE api/lostitems/{id}` | Delete your own report | 204 |
| `api/founditems` | The same requests for found items | |
| `GET api/claims?q=&status=`, `GET`, `POST`, `PUT`, `DELETE` | Your own claims | 200, 201, 204 |

Searching reports is public. Everything that changes data, and everything about claims, needs the token. Failures return 400, 401, 403, 404 or 409 with a JSON explanation. `LostLink.Web/LostLink.Web.http` has requests to try in Visual Studio.

## Rules the application enforces

- Members change only their own reports and claims. Administrators can change any report.
- A found item with a pending claim cannot be edited or deleted until the claim is decided.
- Approving a claim marks both reports as matched and rejects the other pending claims in one transaction.
- The expected answer is shown only to administrators and the finder. Contact details appear to the claimant and the finder after approval.
