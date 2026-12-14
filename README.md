# TenantHub

TenantHub is a backend API for a multi-company application.
Each company has its own users, and users can only see their own company's data.
The frontend is in a separate project: `tenanthub-web` (Angular).

## How to run
1. Make sure .NET SDK and SQL Server are installed
2. Open a terminal in the project folder
3. Install dotnet-ef: `dotnet tool install --global dotnet-ef`
4. Make a copy of `.env.example`, name it `.env`, then fill in:
   - The connection string (server name and database name)
   - `ADMIN_EMAIL` and `ADMIN_PASSWORD` for the first admin
   - `JWT_KEY`: a random secret of at least 32 characters
   - `FRONTEND_ORIGIN`: the Angular app URL (`http://localhost:4200`), the only origin allowed by CORS
5. Build the database: `dotnet ef database update`
6. Run: `dotnet run` (the first admin and two sample companies are created automatically)

## How to test
- Admin login → `POST /auth/admin/login` with the admin email and password from `.env`. Copy the returned token.
- Create user → `POST /users` with the admin token as `Authorization: Bearer <token>`.
  Body: `email`, `password`, `companySlug` (`innovation-grid` or `orange-company`).
- User login → `POST /auth/user/login` with `email`, `password`, `companySlug`. Copy the returned token.
- Current user → `GET /current-user` with the user token. Returns the user and their company only.

Run the automated tests:
```
dotnet test TenantHub.Tests
```
## Projects API

Each company manages its own projects. All `/projects` requests need a **user** token
(`Authorization: Bearer <token>` from `POST /auth/user/login`).
The company is always read from the token, never from the request body,
so a user can only see and change their own company's projects.

| Method | URL | Result |
|---|---|---|
| GET | `/projects` | Paged list of the company's projects |
| GET | `/projects/{id}` | `200`, or `404` if it doesn't exist or belongs to another company |
| POST | `/projects` | `201` with the new project, `400` if invalid, `409` if the name already exists in the company |
| PUT | `/projects/{id}` | `200`, `400`, `404` (same rule as GET), or `409` for a duplicate name |
| DELETE | `/projects/{id}` | `204`, or `404` (same rule as GET) |

**Body for POST and PUT**
- `name`: required, max 100 characters, unique inside the company
- `description`: optional, max 500 characters
- `status`: `0` Planned, `1` Active, `2` Completed

**Options for `GET /projects`** (all optional)

| Option | Values | Default |
|---|---|---|
| `search` | part of the project name | none |
| `status` | `0`, `1` or `2` | all statuses |
| `page` | 1 or more | `1` |
| `pageSize` | 1 to 50 | `10` |
| `sortBy` | `name` or `createdDate` | `createdDate` |
| `sortDir` | `asc` or `desc` | `desc` (newest first) |

Example: `GET /projects?search=app&status=1&page=1&pageSize=5&sortBy=name&sortDir=asc`

Response:
```json
{ "items": [ ... ], "page": 1, "pageSize": 10, "totalCount": 23 }
```
`totalCount` is the number of all matching projects (before paging), so the frontend can work out the number of pages.
An invalid `page` or `pageSize` returns `400`.

### Try it
1. Install the **REST Client** extension in VS Code.
2. Start the API with `dotnet run`.
3. Open `TenantHub.http` and click **Send Request** on each request, in order.
   Each request's title says the expected result.

### Automated tests
`dotnet test TenantHub.Tests` also runs `ProjectsTests`: create and get in the same company,
another company gets `404` on get, update and delete, the list shows only the company's own projects,
a duplicate name returns `409`, and an empty name returns `400`.
The tests use the database from `.env` and create test users and projects with unique names.