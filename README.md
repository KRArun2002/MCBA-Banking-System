Team Members:
1. Arunkumar Kurumbal Radhakrishnan - S4099469
2. Joann Nittika Emmanuel Suresh Anand - S4106064

GitHub repository Link:
https://github.com/rmit-wdt-s2-2025/s4099469-s4106064-a2

### Installation

1. Clone the repository
2. Update the `appsettings.json` with your configuration
3. Run database migrations (if applicable)
4. Start the API:
```bash
cd Assignment_2
dotnet run
```

The API will be available at `https://localhost:<port>` or `http://localhost:<port>`

---

# Admin Portal Web API

## Overview

This ASP.NET Core Web API provides backend services for the Admin Portal, implementing the Repository design pattern for data access. The API includes endpoints for authentication, bill pay management, and payee management.

### Key Features
- JWT-based authentication
- Bill payment blocking/unblocking functionality
- Payee management with search capabilities
- Repository pattern implementation
- RESTful API design

---

## Getting Started

## API Endpoints

### Authentication

#### `POST /api/auth/login`
Authenticates an administrator and returns a JWT token for accessing protected endpoints.

**Request:**
```json
{
  "username": "admin",
  "password": "admin"
}
```

**Success Response (200 OK):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "expiration": "2025-10-12T14:30:00Z"
}
```

**Error Response (401 Unauthorized):**
```json
{
  "message": "Invalid credentials"
}
```

**Notes:**
- Default credentials: `username = "admin"`, `password = "admin"`
- Token expires 2 hours after issuance
- Token includes claims for username and Admin role
- Include token in Authorization header: `Bearer <token>`

---

### Bill Pays Management

**Base URL:** `/api/billpays`  
**Authorization:** Required (JWT Bearer token)

#### `GET /api/billpays`
Retrieves all scheduled bill payments in the system.

**Headers:**
```
Authorization: Bearer <your-jwt-token>
```

**Success Response (200 OK):**
```json
[
  {
    "billPayID": 1,
    "accountNumber": 4100,
    "payeeID": 1,
    "payeeName": "Electric Company",
    "amount": 150.00,
    "scheduleTimeUtc": "2025-10-15T10:00:00Z",
    "period": "M",
    "isBlocked": false
  }
]
```

**Notes:**
- Returns all bill payments with associated payee information
- Includes both blocked and active bill payments
- Period values: `M` = Monthly, `Q` = Quarterly, `Y` = Yearly, `S` = One-time

---

#### `POST /api/billpays/{id}/block`
Blocks a scheduled bill payment, preventing it from being processed.

**Parameters:**
- `id` (integer, required): The BillPayID to block

**Headers:**
```
Authorization: Bearer <your-jwt-token>
```

**Success Response (204 No Content)**

**Error Response (404 Not Found):**
- Bill payment with specified ID does not exist

**Example:**
```
POST /api/billpays/5/block
```

**Notes:**
- Blocked bill payments will not be processed during scheduled runs
- Bill payment remains in the system but marked as `isBlocked = true`

---

#### `POST /api/billpays/{id}/unblock`
Unblocks a previously blocked bill payment, allowing it to be processed again.

**Parameters:**
- `id` (integer, required): The BillPayID to unblock

**Headers:**
```
Authorization: Bearer <your-jwt-token>
```

**Success Response (204 No Content)**

**Error Response (404 Not Found):**
- Bill payment with specified ID does not exist

**Example:**
```
POST /api/billpays/5/unblock
```

**Notes:**
- Unblocked bill payments will resume normal scheduled processing
- Does not modify the schedule or payment details
- Sets `isBlocked = false`

---

### Payees Management

**Base URL:** `/api/payees`  
**Authorization:** Currently not enforced

#### `GET /api/payees`
Retrieves all payees or filters payees by postcode.

**Query Parameters:**
- `postcode` (string, optional): Filter payees by postcode

**Success Response (200 OK):**
```json
[
  {
    "payeeID": 1,
    "name": "Electric Company",
    "address": "123 Power St",
    "city": "Melbourne",
    "state": "VIC",
    "postcode": "3000",
    "phone": "0312345678"
  }
]
```

**Example Requests:**
```
GET /api/payees
GET /api/payees?postcode=3000
```

---

#### `GET /api/payees/{id}`
Retrieves details of a specific payee by ID.

**Parameters:**
- `id` (integer, required): The PayeeID to retrieve

**Success Response (200 OK):**
```json
{
  "payeeID": 1,
  "name": "Electric Company",
  "address": "123 Power St",
  "city": "Melbourne",
  "state": "VIC",
  "postcode": "3000",
  "phone": "0312345678"
}
```

**Error Response (404 Not Found):**
- Payee with specified ID does not exist

**Example:**
```
GET /api/payees/1
```

---

#### `PUT /api/payees/{id}`
Updates an existing payee's information.

**Parameters:**
- `id` (integer, required): The PayeeID to update

**Request Body:**
```json
{
  "payeeID": 1,
  "name": "Electric Company Updated",
  "address": "456 New Power St",
  "city": "Melbourne",
  "state": "VIC",
  "postcode": "3001",
  "phone": "0398765432"
}
```

**Success Response (204 No Content)**

**Error Responses:**
- `400 Bad Request`: PayeeID in body does not match path parameter
- `404 Not Found`: Payee with specified ID does not exist

**Example:**
```
PUT /api/payees/1
```

**Notes:**
- All payee fields can be updated
- PayeeID in request body must match the ID in the URL
- PayeeID itself cannot be changed (immutable)

---
