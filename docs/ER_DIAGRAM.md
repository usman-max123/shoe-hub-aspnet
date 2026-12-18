# Database design (ER diagram)

```mermaid
erDiagram
    AspNetUsers ||--o| CustomerProfiles : "has 1"
    AspNetUsers ||--o{ Addresses : "has many"
    AspNetUsers ||--o| Carts : "has 1"
    AspNetUsers ||--o{ Orders : "places"
    AspNetUsers ||--o{ Reviews : "writes"
    AspNetUsers ||--o{ ContactMessages : "sends"
    AspNetUsers }o--o{ AspNetRoles : "AspNetUserRoles"
    Categories ||--o{ Products : "contains"
    Products ||--o{ CartItems : "added as"
    Products ||--o{ OrderItems : "sold as"
    Products ||--o{ Reviews : "receives"
    Carts ||--o{ CartItems : "contains"
    Orders ||--|{ OrderItems : "contains"
    Orders ||--|| Payments : "paid by"

    AspNetUsers { string Id PK
        string Email UK
        string PasswordHash
        datetime CreatedAt
        bool IsActive }
    CustomerProfiles { int Id PK
        string UserId FK_UK
        string FullName
        string PhoneNumber
        string AlternatePhone
        string Gender
        date DateOfBirth }
    Addresses { int Id PK
        string UserId FK
        string Label
        string RecipientName
        string PhoneNumber
        string Line1
        string City
        string PostalCode
        bool IsDefault }
    Categories { int Id PK
        string Name UK
        string Description }
    Products { int Id PK
        int CategoryId FK
        string Name
        decimal Price "CHECK > 0"
        int StockQuantity "CHECK >= 0, concurrency token"
        string ImagePath
        bool IsAvailable
        datetime CreatedAt }
    Carts { int Id PK
        string UserId FK_UK }
    CartItems { int Id PK
        int CartId FK
        int ProductId FK
        int Quantity "CHECK > 0, UK(CartId,ProductId)" }
    Orders { int Id PK
        string OrderNumber UK
        string UserId FK
        string Status
        decimal SubTotal
        decimal ShippingFee
        decimal TotalAmount
        string ShippingRecipient
        string ShippingAddress
        datetime CreatedAt }
    OrderItems { int Id PK
        int OrderId FK
        int ProductId FK
        string ProductName "snapshot"
        decimal UnitPrice "snapshot"
        int Quantity "CHECK > 0" }
    Payments { int Id PK
        int OrderId FK_UK
        string Method
        string Status
        decimal Amount
        datetime PaidAt }
    Reviews { int Id PK
        int ProductId FK
        string UserId FK
        int Rating "CHECK 1..5, UK(ProductId,UserId)"
        string Comment
        bool IsHidden }
    ContactMessages { int Id PK
        string UserId FK
        string Subject
        string Message
        bool IsRead }
```

## Design decisions (be ready to explain these)

* **Normalization (3NF):** customer data is split into `AspNetUsers` (login), `CustomerProfiles` (personal data) and `Addresses` (many per user). Categories are a table, not text repeated on products.
* **Snapshots on purpose:** `OrderItems.ProductName/UnitPrice` and `Orders.ShippingAddress` copy values at purchase time, so changing a product price or address later never rewrites order history.
* **Delete rules:** Category → Product = *Restrict*; Product → OrderItem = *Restrict* (hide the product instead); Order → Items/Payment = *Cascade*; User → Orders = *Restrict* (sales history is kept).
* **Constraints in the database:** unique `OrderNumber`, unique `(CartId,ProductId)`, unique `(ProductId,UserId)` review, CHECK constraints on price, stock, quantity and rating.
* **Concurrency:** `Product.StockQuantity` is a concurrency token - two customers cannot both buy the last pair.
