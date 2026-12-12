<div align="center">

<img src="JuniperBank.MVC/wwwroot/images/logo.svg" alt="Juniper Bank" width="320">

### "Your money, rooted in trust."

![.NET](https://img.shields.io/badge/.NET-8-13271D?style=for-the-badge&logo=dotnet&logoColor=white)
![C#](https://img.shields.io/badge/C%23-API%20%2B%20MVC-1F7A52?style=for-the-badge&logo=csharp&logoColor=white)
![Auth](https://img.shields.io/badge/Auth-ASP.NET%20Identity%20%2B%20JWT-3DDC97?style=for-the-badge)
![Encryption](https://img.shields.io/badge/Data-AES--256--GCM-D9B45B?style=for-the-badge)
![Status](https://img.shields.io/badge/status-in%20development-lightgrey?style=for-the-badge)

</div>

---

## 📖 About

**Juniper** is a learning-focused banking system built with a clean separation between a **REST API** and an **ASP.NET Core MVC** front end. Everyone gets a tailored view: customers see their own money, tellers serve customers, admins run the bank, and nobody sees more than their role requires.

> ⚠️ **Educational project.** Do not use it to hold real money or real personal data without a professional security review.

## ✨ Features

| Area | What it does |
|---|---|
| 👤 **Accounts** | Open, freeze, close accounts. Each gets a valid, generated **IBAN** |
| 🧾 **Transactions** | Deposits, withdrawals, transfers, with full history |
| 🏦 **Teller desk** | Tellers look up customers, process cash operations, upload ID photos |
| 🛡️ **Admin panel** | Manage users, roles, tellers, and audit logs |
| 🔐 **Encryption** | Sensitive fields (national ID, phone, address) encrypted at rest |
| 🖼️ **Images** | Validated uploads handled by the MVC app: avatars in `wwwroot/uploads`, ID documents in private `App_Data` |
| 📱 **Responsive UI** | Mobile-first dark green theme |

## 🔑 Roles and visibility

| | Customer | Teller | Admin |
|---|:---:|:---:|:---:|
| View **own** accounts and transactions | ✅ | ✅ | ✅ |
| View **any customer's** accounts | ❌ | ✅ | ✅ |
| Deposit / withdraw over the counter | ❌ | ✅ | ✅ |
| Transfer between own accounts | ✅ | ❌ | ❌ |
| Create / remove tellers | ❌ | ❌ | ✅ |
| Read audit log | ❌ | ❌ | ✅ |
| See decrypted national ID | ❌ | 🔸 last 4 digits | ✅ |

> Role checks are enforced **in the API**. The MVC layer only hides buttons, it is not a security boundary.

## 🏗️ Architecture

```mermaid
flowchart LR
    B[Browser] -->|HTML + /uploads/*.png| M[Juniper.Mvc]
    M -->|ImageService| W[(wwwroot/uploads)]
    M -->|HTTPS + JWT, image path only| A[Juniper.Api]
    A --> S[Services: Accounts, IBAN, Crypto]
    S --> D[(Database)]
```

## 🎨 Design

| Token | Hex | Used for |
|---|---|---|
| Night | `#07110C` | Page background |
| Pine | `#0D1B14` | Cards, navigation |
| Moss | `#13271D` | Inputs, table headers |
| Emerald | `#3DDC97` | Buttons, links, money in |
| Gold | `#D9B45B` | Balances, avatar ring |

Fonts: **Fraunces** (headings) and **DM Sans** (body). The theme is dark-only (`color-scheme: dark`).

## 🚀 Getting started

```bash
git clone https://github.com/<you>/juniper.git
cd juniper

# 1. Secrets live in user-secrets, never in git
cd src/Juniper.Api
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Default" "<your connection string>"
dotnet user-secrets set "Jwt:Key" "<at least 32 random characters>"
dotnet user-secrets set "Crypto:MasterKey" "<base64 of 32 random bytes>"

# 2. Create the database
dotnet ef database update

# 3. Run both projects
dotnet run --project src/Juniper.Api
dotnet run --project src/Juniper.Mvc
```

Generate a key: `openssl rand -base64 32` or `[Convert]::ToBase64String((1..32 | % {Get-Random -Max 256}))` in PowerShell (use `RandomNumberGenerator` in real code).

## 🔒 Security notes

- Passwords are **hashed** by ASP.NET Identity (never encrypted, never stored in plain text).
- Sensitive columns use **AES-256-GCM** with a unique nonce per value.
- Keys and connection strings come from user-secrets or environment variables.
- Avatars are public files in the MVC `wwwroot/uploads`. ID documents are **never** put in `wwwroot`; they go to `App_Data` and are served only after an authorization check.

## 🗺️ Roadmap

- [x] Project structure and theme
- [x] Defining dtos and user service interfaces
- [x] JWT and role seeder setup
- [ ] User services implementation
- [ ] Bank card services and IBAN generation
- [ ] Transactions and audit log
- [ ] App front-end design
- [ ] Teller and admin dashboards
- [ ] Testing stage
- [ ] Deployment

## 📄 License

MIT, see `LICENSE`.
