# LostLink · COMP4701 Phase 2

LostLink helps campus users report missing and found items, compare likely matches, and verify claims before a handover. Phase 2 uses ASP.NET Core 8 Razor Pages, Bootstrap, jQuery and SQL Server with parameterized ADO.NET commands.

## Run locally

Requirements: a .NET 8-compatible SDK and runtime, SQL Server LocalDB and `sqlcmd`.

From the project directory, run:

~~~powershell
sqllocaldb start MSSQLLocalDB
sqlcmd -S '(localdb)\MSSQLLocalDB' -E -C -b -i Database/Setup.sql
dotnet build LostLink.sln
dotnet run --project LostLink.csproj --no-build
~~~

Open the URL printed by `dotnet run`. The setup script creates the `LostLinkPhase2` database, adds sample reports and a pending claim, and can be run again without overwriting existing rows. To use another SQL Server instance, run the setup against that instance and set `ConnectionStrings__LostLink` to its connection string.

### Demo accounts

Register a member account from the sign-in page. To use the pre-seeded student and administrator accounts, set a password for each in PowerShell. Each password must be 10 to 128 characters.

~~~powershell
foreach ($account in 'campus-admin', 'campus-student') {
    try {
        $env:LOSTLINK_DEMO_PASSWORD = Read-Host "Set local password for $account" -MaskInput
        dotnet run --project LostLink.csproj --no-build -- --set-demo-password $account
        if ($LASTEXITCODE) { throw "Could not set password for $account" }
    }
    finally { Remove-Item Env:LOSTLINK_DEMO_PASSWORD -ErrorAction SilentlyContinue }
}
~~~

The seeded accounts are disabled for sign-in until a password is set. The application stores salted password hashes. The public registration page creates member accounts.

## Phase 2 rubric

| Requirement | Implementation |
| --- | --- |
| Query strings | Details links use `kind` and `id`. The live found-report preview passes the match fields in its AJAX query. |
| TempData | Registration, sign-in, report creation and claim actions show feedback after redirects. |
| Session State | The last lost report created during the session is available from the home page and can be linked to a claim. |
| Cookies | The Browse category preference persists in a browser cookie. The sign-in form also offers a persistent authentication cookie. |
| Application State | One shared home-visit counter counts requests across users until the application restarts. |
| Cache State | Dashboard SQL counts are cached for 30 seconds and invalidated after writes. |
| SQL Server tables | `Users`, `LostItems`, `FoundItems` and `Claims` contain primary keys, foreign keys, checks, defaults and demo rows. |
| SQL view | Browse reads the combined lost and found report directory from `dbo.ReportDirectory`. |
| SELECT and display | Home, Browse, Details, Match Centre, My Claims and the Claims desk read SQL Server records. The form and display types support Razor binding and matching. |
| INSERT, UPDATE and DELETE | Submit reports and claims, approve or reject a claim as an administrator, or withdraw your own pending claim. Approval updates related statuses in one transaction. |
| Validation and errors | Razor and jQuery validation, server-side date checks, database constraints, parameterized SQL and user-facing errors. |

## Demonstration sequence

1. Open Browse and Match Centre. Filter the directory, reload it to show the saved category, and expand the seeded match to show the scoring reasons.
2. Sign in as a member, submit a lost report and follow its Details link. Return home to show the session link to the last lost report.
3. Sign in as a second user, submit a found report and show the AJAX preview. As the member, submit a claim and check its status in My Claims. Withdraw a pending claim to show DELETE.
4. Sign in as the administrator and approve or reject a pending claim at the Claims desk. For an approved claim, show the contact details while signed in as a participant.
5. Show the SQL schema, sample data, joined claim relationships, the directory view, and the parameterized commands in `Data/LostLinkStore.cs`.

## Team contribution and recording

Said Alsawafi (140004) and Almutaz Alhadhrami (134812) worked jointly on the database design, Razor Pages integration, state management, claim workflows, testing and documentation. See [the Phase 2 project report](docs/LostLink_Phase2_Report.docx) for the contribution table.

| Presenter | Recording segment |
| --- | --- |
| Said Alsawafi | SQL-backed directory, report creation, live preview, session state and category cookie |
| Almutaz Alhadhrami | Claim submission and withdrawal, administrator review, restricted handover details and SQL implementation |

Both members should take equal speaking time and commit their own contributions on GitHub. After recording, upload the source code and video to GitHub and Moodle.
