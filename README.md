# 🛒 E-Commerce Backend API

A complete E-Commerce Backend REST API built with **C#, ASP.NET Core 10, Entity Framework Core 10, and SQL Server**.

This project demonstrates the development of a real-world e-commerce backend system, focusing on business logic, database design, inventory management, secure authentication, order processing, and data consistency.

The system is designed to handle important e-commerce challenges such as concurrent purchase attempts, temporary stock reservations, and preserving historical order information.

---

## 📌 Project Overview

The E-Commerce API provides backend functionality for an online store where customers can browse products, manage shopping carts, reserve available stock, and place orders.

Administrators can manage the product catalog, categories, inventory, customers, and orders.

The project follows a **Three-Tier Architecture** to separate presentation, business logic, and data access responsibilities.

---

## 🛠️ Technologies & Tools

| Technology | Purpose |
|---|---|
| C# | Programming Language |
| .NET 10 | Application Framework |
| ASP.NET Core Web API | RESTful API Development |
| Entity Framework Core 10 | Object-Relational Mapping |
| SQL Server | Relational Database |
| ASP.NET Core Identity | Authentication & User Management |
| JWT | Token-Based Authentication |
| AutoMapper | Object Mapping |
| FluentValidation | Request Validation |
| Serilog | Application Logging |
| Swagger / OpenAPI | API Documentation |
| xUnit | Automated Testing |
| Moq | Dependency Mocking |

---

## 🏗️ Architecture

The application follows a **Three-Tier Architecture** with clear separation of concerns.

```text
ECommerce
│
├── ECommerce.PL
│   └── Presentation Layer
│       ├── Controllers
│       ├── Middleware
│       ├── Extensions
│       └── Configuration
│
├── ECommerce.BLL
│   └── Business Logic Layer
│       ├── DTOs
│       ├── Services
│       ├── Validators
│       ├── Mapping
│       └── Exceptions
│
├── ECommerce.DAL
│   └── Data Access Layer
│       ├── Entities
│       ├── Configurations
│       ├── Repositories
│       ├── Data
│       ├── Identity
│       └── Migrations
│
└── ECommerce.Tests
    └── Automated Testing
```

### 1. Presentation Layer (PL)

Responsible for:
- REST API endpoints and controllers.
- HTTP request and response handling.
- Authentication and authorization.
- Middleware and exception handling.
- API documentation.

### 2. Business Logic Layer (BLL)

Responsible for:
- Application business rules.
- Business workflows.
- Application services.
- DTOs and validation.
- Object mapping.
- Business exception handling.

### 3. Data Access Layer (DAL)

Responsible for:
- Entity Framework Core.
- Database entities and configurations.
- Repository implementations.
- Database relationships and constraints.
- Identity persistence.
- Database migrations.

### 4. Testing Layer

Responsible for:
- Unit testing.
- Integration testing.
- Business rule verification.
- Testing critical application workflows.

---

## ✨ Core Features

### 🔐 Authentication & Authorization

- Customer registration and login.
- JWT-based authentication.
- ASP.NET Core Identity integration.
- Role-based authorization.
- Admin and Customer roles.
- User profile management.

### 📂 Category Management

- Create and update categories.
- Hierarchical category structure.
- Parent and child categories.
- Category activation and deactivation.

### 📦 Product Catalog

- Product management.
- Product images management.
- Product options such as Color and Size.
- Product variants.
- Unique SKU management.
- Product activation and deactivation.

### 📊 Inventory Management

- Inventory tracking per product variant.
- Stock-in operations.
- Inventory adjustments.
- Available and reserved quantity tracking.
- Inventory transaction history.
- Protection against invalid stock operations.

### 🛍️ Shopping Cart

- Add products to the shopping cart.
- Update item quantities.
- Remove cart items.
- Retrieve cart contents.
- Cart ownership validation.

### ⏳ Stock Reservation System

- Temporary stock reservations during checkout.
- Reservation expiration after 10 minutes.
- Automatic release of expired reservations.
- Reservation ownership validation.
- Protection against overselling.
- Concurrency-aware inventory operations.

### 🧾 Checkout & Order Management

- Checkout workflow.
- Order creation and confirmation.
- Order item snapshots.
- Shipping address snapshots.
- Order status management.
- Order cancellation.
- Order status history.
- Customer order ownership.

### 💵 Payment Management

- Cash on Delivery (COD).
- Payment status tracking.
- Payment status updates according to order processing.

### ⚙️ Background Processing

- Background reservation expiration processing.
- Automatic release of expired stock reservations.
- Safe handling of reservation lifecycle transitions.

### 📝 Auditing & Logging

- Audit logging for important operations.
- Application logging.
- Centralized exception handling.
- Error tracking and diagnostics.

---

## 💡 Key Engineering Challenges

### 1. Preventing Overselling

One of the most important challenges in an e-commerce system occurs when multiple customers attempt to purchase the last available item simultaneously.

The inventory reservation workflow is designed to maintain stock consistency and prevent the same available quantity from being allocated more than once.

### 2. Temporary Stock Reservations

Adding a product to the shopping cart does not reserve its stock.

Stock is reserved only when the customer starts checkout.

Each reservation has a limited lifetime of **10 minutes**. If it is not confirmed within that period, the reserved quantity is released.

### 3. Historical Order Data

Orders preserve snapshots of important purchase information, including:

- Product name.
- SKU.
- Variant description.
- Unit price.
- Quantity.
- Shipping address.

This ensures that historical order information remains consistent even if product details, prices, or customer addresses change later.

### 4. Separation of Business Logic

Business rules are implemented in the Business Logic Layer rather than being placed inside API controllers.

This improves maintainability, testability, and separation of responsibilities.

---

## 🗄️ Database Design

The database uses SQL Server and Entity Framework Core.

The main domain entities include:

| Domain | Entities |
|---|---|
| Identity | AppUser |
| Catalog | Category, Product, ProductImage |
| Product Options | ProductOption, ProductOptionValue |
| Variants | ProductVariant, VariantOptionValue |
| Inventory | Inventory, InventoryTransaction |
| Reservations | InventoryReservation, InventoryReservationItem |
| Shopping Cart | Cart, CartItem |
| Customer Addresses | Address |
| Orders | Order, OrderItem, OrderAddress |
| Order Tracking | OrderStatusHistory |
| Auditing | AuditLog |

The database design focuses on relational integrity, appropriate constraints, historical data preservation, and inventory consistency.

---

## 🔄 Important Business Rules

1. Adding products to the cart does not reserve inventory.
2. Stock is reserved only during checkout.
3. Reservations expire after 10 minutes if not confirmed.
4. Expired reservations release their reserved quantities.
5. The system must prevent overselling.
6. Product prices are validated again during checkout.
7. Orders preserve product and price information at purchase time.
8. Orders preserve the shipping address used during checkout.
9. Customers can access only their own carts, addresses, and orders.
10. Inventory transactions and order history preserve historical records.
11. Customers cannot assign themselves administrative roles.
12. Order status changes must follow valid business transitions.

---

## 🌐 API Structure

The API uses versioned endpoints with the following base route:

```text
/api/v1/
```

Main endpoint groups:

```text
/api/v1/auth
/api/v1/categories
/api/v1/products
/api/v1/cart
/api/v1/addresses
/api/v1/checkout
/api/v1/orders
/api/v1/admin
```

API endpoints are documented using Swagger / OpenAPI.

---

## 🧪 Testing

The project includes an automated testing structure using xUnit and Moq.

Testing focuses on:

- Business logic.
- Authentication and authorization.
- Product and category management.
- Inventory consistency.
- Stock reservation workflows.
- Reservation expiration.
- Checkout operations.
- Order status transitions.
- Customer resource ownership.
- Critical concurrency scenarios.

---

## 🚀 Getting Started

### Prerequisites

Make sure the following tools are installed:

- .NET 10 SDK
- SQL Server
- Visual Studio 2022 or a compatible IDE
- Entity Framework Core tools

### 1. Clone the Repository

```bash
git clone https://github.com/MohammedAnwarMostafa/ECommerce.git
```

### 2. Open the Solution

Open:

```text
ECommerce.slnx
```

### 3. Configure the Database

Configure the SQL Server connection string in the application's configuration.

**Important:** Do not commit database passwords, JWT signing keys, or other sensitive configuration values to the repository.

### 4. Apply Database Migrations

Use Entity Framework Core migrations to create or update the database.

### 5. Run the Application

Set `ECommerce.PL` as the startup project and run the application.

### 6. Explore the API

Open the Swagger interface to explore and test the available API endpoints.

---

## 🔮 Future Improvements

Potential extensions for future versions:

- Online payment gateway integration.
- Email notifications.
- Advanced order tracking.
- Product reviews and ratings.
- Advanced search and filtering.
- Caching.
- Advanced reporting and analytics.

---

## 👨‍💻 Author

**Mohammed Anwar**

Backend Developer | C# | ASP.NET Core | SQL Server

GitHub: [MohammedAnwarMostafa](https://github.com/MohammedAnwarMostafa)

---

## ⭐ Acknowledgment

This project represents a practical application of backend development concepts, software architecture, database design, and real-world business logic.

Built with a focus on continuous learning, problem-solving, and improving software engineering skills.
