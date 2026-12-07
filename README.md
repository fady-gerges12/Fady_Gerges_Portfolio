# Fady Girgis Youssef - Bilingual Full-Stack Portfolio & CMS

A premium, enterprise-grade personal portfolio and content management system built with **ASP.NET Core MVC** and **MongoDB**.

## 🚀 Key Features

- **Public Portfolio**:
  - **Hero Section**: Profile avatar with animated glow border, availability badge, dynamic greeting, headline, call-to-actions, and social links.
  - **About Me**: Academic background (*Computer and Information Science Student / Software Engineer*), engineering philosophy, and key statistics counters.
  - **Skills Showcase**: Filterable categorized technical skills with animated proficiency progress bars.
  - **Featured Projects**: Category-filtered portfolio items with technology badges, live preview links, GitHub repositories, and dedicated case study views (`/projects/{slug}`).
  - **Certifications**: Showcase accredited credentials (ITI, Cisco, Upwork Freelance) with verification links and preview modals.
  - **Interactive Contact**: Direct communication channels (WhatsApp, Email, Phone, Location) and asynchronous AJAX contact form with anti-spam honeypot, anti-CSRF protection, and server-side rate limiting.
  - **CV / Resume**: Download latest active PDF resume with real-time download tracking.

- **Bilingual & Localization (EN / AR)**:
  - Instant language switching between English (LTR) and Arabic (RTL).
  - High-quality Arabic typography using Google Fonts (Cairo / Tajawal).
  - Clean bilingual document storage in MongoDB (`{ en: "...", ar: "..." }`) with automatic fallbacks.

- **Dual-Theme Engine (Dark / Light / System)**:
  - Zero-flash theme execution (`data-theme="dark"` / `data-theme="light"`).
  - Persistent preference stored in `localStorage` with OS system preference fallback.

- **Private Admin Dashboard (CMS)**:
  - **Stealth Route**: Concealed admin path configured via `ADMIN_ROUTE_SECRET` (`/<ADMIN_ROUTE_SECRET>/login`). Standard routes (`/admin`, `/login`, `/wp-admin`) return `404 Not Found`.
  - **Argon2id Authentication**: Cryptographic password hashing with salt, memory/iteration tuning, and session revocation upon password change.
  - **Security Auditing**: Logs login attempts, brute-force lockouts, and route probes.
  - **Visitor Analytics**: Privacy-conscious tracking (IP masking, device, browser, OS, referrer).
  - **Full CMS CRUD**: Manage Hero, About Me, Skills, Projects, Screenshots, Certifications, Social Links, and CV documents without touching source code.

---

## 🛠️ Technology Architecture

- **Framework**: ASP.NET Core MVC (.NET 10 LTS)
- **Database**: MongoDB (via official `MongoDB.Driver`)
- **Password Security**: Argon2id via `Konscious.Security.Cryptography.Argon2`
- **XSS Sanitization**: `HtmlSanitizer`
- **Styles**: Modern Vanilla CSS3 with CSS Variables, Flexbox, and Grid
- **Client Scripting**: Vanilla JavaScript (ES6+ Modules, Fetch API)
- **Email Alerts**: Asynchronous SMTP dispatch with anti-flood caching

---

## ⚙️ Configuration & Environment Variables

Configure application settings in `appsettings.Development.json` (gitignored), User Secrets, or through environment variables (see `.env.example`):

| Key | Description | Default / Example |
| :--- | :--- | :--- |
| `ConnectionStrings:MongoDB` | MongoDB Connection URI (Local or Atlas) | `mongodb+srv://...` |
| `MongoDB:DatabaseName` | Target Database Name | `FadyPortfolioDb` |
| `ADMIN_ROUTE_SECRET` | Secret URL prefix for admin portal | *(Set your own secret slug)* |
| `ADMIN_AUTHORIZED_EMAIL` | Authorized Administrator Email | `admin@example.com` |
| `ADMIN_INITIAL_PASSWORD` | Initial seed password for first run | *(Set a strong password)* |
| `NOTIFICATION_RECIPIENT_EMAIL` | Security alert destination email | `admin@example.com` |
| `Email:SmtpHost` | SMTP Server Host | `smtp.gmail.com` |
| `Email:SmtpPort` | SMTP Server Port | `587` |
| `Email:Username` | SMTP Username | *(Your SMTP username)* |
| `Email:Password` | SMTP App-Specific Password | *(Provide your app password)* |

---

## 🔑 Administrator Access

- **Admin Login Route**: `http://localhost:5000/<ADMIN_ROUTE_SECRET>/login`
- **Credentials**: Configured via `ADMIN_AUTHORIZED_EMAIL` and `ADMIN_INITIAL_PASSWORD` in `appsettings.Development.json` or environment variables.

*(You can change the password at any time from the Admin Dashboard under Settings & Security).*

---

## 🚀 Running the Application

To run the application locally:

```bash
dotnet run
```

Then open your browser to:
- **Public Portfolio**: `http://localhost:5000` (or `https://localhost:5001`)
- **Admin Login**: `http://localhost:5000/<ADMIN_ROUTE_SECRET>/login`
