# ASVS Security Auditor

ASP.NET Core 8 web application that helps security teams conduct structured audits against the **OWASP Application Security Verification Standard (ASVS)** and other recognized norms (ISO 27001, NIST, GDPR). Auditors can create audit sessions, work through verification checklists, track findings, and generate reports. The app ships with a built-in **AI assistant** powered by Google Gemini that answers auditors' questions about specific controls in real time.

## Features

- **Role-based access** (Admin / Auditor) with ASP.NET Core Identity
- **Standards management** — import ASVS or any custom standard from XML/Excel
- **Audit sessions** with categorized checklists, status tracking, and notes
- **Reporting** — export audit results and view progress dashboards
- **AI Chatbot (Gemini)** — floating assistant trained on ASVS, ISO 27001, NIST CSF, GDPR, PCI-DSS
- **SQLite backend** with automatic ASVS dataset seeding (no DB server needed)

## Tech Stack

- ASP.NET Core 8 (MVC)
- Entity Framework Core 8 + SQLite
- ASP.NET Core Identity
- Google Gemini API (`gemini-2.5-flash`)
- Bootstrap 5 + Bootstrap Icons

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download)
- A free [Google Gemini API key](https://aistudio.google.com/app/apikey)

## Setup

1. **Clone the repository**
   ```bash
   git clone https://github.com/elhazimeessaddiq/SecurityNorms.git
   cd SecurityNorms
   ```

2. **Add your Gemini API key** — open `appsettings.json` and replace the placeholder:
   ```json
   "Gemini": {
     "ApiKey": "REPLACE_WITH_YOUR_GEMINI_API_KEY",
     "Model": "gemini-2.5-flash"
   }
   ```

3. **Run the app**
   ```bash
   dotnet run
   ```

   A local `asvs_auditor.db` SQLite file is created automatically with the OWASP ASVS dataset (286 verification items).

4. **Open the app** at <http://localhost:5152>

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
