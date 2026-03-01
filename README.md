# PiAxis – Mini Detail Library App

A mini architectural detail library for AEC (Architecture, Engineering & Construction).
Built with **ASP.NET Core 8** + **Angular 19** + **PostgreSQL**.

---

## Tech Stack

| Layer | Technology |
|-------|-----------|
| Backend | ASP.NET Core 8 Web API |
| Frontend | Angular 19 |
| Database | PostgreSQL |
| AI | Google Gemini API |

---

## Features

- View all architectural details
- Search details by title, tags, or description
- AI-powered detail suggestion based on drawing context (host element, adjacent element, exposure)
- Row-Level Security (RLS) with role-based data access

---

## Project Structure

```
piaxis-detail-library/
  ├── PiAxisApi/                  ← ASP.NET Core 8 Backend
  │     ├── Controllers/
  │     │     ├── DetailsController.cs
  │     │     ├── SuggestController.cs
  │     │     └── SecureDetailsController.cs
  │     ├── Models/
  │     │     ├── Detail.cs
  │     │     ├── DetailUsageRule.cs
  │     │     ├── User.cs
  │     │     ├── SuggestRequest.cs
  │     │     └── SuggestResponse.cs
  │     ├── Data/
  │     │     └── AppDbContext.cs
  │     ├── Services/
  │     │     └── GeminiService.cs
  │     ├── appsettings.example.json
  │     └── PiAxisApi.csproj
  ├── piaxis-ui/                  ← Angular 19 Frontend
  │     ├── src/
  │     │     └── app/
  │     │           ├── app.component.ts
  │     │           ├── app.component.html
  │     │           ├── app.component.css
  │     │           ├── app.config.ts
  │     │           └── services/
  │     │                 └── detail.service.ts
  │     └── package.json
  ├── rls-policies.sql            ← All RLS SQL in one file
  └── README.md
```

---

## Setup Instructions

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 18+](https://nodejs.org)
- [Angular CLI 19](https://angular.io/cli)
- [PostgreSQL](https://www.postgresql.org/download/)
- [Google Gemini API Key](https://aistudio.google.com) (free)

---

### Database Setup

1. Open **pgAdmin** or **psql**
2. Create the database:
   ```sql
   CREATE DATABASE "Piaxis_local";
   ```
3. Connect to `Piaxis_local` and run the schema + seed script from `rls-policies.sql`

---

### Backend Setup

1. Clone the repository:
   ```bash
   git clone https://github.com/YOURUSERNAME/piaxis-detail-library.git
   cd piaxis-detail-library/PiAxisApi
   ```

2. Copy the example settings file:
   ```bash
   cp appsettings.example.json appsettings.json
   ```

3. Open `appsettings.json` and fill in your credentials:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Host=localhost;Port=5432;Database=Piaxis_local;Username=postgres;Password=YOUR_PASSWORD",
       "RlsConnection": "Host=localhost;Port=5432;Database=Piaxis_local;Username=piaxis_user;Password=piaxis123"
     },
     "Gemini": {
       "ApiKey": "YOUR_GEMINI_API_KEY"
     }
   }
   ```

4. Run the API:
   ```bash
   dotnet run
   ```

5. Swagger UI is available at:
   ```
   https://localhost:7035/swagger
   ```

---

### Frontend Setup

1. Navigate to the frontend folder:
   ```bash
   cd piaxis-ui
   ```

2. Install dependencies:
   ```bash
   npm install
   ```

3. Start the Angular app:
   ```bash
   ng serve
   ```

4. Open in browser:
   ```
   http://localhost:4200
   ```

---

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| GET | `/details` | List all details |
| GET | `/details/search?q=` | Search by title, tags, description |
| POST | `/suggest-detail` | Get AI-powered detail suggestion |
| GET | `/secure/details` | RLS-protected endpoint (role-based) |

### POST /suggest-detail — Request Body
```json
{
  "hostElement": "External Wall",
  "adjacentElement": "Slab",
  "exposure": "External"
}
```

---

## How to Switch Users / Roles (RLS Testing)

The `/secure/details` endpoint accepts role information via **request headers**.
No real authentication is required — headers simulate the logged-in user.

### In Swagger UI

1. Open `https://localhost:7035/swagger`
2. Find `GET /secure/details`
3. Click **Try it out**
4. Fill in the header fields:

| Header | Value |
|--------|-------|
| `User-Role` | `admin` or `architect` |
| `User-Id` | `1` (admin) or `2` (architect) or any other number |

### Test Cases

#### Test 1 — Admin sees all 3 rows
```
User-Role : admin
User-Id   : 1
```
Expected: 3 rows returned

#### Test 2 — Architect who owns a user_project detail (3 rows)
```
User-Role : architect
User-Id   : 2
```
Expected: 3 rows (2 standard + 1 user_project they own)

#### Test 3 — Architect who owns no user_project details (2 rows)
```
User-Role : architect
User-Id   : 99
```
Expected: 2 rows (standard only — does not own the user_project detail)

### Using curl
```bash
# As admin
curl -H "User-Role: admin" -H "User-Id: 1" https://localhost:7035/secure/details

# As architect (owner)
curl -H "User-Role: architect" -H "User-Id: 2" https://localhost:7035/secure/details

# As architect (non-owner)
curl -H "User-Role: architect" -H "User-Id: 99" https://localhost:7035/secure/details
```

---

## RLS Policy Explanation

Row-Level Security is enabled and forced on the `details` table.
The API sets PostgreSQL **session variables** per request, and the database
enforces access rules automatically — no filtering in C# code.

### How It Works
```
Request → Controller reads headers
        → Sets: SET app.user_role = 'architect'
                SET app.user_id   = '2'
        → Runs: SELECT * FROM details
        → PostgreSQL applies RLS policies automatically
        → Only allowed rows returned
```

### Policy 1: admin_all_access
```sql
CREATE POLICY admin_all_access
    ON details FOR SELECT
    USING (current_setting('app.user_role', true) = 'admin');
```
**What it does:** If the session role is `admin`, all rows are visible with no restrictions.

---

### Policy 2: architect_standard_access
```sql
CREATE POLICY architect_standard_access
    ON details FOR SELECT
    USING (
        current_setting('app.user_role', true) = 'architect'
        AND source = 'standard'
    );
```
**What it does:** If the session role is `architect`, only details where `source = 'standard'` are visible.

---

### Policy 3: architect_own_project_access
```sql
CREATE POLICY architect_own_project_access
    ON details FOR SELECT
    USING (
        current_setting('app.user_role', true) = 'architect'
        AND source = 'user_project'
        AND owner_id = current_setting('app.user_id', true)::integer
    );
```
**What it does:** If the session role is `architect`, they can also see `user_project` details — but only the ones they own (matched by `owner_id`).

---

### Access Summary

| Detail ID | Source | Admin | Architect (User 2 – owner) | Architect (User 99 – non-owner) |
|-----------|--------|-------|---------------------------|----------------------------------|
| 1 | standard | ✅ | ✅ | ✅ |
| 2 | standard | ✅ | ✅ | ✅ |
| 3 | user_project | ✅ | ✅ (owns it) | ❌ |

---

### Key Design Decision
The filtering is enforced entirely at the **database level** using PostgreSQL RLS —
not in application code. This ensures security even if the API logic changes,
and cleanly separates business logic from data access security.

---

## Database Schema

```sql
details         (id, title, category, tags, description, source, owner_id)
detail_usage_rules (id, detail_id, host_element, adjacent_element, exposure)
users           (id, email, role)
```
