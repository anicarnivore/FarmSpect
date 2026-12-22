# FarmSpect

**FarmSpect** is a mobile-responsive agricultural price analytics and producer verification web app built for **COMP 019 — Application Development and Emerging Technologies** (Polytechnic University of the Philippines – Manila, BSCS 3-2 Group 11).

It helps farmers, buyers, and administrators track farmgate and market crop prices across Luzon (**CAR**, **Region III**, **Region IV-A**, and **NCR**).

## Members
| Name |
| --- |
| Antolin, Anicah Kim |
| Boisilio, Jewelle Melody |
| Monterey, Reine Arabelle |
| Sevilla, Mark Elijah |


## Key Features

- **Price Logging & Verification:** Verified producers can log crop prices (must be greater than `₱0`) with a **24-hour modifying window** and ownership checks. Logs outside normal ranges are flagged as outliers for review.
- **Regional Price Analytics:** View real-time **MIN**, **AVG**, and **MAX** prices across `Same City`, `Same Region`, and `Compare Regions` views.
- **Role-Based Auth & Verification:** Supports `Admin`, `Producer`, and `Buyer` roles with unique mobile number validation, valid ID upload, and Admin approval for new producers.
- **Bilingual UI (EN / TL):** Toggle between English and Tagalog with automatic English fallback for missing keys.

## Tech Stack

- **Backend:** ASP.NET Core MVC (`.NET 10`)
- **Database:** Entity Framework Core + SQLite (`app.db`)
- **Authentication:** ASP.NET Core Identity with Roles
- **Frontend:** Bootstrap 5, Bootstrap Icons, Razor Views

## Running Locally

Prerequisites: [.NET 10 SDK](https://dotnet.microsoft.com/download)

1. Clone the repository and open the project folder:
   ```powershell
   git clone [https://github.com/anicarnivore/FarmSpect.git](https://github.com/anicarnivore/FarmSpect.git)
   cd FarmSpect
   ```
2. Restore packages and run the app:
   ```powershell
   dotnet restore
   dotnet run
   ```
3. Open the local URL shown in the terminal (default: `http://localhost:5062` or `https://localhost:7076`).

> The SQLite database (`app.db`) is automatically migrated and seeded on startup.

## Demo Accounts

All seeded accounts use the password: `FarmSpectGroup11!`

| Role | Status | Email | Location |
| --- | --- | --- | --- |
| Admin | Verified | `admin@farmspect.ph` | Manila, NCR |
| Producer | Verified | `farmer.car@farmspect.ph` | La Trinidad, CAR |
| Producer | Verified | `farmer.r3@farmspect.ph` | San Jose City, Region III |
| Producer | Verified | `farmer.r4a@farmspect.ph` | Tagaytay, Region IV-A |
| Producer | Pending | `farmer.pending@farmspect.ph` | Buguias/Atok, CAR |
| Buyer | None | `buyer.ncr@farmspect.ph` | Quezon City, NCR |

## Project Structure

- `Controllers/` — MVC controllers (`Home`, `PriceLogs`, `Language`, and feature branches)
- `Data/` — `ApplicationDbContext`, EF Core migrations, `DbInitializer`, and `PhilippineLocations`
- `Models/` — Entities (`ApplicationUser`, `Crop`, `PriceLog`, `HarvestListing`, `Order`, `OrderItem`)
- `Services/` — Business logic and `LocalizationService`
- `ViewModels/` — Strongly typed form and display models
- `Views/` — Razor views and shared layouts
- `wwwroot/` — Static assets (CSS, JS, Bootstrap)

## Contributing

- Work on a separate branch for each feature and open a **Pull Request** into `main`.
- Keep `bin/`, `obj/`, and local database files (`app.db`, `app.db-shm`, `app.db-wal`) untracked.
