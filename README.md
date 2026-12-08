# ECommerce
# E-Commerce Backend API

A scalable E-Commerce Backend REST API built with **ASP.NET Core 10**, **Entity Framework Core 10**, and **SQL Server**.

The project aims to provide a structured backend system for managing an online store, including product catalog management, inventory control, shopping carts, temporary stock reservations, order processing, and customer authentication.

The main focus is on implementing real-world business rules, maintaining data consistency, handling concurrent operations, and applying clean separation of responsibilities through a three-tier architecture.

---

## Project Goals

- Build a complete E-Commerce backend system.
- Apply a structured three-tier architecture.
- Implement secure authentication and role-based authorization.
- Design a relational database using Entity Framework Core.
- Handle inventory and stock reservations safely.
- Prevent overselling during concurrent checkout operations.
- Apply business rules within the Business Logic Layer.
- Implement automated testing.
- Prepare the application for production deployment.

---

## Technology Stack

| Technology               | Purpose                      |
| ------------------------ | ---------------------------- |
| C#                       | Programming Language         |
| .NET 10                  | Application Framework        |
| ASP.NET Core Web API     | REST API Development         |
| Entity Framework Core 10 | ORM                          |
| SQL Server               | Relational Database          |
| ASP.NET Core Identity    | User Management              |
| JWT                      | Authentication               |
| AutoMapper               | Object Mapping               |
| FluentValidation         | Request Validation           |
| Serilog                  | Logging                      |
| Swagger / OpenAPI        | API Documentation            |
| xUnit                    | Unit and Integration Testing |
| Moq                      | Mocking Dependencies         |

---

## Architecture

The project follows a **Three-Tier Architecture**:

```text
ECommerce
│
├── ECommerce.PL
│   └── Presentation Layer
│
├── ECommerce.BLL
│   └── Business Logic Layer
│
├── ECommerce.DAL
│   └── Data Access Layer
│
└── ECommerce.Tests
    └── Automated Tests
```

### 1. Presentation Layer (PL)

Responsible for:

- API Controllers and HTTP endpoints.
- Authentication and Authorization.
- Request handling and response formatting.
- Middleware and exception handling.
- API documentation.

### 2. Business Logic Layer (BLL)

Responsible for:

- Business rules and workflows.
- Application services.
- DTOs and validation.
- Object mapping.
- Business exception handling.

### 3. Data Access Layer (DAL)

Responsible for:

- Entity Framework Core.
- Database entities and configurations.
- Database relationships and constraints.
- Repositories.
- Database migrations.
- Identity persistence.

### 4. Tests

Responsible for:

- Unit testing.
- Integration testing.
- Business rule verification.
- Database and concurrency testing.

---

## Core Features

The system is designed to support the following features:

### Authentication & Authorization

- Customer registration and login.
- JWT-based authentication.
- Role-based authorization.
- Admin and Customer roles.
- User profile management.

### Category Management

- Hierarchical categories.
- Parent and child categories.
- Category activation and deactivation.

### Product Catalog

- Product management.
- Product images.
- Product options such as Color and Size.
- Product variants.
- Unique SKU management.
- Product activation and deactivation.

### Inventory Management

- Stock tracking.
- Stock-in operations.
- Inventory adjustments.
- Inventory transaction history.
- Available and reserved quantity tracking.

### Shopping Cart

- Add products to cart.
- Update item quantities.
- Remove cart items.
- View current cart contents.

### Stock Reservation

- Temporary stock reservation during checkout.
- Reservation expiration after 10 minutes.
- Automatic release of expired reservations.
- Protection against overselling.

### Order Management

- Order creation and confirmation.
- Order item snapshots.
- Shipping address snapshots.
- Order status management.
- Order cancellation.
- Order history.

### Payment

- Cash on Delivery (COD) in the initial version.
- Payment status tracking.

### Background Processing

- Automatic expiration of temporary reservations.
- Background inventory reservation cleanup.

### Auditing & Logging

- Audit logs for important administrative operations.
- Application logging.
- Error tracking and diagnostics.

---

## Important Business Rules

The system is designed around several important business requirements:

1. Adding an item to the shopping cart does not reserve its stock.
2. Stock is reserved only when the customer starts checkout.
3. Reservations expire after 10 minutes if not confirmed.
4. Expired reservations release their reserved quantities.
5. The system must prevent two customers from purchasing the same available stock.
6. Product prices are revalidated during checkout.
7. Orders preserve product and price information at purchase time.
8. Orders preserve the customer's shipping address at purchase time.
9. Customers can access only their own carts, addresses, and orders.
10. Inventory transactions and order history must preserve historical records.

---

## Database Design

The database is designed using SQL Server and Entity Framework Core.

Main entities include:

- AppUser
- Category
- Product
- ProductImage
- ProductOption
- ProductOptionValue
- ProductVariant
- VariantOptionValue
- Inventory
- InventoryTransaction
- InventoryReservation
- InventoryReservationItem
- Cart
- CartItem
- Address
- Order
- OrderItem
- OrderAddress
- OrderStatusHistory
- AuditLog

---

## API Structure

All API endpoints follow the versioned base route:

```text
/api/v1/
```

Example endpoint groups:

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

API documentation is provided through Swagger / OpenAPI.

---

## Testing Strategy

The project includes a testing strategy covering:

- Business logic validation.
- Authentication and authorization.
- Product and category operations.
- Inventory consistency.
- Reservation expiration.
- Checkout workflows.
- Order state transitions.
- Customer resource ownership.
- Concurrent stock reservation scenarios.

Integration tests will use a relational database environment to verify database-specific behavior and transaction handling.

---

## Project Status

**Status: In Development**

The project is being developed incrementally, following a documented implementation plan.

Planned development phases:

- [x] Initial architecture and technology selection
- [x] Database design and domain modeling
- [x] DAL design
- [x] BLL design
- [x] PL and API contract design
- [x] Project foundation implementation
- [x] Identity & Authentication
- [x] Category Management
- [x] Product Catalog
- [x] Inventory Management
- [x] Shopping Cart
- [x] Stock Reservation
- [x] Checkout & Order Creation
- [x] Order Management
- [x] Background Services
- [x] Audit Logging
- [x] Automated Testing
- [x] Security Review
- [ ] Performance Optimization
- [ ] Deployment

---

## Getting Started

Setup and execution instructions will be added as the implementation progresses.

The final documentation will include:

- Prerequisites.
- Environment configuration.
- Database setup.
- Migration instructions.
- Application startup.
- API usage examples.
- Testing instructions.

---

## Future Improvements

Potential future enhancements include:

- Online payment gateway integration.
- Email notifications.
- Order tracking.
- Advanced product filtering.
- Caching.
- More comprehensive monitoring.
- Advanced reporting and analytics.

---

## Author

**Mohammed Anwar**

Backend Developer | ASP.NET Core | C# | SQL Server
