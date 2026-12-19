# Task Management

The React client works with four .NET projects. The API serves JWT-authenticated requests. Business services coordinate application logic. The Repository project uses EF Core with SQL Server and Redis. Shared contains models, DTOs, and validation.

## Local setup

1. Install the .NET 10 SDK, Node.js 22.12 or later, SQL Server, and Redis. Install the EF CLI with `dotnet tool install --global dotnet-ef --version 10.0.16` if needed.
2. Use a development SQL Server database. Set the following backend configuration with .NET user secrets in `TaskManagement.API` or private environment variables.

   | Setting | Environment variable | Value |
   | --- | --- | --- |
   | `ConnectionStrings:DefaultConnection` | `ConnectionStrings__DefaultConnection` | SQL Server connection string |
   | `Redis:ConnectionString` | `Redis__ConnectionString` | Redis endpoint and credentials if required |
   | `Redis:InstanceName` | `Redis__InstanceName` | Optional separate prefix for each database/environment |
   | `Jwt:Key` | `Jwt__Key` | Private signing key of at least 32 bytes |
   | `Jwt:Issuer` | `Jwt__Issuer` | API issuer |
   | `Jwt:Audience` | `Jwt__Audience` | Intended audience |
   | `Admin:Email` | `Admin__Email` | Seed Admin email |
   | `Admin:Password` | `Admin__Password` | Seed Admin password that meets ASP.NET Identity requirements |

3. From this client directory, apply the existing migrations and start the API. The launch profile uses port 5069.

   ```powershell
   $env:ASPNETCORE_ENVIRONMENT = 'Development'
   dotnet ef database update --project ../../TaskManagement.Repository --startup-project ../../TaskManagement.API
   dotnet run --project ../../TaskManagement.API
   ```

4. In a separate terminal in this directory, copy the example environment file and start Vite. The environment file contains the public API URL only.

   ```powershell
   Copy-Item .env.example .env.local
   npm.cmd ci
   npm.cmd run dev
   ```

5. Open the Vite URL (normally `http://localhost:5173`) and sign in with the seeded Admin. In **Team Members**, add a person and use **Create account** to create a Member or ProjectManager login. On a project's detail page, use **Add project member** with the person's team member ID.

## Access and API

- **Admin** can manage projects, work items, the team directory, accounts, and project memberships.
- **ProjectManager** can read and edit assigned projects and manage work items within those projects. Moving a work item requires access to both projects.
- **Member** can read assigned projects, their rosters, summaries, and work items. Members can patch the status of work items assigned to their own linked team member. The status endpoint accepts only `status`.
- `GET /api/projects` accepts `pageNumber`, `pageSize`, `search`, `sortBy` (`id`, `name`, `createdAt`), and `sortDirection` (`asc`, `desc`).
- `GET /api/workitems` and `GET /api/projects/{id}/workitems` accept paging, `search`, `status`, `priority`, `assignedToId`, `dueDateFrom`, `dueDateTo`, `sortBy` (`createdAt`, `title`, `status`, `priority`, `dueDate`), and `sortDirection`. The global route also accepts `projectId`. Date-only upper bounds include the selected day. Work items without a due date appear last in either due-date sort.
- `GET /api/projects/{id}/summary` returns project totals. The existing `GET /api/workitems/{projectId}/summary` route remains available. Project authorization and existence are checked before Redis lookup. A work item mutation changes the summary cache version for affected projects.
- `GET /api/projects/{id}/members` returns team member IDs, names, and project roles. Admins can add or remove membership with `PUT` or `DELETE` on `/api/projects/{id}/members/{teamMemberId}`.
- `PATCH /api/workitems/{id}/status` accepts a status of `pending`, `inprogress`, or `completed`. `POST /api/auth/logout` revokes the submitted refresh token. Access tokens expire independently.

## Verify

Use an isolated SQL Server database and Redis prefix for the integration suite. Apply the same migrations and start the API with that configuration first. The suite creates uniquely named fixtures, removes its work items and projects, and leaves the two linked test accounts in the test database.

```powershell
dotnet build ../TaskManagementProject.slnx
npm.cmd run lint
npm.cmd run build

$env:TASK_API_TEST_URL = 'http://localhost:5069/api'
$env:TASK_API_TEST_ADMIN_EMAIL = Read-Host 'Test Admin email'
$env:TASK_API_TEST_ADMIN_PASSWORD = [System.Net.NetworkCredential]::new('', (Read-Host 'Test Admin password' -AsSecureString)).Password
node --test tests/api.integration.test.mjs
Remove-Item Env:TASK_API_TEST_ADMIN_PASSWORD
```

The integration test covers project and work item CRUD, team member CRUD, project membership for all three roles, all seven primary work item sorts with filtering and pagination, cached summary authorization and invalidation, status-only validation, concurrent refresh rotation, token replay rejection, and logout revocation.

If a local API is already running, restart it after rebuilding. In development, check `http://localhost:5069/swagger/v1/swagger.json` for `sortBy` on `GET /api/WorkItems` and the project-scoped work item route to confirm that the React client is reaching the rebuilt API.
