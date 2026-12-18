# Testing report

Tester: ______________   Date: ______________   Build / commit: ______________

## 1. Automated tests (`dotnet test`)

| Area | Test class | What is verified |
|------|-----------|------------------|
| Business rules | `PricingCalculatorTests` | shipping fee below threshold, free shipping at/above, total = subtotal + shipping |
| Cart | `CartServiceTests` | add, accumulate, stock limit, invalid quantity, hidden product, totals, remove |
| Orders | `OrderServiceTests` | order + payment created, stock reduced, cart cleared, address snapshot, insufficient stock, empty cart, foreign address, cancel returns stock, customer cannot cancel others' / shipped orders, delivered marks payment paid, status cannot go backwards |
| Validation | `ValidationTests` | negative / zero price, negative stock, rating outside 1-5, empty register form, invalid email, short password, password mismatch, address required fields |
| Database | `DatabaseConstraintTests` | foreign key, unique category, CHECK price / stock / quantity / rating, unique cart item, unique order number, one review per user, restrict delete product/category, cascade delete order items |

Result of last run: ______ passed / ______ failed  (attach screenshot of Test Explorer or the GitHub Actions run)

## 2. Manual functional test cases

| ID | Scenario | Steps | Expected result | Actual | Pass/Fail |
|----|----------|-------|-----------------|--------|-----------|
| F01 | Guest can browse | Open site without login, visit Home, Shop, a product | All pages open, no login prompt | | |
| F02 | Login required to buy | As guest click the cart button on a product | Redirected to login, after login returns to the same page | | |
| F03 | Register | Fill valid data | Account created, logged in, Customer role | | |
| F04 | Register - duplicate email | Register same email twice | Error message, no second account | | |
| F05 | Login - wrong password | 6 wrong attempts | Generic error, then lockout message | | |
| F06 | Contact needs login | Guest opens Contact | Sees "Log in to send a message", form hidden | | |
| F07 | Send message | Logged-in customer sends message | Success toast, message visible in Admin > Messages | | |
| F08 | Edit profile | Change name/phone | Saved and shown on profile | | |
| F09 | Address | Add 2 addresses, set second as default, delete one | Default rules respected | | |
| F10 | Search / filter / sort | Search "run", pick category, sort price | Correct products and order | | |
| F11 | Add to cart | Add product twice | Quantity 2, header badge updates | | |
| F12 | Stock limit | Add more than stock | Error "Only N in stock" | | |
| F13 | Checkout | Select address, place order | Success page, order number, stock reduced, cart empty | | |
| F14 | Free shipping | Cart subtotal >= 150 | Shipping shows Free | | |
| F15 | Track order | Admin moves status Confirmed > Shipped | Customer tracker updates | | |
| F16 | Cancel order | Customer cancels Pending order | Status Cancelled, stock returned | | |
| F17 | Cancel shipped | Try to cancel a Shipped order | Not allowed | | |
| F18 | Delivered + payment | Admin sets Delivered | Payment becomes Paid | | |
| F19 | Review | Review a delivered product; try a not-bought product | Allowed / refused | | |
| F20 | Admin product CRUD | Create with image, edit, hide, delete | Works; product with orders cannot be deleted | | |
| F21 | Admin category delete | Delete category with products | Blocked with message | | |
| F22 | Admin reports | Choose date range | Totals match orders | | |
| F23 | Deactivate customer | Admin deactivates customer | Customer cannot log in | | |

## 3. Security test cases

| ID | Scenario | Expected | Actual | Pass/Fail |
|----|----------|----------|--------|-----------|
| S01 | Customer opens `/Admin` | Redirect to Access Denied | | |
| S02 | Guest opens `/Orders` | Redirect to Login | | |
| S03 | Customer opens another user's order URL `/Orders/Details/{id}` | 404 Not Found | | |
| S04 | POST without anti-forgery token | 400 Bad Request | | |
| S05 | Upload `.exe` renamed to `.png` / file > 2 MB | Rejected with message | | |
| S06 | Check database `AspNetUsers.PasswordHash` | Hashed, not plain text | | |
| S07 | Repository search for passwords / connection strings | None committed | | |

## 4. Validation test cases

| ID | Input | Expected |
|----|-------|----------|
| V01 | Product price `-5` | "Price must be greater than zero" |
| V02 | Cart quantity `0` | Rejected |
| V03 | Register with invalid email | Email error |
| V04 | Register with weak password | Password error |
| V05 | Empty checkout (no address) | Redirect to add address |

## 5. Concurrency test
Open the product with stock 1 in two browsers, put it in both carts, place both orders.
Expected: the first succeeds, the second shows "Only 0 unit(s) left" / "Stock changed" and stock never becomes negative.

## 6. Performance / responsiveness
Check Home, Shop and Admin pages at 375 px (phone), 768 px (tablet) and 1440 px (desktop). Note load time in browser dev tools.
