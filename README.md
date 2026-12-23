<div align="center">

  <img src="./bestsecret-banner.gif" alt="BestSecret — Perfumery & Beauty. Discover your elegance." width="100%" />

  <h3>Discover. Shop. Indulge.</h3>

  A modern e-commerce experience for fragrances, cosmetics and beauty essentials.

  <a href="#about">About</a> ·
  <a href="#features">Features</a> ·
  <a href="#technology-stack">Tech Stack</a> ·
  <a href="#order-flow">Order Flow</a>

  <br /><br />

  <img alt="Angular" src="https://img.shields.io/badge/Angular-191919?style=flat-square&logo=angular&logoColor=E3BE79" />
  <img alt="ASP.NET Core" src="https://img.shields.io/badge/ASP.NET%20Core-191919?style=flat-square&logo=dotnet&logoColor=E3BE79" />
  <img alt="PostgreSQL" src="https://img.shields.io/badge/PostgreSQL-191919?style=flat-square&logo=postgresql&logoColor=E3BE79" />
  <img alt="WhatsApp" src="https://img.shields.io/badge/WhatsApp-191919?style=flat-square&logo=whatsapp&logoColor=E3BE79" />

</div>

---

## About

**BestSecret** is a beauty and lifestyle storefront designed to make discovering and purchasing products simple, elegant and accessible.

The platform combines a responsive customer-facing store with an administration panel for managing the product catalog. Instead of traditional online payments, customers can send their order directly to the store via WhatsApp.

## Features

| Storefront | Administration |
| :--- | :--- |
| Fragrances, cosmetics and more | Product and category management |
| Collections for men, women and kids | Product images and descriptions |
| Shopping cart and quantity controls | Regular and discounted pricing |
| English and Azerbaijani language options | Optional color and shade codes |
| WhatsApp-based checkout | Flexible catalog management |
| Mobile-friendly shopping experience | Centralized administration |

## Technology Stack

| Layer | Technology |
| :--- | :--- |
| Frontend | Angular |
| Backend | ASP.NET Core / C# |
| Database | PostgreSQL |
| Order integration | WhatsApp |

## Local Development

On Windows, use Windows PowerShell 5.1 or newer, Docker Desktop, the .NET 10 SDK, and Node 24.15 or later in Node 24. Copy `.env.example` to `.env` once and fill in the three credentials. An existing local database needs its current PostgreSQL password.

```powershell
.\dev.ps1
```

The script starts PostgreSQL, the API at port 5080, and Angular at port 4200. It installs frontend dependencies when needed and prints the storefront and admin addresses once they are ready. Press Ctrl+C to stop the API and Angular. PostgreSQL and its data stay available for the next run. See the [production deployment guide](deploy/README.md) for the VPS workflow.

## Order Flow

```mermaid
flowchart LR
    A[Discover products] --> B[Add to cart]
    B --> C[Review order]
    C --> D[Send via WhatsApp]
    D --> E[Confirm with store]
    classDef accent fill:#211c15,stroke:#c9a76c,color:#f4e5c7;
    class A,B,C,D,E accent;
```

No integrated payment gateway is required. The checkout message includes the selected products and quantities, allowing the customer and store to complete the order directly.

---

<div align="center">

  **BEST SECRET**

  <sub>Elegance in every detail.</sub>

</div>
