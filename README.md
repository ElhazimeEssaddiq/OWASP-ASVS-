# ASVS Security Auditor

ASP.NET Core 8 web application that helps security teams conduct structured audits against the **OWASP Application Security Verification Standard (ASVS)** and other recognized norms (ISO 27001, NIST, GDPR). Auditors can create audit sessions, work through verification checklists, track findings, and generate reports. The app ships with a built-in **AI assistant** powered by Google Gemini that answers auditors' questions about specific controls in real time.

## Features

- **Role-based access** (Admin / Auditor) with ASP.NET Core Identity
- **Standards management** — import ASVS or any custom standard from XML/Excel
- **Audit sessions** with categorized checklists, status tracking, and notes
- **Reporting** — export audit results and view progress dashboards
- **AI Chatbot (Gemini)** — floating assistant trained on ASVS, ISO 27001, NIST CSF, GDPR, PCI-DSS
- **MySQL backend** with EF Core migrations and automatic ASVS dataset seeding

## Tech Stack

- ASP.NET Core 8 (MVC)
- Entity Framework Core 8 + Pomelo MySQL provider
- ASP.NET Core Identity
- Google Gemini API (`gemini-2.5-flash`)
- Bootstrap 5 + Bootstrap Icons

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- MySQL 8.x (or MariaDB) running on `localhost:3306`
- A free [Google Gemini API key](https://aistudio.google.com/app/apikey)

## Setup

1. **Clone the repository**
   ```bash
   git clone https://github.com/elhazimeessaddiq/SecurityNorms.git
   cd SecurityNorms
   ```

2. **Configure the database** — edit `appsettings.json` if your MySQL credentials differ:
   ```json
   "DefaultConnection": "server=localhost;port=3306;database=asvs_auditor;user=root;password=;CharSet=utf8mb4;"
   ```

3. **Add your Gemini API key** — open `appsettings.json` and replace the placeholder:
   ```json
   "Gemini": {
     "ApiKey": "REPLACE_WITH_YOUR_GEMINI_API_KEY",
     "Model": "gemini-2.5-flash"
   }
   ```

4. **Run the app**
   ```bash
   dotnet run
   ```

   The database, tables, and OWASP ASVS dataset are created automatically on first launch.

5. **Open the app** at <http://localhost:5152>

## Default Admin Account

| Field    | Value              |
|----------|--------------------|
| Email    | `admin@asvs.local` |
| Password | `Admin@123456`     |

## Project Structure

```
Controllers/       MVC + API controllers (Audit, Report, Admin, Chatbot, ...)
Models/            Domain entities + ViewModels
Data/              EF Core DbContext + seeders (Identity roles, ASVS dataset)
Services/          Business logic (AuditService, GeminiChatService, importers)
Views/             Razor views (Bootstrap 5 UI)
Migrations/        EF Core migrations
wwwroot/           Static assets (CSS, JS, libs)
```
