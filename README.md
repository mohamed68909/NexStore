# 🛒 NexStore — Modern E-Commerce Platform

[![Backend](https://img.shields.io/badge/ASP.NET%20Core-9.0%20Web%20API-512BD4?style=for-the-badge&logo=.net)](https://dotnet.microsoft.com/)
[![Frontend](https://img.shields.io/badge/React-19%20+%20Vite%20+%20Tailwind%204-204BC2?style=for-the-badge&logo=react)](https://react.dev/)
[![Database](https://img.shields.io/badge/SQL%20Server-2022-CC292B?style=for-the-badge&logo=microsoftsqlserver)](https://www.microsoft.com/sql-server)
[![Payments](https://img.shields.io/badge/Stripe-Integration-008CDD?style=for-the-badge&logo=stripe)](https://stripe.com)
[![License](https://img.shields.io/badge/License-MIT-green?style=for-the-badge)](LICENSE)

**NexStore** is a full-stack, modern e-commerce platform built with **ASP.NET Core 9.0 Web API** and **React 19 + TypeScript + Vite + Tailwind CSS v4**, following the **NexStore Figma design system** with full Arabic (RTL) and English (LTR) support, JWT + OTP authentication, Stripe checkout, wishlist, verified product reviews, and a seller marketplace center.

---

## 🌟 Key Features

### 🛍️ Customer Storefront (`NexStore.React`)
- **Figma-Aligned Design System**: Clean editorial storefront using the `--nx-*` palette, `Cairo` & `Inter` typography, and bilingual RTL/LTR switching.
- **Catalog & Instant Search**: Category filtering, sorting, pagination, and live search autocomplete.
- **Cart Drawer & Full Cart**: Persistent shopping cart with real-time item quantities, stock validation, and coupon support.
- **Checkout & Stripe Payments**: Secure checkout with Stripe integration and order confirmation flow.
- **Wishlist, Verified Reviews & Order Tracking**: Save favorites, post verified reviews, and track orders from Pending to Completed.
- **Seller Center**: Dedicated marketplace experience for sellers to manage products and fulfillment.

### 🔐 Security & Identity (`NexStore.Api`)
- **ASP.NET Core Identity + JWT Bearer Auth**: Secure token-based authentication with account lockout protection and rate limiting.
- **6-Digit Email OTP (MFA)**: Verification codes for registration and login with expiry and attempt limits.
- **UTC Time Standardization**: Consistent `DateTimeOffset.UtcNow` timestamps across orders, reservations, and notifications.

---

## 🛠️ Technology Stack

| Layer | Technology |
| :--- | :--- |
| **Backend API** | ASP.NET Core 9.0 Web API, JWT Bearer, Rate Limiting |
| **Frontend** | React 19, TypeScript, Vite 8, Tailwind CSS v4, React Router v7 |
| **ORM / Data Access** | Entity Framework Core 9.0 |
| **Database** | Microsoft SQL Server (with Full-Text Search index) |
| **Payments** | Stripe.net SDK |
| **Testing** | xUnit, Moq, FluentAssertions, EF Core InMemory |

---

## 🏗️ Project Architecture

```text
NexStore.sln
├── NexStore.Api/           # ASP.NET Core 9.0 Web API (Controllers, DTOs, Middleware)
├── NexStore.React/         # React 19 + TypeScript + Vite Storefront (Figma Design)
├── NexStore.Services/      # Business Logic Layer (Order, Cart, Product, Seller, Wishlist, Reviews, OTP)
├── NexStore.DataAccess/    # EF Core DbContext, Repositories, Migrations, DemoDataSeeder
├── NexStore.Entities/      # Domain Entities & ViewModels
├── NexStore.Utilities/     # Shared Utilities, Constants (SD), EmailSender, StripeData
└── NexStore.Tests/         # Unit & Integration Tests
```

---

## 🚀 Getting Started

### Prerequisites
- [.NET 9.0 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [Node.js 20+](https://nodejs.org/)
- [SQL Server](https://www.microsoft.com/sql-server) (LocalDB or Express)
- [Stripe Account](https://stripe.com) (for test API keys)

### Installation & Setup

1. **Restore & Build Backend**
   ```bash
   dotnet restore NexStore.sln
   dotnet build NexStore.sln
   ```

2. **Configure Settings**
   Update `NexStore.Api/appsettings.json` with your Database Connection String, JWT secret, Stripe Keys, and Email settings:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=NexStore;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True;Encrypt=False"
     },
     "Jwt": {
       "Key": "YOUR_JWT_SECRET_KEY_MUST_BE_32_BYTES_LONG",
       "Issuer": "NexStoreApi",
       "Audience": "NexStoreClients"
     }
   }
   ```

3. **Apply Database Migrations**
   ```bash
   dotnet ef database update --project NexStore.DataAccess --startup-project NexStore.Api
   ```

4. **Run the Backend API**
   ```bash
   dotnet run --project NexStore.Api
   ```

5. **Run the React Storefront**
   ```bash
   cd NexStore.React
   npm install
   npm run dev
   ```

6. **Run Tests**
   ```bash
   dotnet test NexStore.sln
   ```

---

## 📄 License
This project is open-source and available under the [MIT License](LICENSE).

Developed with ❤️ by **Mohamed Ashraf**
