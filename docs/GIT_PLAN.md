# Git workflow plan (incremental commits - required by the assignment)

The assignment forbids a single final upload. Build the project in the order below and commit after each step.
Use **GitHub Flow / simple Git Flow**: `main` (always deployable), `develop` (integration), `feature/*` branches merged by **pull request**.

```bash
git init -b main
git add .gitignore README.md && git commit -m "chore: add gitignore and README"
git checkout -b develop
```

| # | Branch | Commit message |
|---|--------|----------------|
| 1 | develop | `chore: create solution with ShoeHub.Web and ShoeHub.Tests` |
| 2 | feature/database | `feat(data): add entities and ApplicationDbContext` |
| 3 | feature/database | `feat(data): configure relationships, indexes and check constraints` |
| 4 | feature/database | `feat(data): add InitialCreate migration` |
| 5 | feature/database | `feat(data): add DbSeeder for roles, admin and sample products` |
| 6 | feature/auth | `feat(auth): configure Identity, register and login` |
| 7 | feature/auth | `feat(auth): role-based authorization and access denied page` |
| 8 | feature/profile | `feat(profile): view and edit profile, change password` |
| 9 | feature/profile | `feat(profile): manage delivery addresses` |
| 10 | feature/catalog | `feat(admin): category management` |
| 11 | feature/catalog | `feat(admin): product CRUD with image upload` |
| 12 | feature/catalog | `feat(shop): product list, search, filter, sort, paging` |
| 13 | feature/catalog | `feat(shop): product details page` |
| 14 | feature/cart | `feat(cart): add, update, remove with stock validation` |
| 15 | feature/checkout | `feat(orders): checkout with cash on delivery` |
| 16 | feature/checkout | `feat(orders): order history, tracking and cancellation` |
| 17 | feature/admin | `feat(admin): dashboard and order status management` |
| 18 | feature/admin | `feat(admin): customers, reviews moderation, messages` |
| 19 | feature/reviews | `feat(reviews): verified-purchase reviews` |
| 20 | feature/reports | `feat(reports): sales, product-wise and status reports` |
| 21 | feature/ui | `style: modern UI, dark mode, 3D hero and card effects` |
| 22 | feature/tests | `test: unit, validation and database constraint tests` |
| 23 | feature/docker | `build: add Dockerfile and docker-compose` |
| 24 | feature/cicd | `ci: add GitHub Actions build and test` |
| 25 | feature/cicd | `ci: add Docker image publish and Azure deployment` |
| 26 | develop | `docs: ER diagram, testing report and deployment guide` |

Each feature branch:
```bash
git checkout develop && git checkout -b feature/auth
# ...work...
git add -A && git commit -m "feat(auth): configure Identity, register and login"
git push -u origin feature/auth
# open a Pull Request  feature/auth -> develop   (CI must be green), then merge
```
Release: open a Pull Request `develop -> main`. The merge triggers the CD part of the pipeline (with manual approval).

Tip: every team member (if you work in a group) must have commits under their own GitHub account.
