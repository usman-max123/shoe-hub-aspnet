# Command cheat-sheet

## .NET / EF Core
```bash
dotnet restore ShoeHub.sln
dotnet build ShoeHub.sln -c Release
dotnet test ShoeHub.sln
dotnet run --project src/ShoeHub.Web

dotnet tool restore                                   # installs dotnet-ef from .config/dotnet-tools.json
dotnet ef migrations add <Name> --project src/ShoeHub.Web --output-dir Migrations
dotnet ef database update --project src/ShoeHub.Web   # apply to the configured database
dotnet ef migrations list --project src/ShoeHub.Web
dotnet ef migrations remove --project src/ShoeHub.Web # undo last (not yet applied) migration
dotnet ef migrations script --idempotent --project src/ShoeHub.Web -o migrations.sql
```
Visual Studio Package Manager Console: `Add-Migration <Name>` · `Update-Database` · `Script-Migration -Idempotent`

## User secrets (local passwords, never committed)
```bash
cd src/ShoeHub.Web
dotnet user-secrets set "SeedAdmin:Password" "<YourAdminPassword>"
dotnet user-secrets list
```

## Docker
```bash
docker compose up --build -d      # start everything
docker compose ps
docker compose logs -f web
docker compose exec db /opt/mssql-tools18/bin/sqlcmd -C -S localhost -U sa -P "<SA password>" -Q "SELECT name FROM sys.databases"
docker compose restart web
docker compose down               # stop
docker compose down -v            # stop + delete database and uploads

docker build -t shoehub:local .
docker images
docker run --rm -p 8080:8080 shoehub:local
docker system prune -f            # clean unused data
```
Manual push to GitHub Container Registry (the pipeline does this automatically):
```bash
echo <GITHUB_PAT_with_write:packages> | docker login ghcr.io -u <github-user> --password-stdin
docker tag shoehub:local ghcr.io/<owner>/<repo>:manual
docker push ghcr.io/<owner>/<repo>:manual
```

## Git
```bash
git status
git checkout develop && git pull
git checkout -b feature/<name>
git add -A && git commit -m "feat(<area>): <message>"
git push -u origin feature/<name>        # then open a Pull Request on GitHub
git log --oneline --graph --decorate -15
```

## Azure CLI (see docs/DEPLOYMENT.md for the full script)
```bash
az login
az group create -n rg-shoehub -l southeastasia
az webapp log tail -g rg-shoehub -n <app>
az webapp restart  -g rg-shoehub -n <app>
az webapp config appsettings list -g rg-shoehub -n <app>
az sql db restore -g rg-shoehub -s <sqlserver> -n ShoeHubDb --dest-name ShoeHubDb-restored --time "<UTC time>"
az group delete -n rg-shoehub --yes      # delete everything when finished
```

## GitHub Actions
* Actions tab > **CI-CD** > pick a run > *Review deployments* > **Approve** to release to production.
* Re-run failed jobs with *Re-run jobs*. Download `test-results` and `migration-script` from the run's **Artifacts**.
