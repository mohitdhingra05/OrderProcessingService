\# Order Processing Service



A production-quality backend microservice for e-commerce order management, built with .NET 8, MongoDB, Redis, and RabbitMQ.



\## Quick Start



```bash

git clone <repo-url>

cd OrderProcessingService

docker-compose up --build

```



API available at \*\*http://localhost:8080\*\* with Swagger UI at root.



| Service       | URL / Port                          |

|---------------|-------------------------------------|

| API + Swagger | http://localhost:8080               |

| MongoDB       | localhost:27017                     |

| Redis         | localhost:6379                      |

| RabbitMQ UI   | http://localhost:15672 (guest/guest)|



\## Architecture

src/OrderProcessingService/

├── Controllers/        # HTTP layer

├── Domain/

│   ├── Models/         # Order, Product, state machine

│   └── Events/         # OrderCreatedEvent

├── Application/

│   ├── Common/         # Result<T> pattern

│   ├── DTOs/           # Request/Response records

│   └── Services/       # Business logic

└── Infrastructure/

├── Persistence/    # MongoDB repositories

├── Caching/        # Redis cache service

├── Messaging/      # RabbitMQ publisher

└── Seeding/        # Database seeder

## API Endpoints



| Method  | Endpoint                  | Description             |

|---------|---------------------------|-------------------------|

| POST    | /api/orders               | Create a new order      |

| GET     | /api/orders/{id}          | Get order by ID         |

| PATCH   | /api/orders/{id}/status   | Update order status     |

| GET     | /api/products             | List all products       |

| GET     | /api/products/{id}        | Get product by ID       |



\## Order Status Lifecycle

Pending → Confirmed → Processing → Shipped → Delivered

↓           ↓           ↓

Cancelled  Cancelled  Cancelled

## Running Tests



```bash

cd tests/OrderProcessingService.Tests

dotnet test

```



\## Environment Variables



| Variable                    | Default                     |

|-----------------------------|-----------------------------|

| MongoDB\_\_ConnectionString   | mongodb://localhost:27017   |

| MongoDB\_\_DatabaseName       | OrderProcessingDb           |

| ConnectionStrings\_\_Redis    | localhost:6379              |

| RabbitMQ\_\_Host              | localhost                   |

| RabbitMQ\_\_Port              | 5672                        |

| RabbitMQ\_\_Username          | guest                       |

| RabbitMQ\_\_Password          | guest                       |





