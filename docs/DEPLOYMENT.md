# Deployment guide: Docker -> GitHub Actions -> Azure

Follow the parts in order. Replace the placeholders `<...>`.

---
## Part A - Run with Docker locally

```bash
# 1. Make sure the migration exists (see README section 5.1) and is committed.
# 2. Create your secrets file
cp .env.example .env            # Windows PowerShell: Copy-Item .env.example .env
#    edit .env  ->  MSSQL_SA_PASSWORD must be strong (8+ chars, upper, lower, digit, symbol)

# 3. Build and start (web + SQL Server)
docker compose up --build -d

# 4. Check
docker compose ps               # both services should be "running" / db "healthy"
curl http://localhost:8080/health
docker compose logs -f web      # application logs

# 5. Open  http://localhost:8080   (admin: admin@shoehub.com / SEED_ADMIN_PASSWORD from .env)

# Stop (keeps data)           docker compose down
# Stop and DELETE all data    docker compose down -v
```
Apple-silicon Mac: add `platform: linux/amd64` under the `db:` service (SQL Server image is x64 only).

Build / run only the web image (needs an external SQL Server):
```bash
docker build -t shoehub:local .
docker run -p 8080:8080 \
  -e ConnectionStrings__DefaultConnection="Server=host.docker.internal,1433;Database=ShoeHubDb;User Id=sa;Password=<pwd>;TrustServerCertificate=True" \
  -e Database__AutoMigrate=true -e SeedAdmin__Password="<YourAdminPassword>" shoehub:local
```

---
## Part B - Put the project on GitHub

```bash
git remote add origin https://github.com/<your-user>/<repo>.git
git push -u origin main
git push -u origin develop
```
Use the incremental commit plan in `docs/GIT_PLAN.md`.

In GitHub: **Settings > Branches > Add rule** for `main`: *Require a pull request* and *Require status checks to pass (build-test)*.

---
## Part C - Create the Azure resources (Azure CLI)

Install Azure CLI, then:
```bash
az login
az account set --subscription "<subscription-id-or-name>"

# names must be globally unique and lowercase
RG=rg-shoehub
LOC=southeastasia                 # choose a region near you / allowed by your subscription
SQL=shoehub-sql-<unique>
DB=ShoeHubDb
APP=shoehub-<unique>
SQLADMIN=shoehubadmin
SQLPASS='<StrongPassword#123>'

# 1. Resource group
az group create -n $RG -l $LOC

# 2. Azure SQL server + database + firewall rule for Azure services
az sql server create -g $RG -n $SQL -l $LOC -u $SQLADMIN -p "$SQLPASS"
az sql db create -g $RG -s $SQL -n $DB --service-objective Basic
az sql server firewall-rule create -g $RG -s $SQL -n AllowAzureServices \
   --start-ip-address 0.0.0.0 --end-ip-address 0.0.0.0

# 3. App Service plan (Linux) + Web App for containers (sample image first, pipeline replaces it)
az appservice plan create -g $RG -n plan-shoehub --is-linux --sku B1
az webapp create -g $RG -p plan-shoehub -n $APP \
   --deployment-container-image-name mcr.microsoft.com/dotnet/samples:aspnetapp
az webapp update -g $RG -n $APP --https-only true

# 4. Secure configuration (NOT in source code)
CONN="Server=tcp:$SQL.database.windows.net,1433;Initial Catalog=$DB;User ID=$SQLADMIN;Password=$SQLPASS;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
az webapp config connection-string set -g $RG -n $APP -t SQLAzure --settings DefaultConnection="$CONN"
az webapp config appsettings set -g $RG -n $APP --settings \
   WEBSITES_PORT=8080 \
   ASPNETCORE_ENVIRONMENT=Production \
   Database__AutoMigrate=false \
   SeedAdmin__Email=admin@shoehub.com \
   SeedAdmin__Password='<AdminPassword#123>' \
   Storage__UploadsPath=/home/uploads \
   Storage__KeysPath=/home/keys \
   WEBSITES_ENABLE_APP_SERVICE_STORAGE=true

# 5. Logging
az webapp log config -g $RG -n $APP --docker-container-logging filesystem
```
View logs any time: `az webapp log tail -g $RG -n $APP`

> Cost tip: B1 + Basic SQL are cheap but not free. When finished: `az group delete -n $RG --yes` removes everything.

---
## Part D - Allow GitHub to deploy to Azure

```bash
SUB=$(az account show --query id -o tsv)
az ad sp create-for-rbac --name shoehub-github --role contributor \
   --scopes /subscriptions/$SUB/resourceGroups/$RG --json-auth
```
Copy the **whole JSON output**. (If your student tenant blocks this command, ask your instructor, or use the *publish profile* alternative in section F.)

In GitHub: **Settings > Secrets and variables > Actions**

**Secrets**
| Name | Value |
|------|-------|
| `AZURE_CREDENTIALS` | the JSON printed above |
| `AZURE_SQL_CONNECTION_STRING` | the `$CONN` value (admin connection string, used only to apply migrations) |

**Variables**
| Name | Value |
|------|-------|
| `AZURE_WEBAPP_NAME` | `$APP` |
| `AZURE_RESOURCE_GROUP` | `$RG` |
| `AZURE_SQL_SERVER` | `$SQL` (name only, without .database.windows.net) |
| `AZURE_SQL_DB` | `$DB` |
| `ENABLE_DB_COPY_BACKUP` | `true` to also copy the DB before each deploy (optional, costs money) |

**Approval gate:** *Settings > Environments > New environment* named `production` > tick **Required reviewers** and add yourself.

---
## Part E - What happens on every push

1. Push / pull request -> **build-test** job: restore, build, run tests, create `migrations.sql`.
2. Push to `main` -> **docker** job builds the image and pushes `ghcr.io/<owner>/<repo>:<sha>` and `:latest`.
3. **deploy** job waits for **manual approval** (Actions tab > Review deployments > Approve).
4. After approval: restore-point recorded (Azure SQL point-in-time restore keeps 7 days) -> temporary firewall rule -> migrations applied -> container deployed -> firewall rule removed -> `/health` smoke test.

**First run only:** after the first image is pushed, make the package public so App Service can pull it:
GitHub profile > *Packages* > your package > *Package settings* > *Change visibility* > **Public**
(the image contains no secrets; all secrets are App Service settings).
Private alternative:
```bash
az webapp config container set -g $RG -n $APP \
  --container-image-name ghcr.io/<owner>/<repo>:latest \
  --container-registry-url https://ghcr.io \
  --container-registry-user <github-user> --container-registry-password <PAT-with-read:packages>
```

Open `https://$APP.azurewebsites.net`, log in with the admin account and check `/health`.

### Restore the database after a bad release
```bash
az sql db restore -g $RG -s $SQL -n $DB --dest-name ${DB}-restored --time "<UTC time from the job summary>"
```
Then point the connection string to the restored database (or copy data back).

---
## Part F - Troubleshooting

| Symptom | Fix |
|---------|-----|
| `dotnet ef` says "No migrations" / app shows table errors | Run section 5.1 of the README and commit `Migrations/` |
| Docker web container restarts | `docker compose logs web` - usually a wrong SA password in `.env` |
| Pipeline: `azure/login` fails | `AZURE_CREDENTIALS` must be the full JSON; service principal needs Contributor on the resource group |
| Pipeline: SQL step cannot connect | Firewall rule step failed; check `AZURE_SQL_SERVER` is the name only |
| Azure site shows "Application Error" | `az webapp log tail ...`; confirm `WEBSITES_PORT=8080` and the connection string exist |
| Image pull fails (401) | Make the GHCR package public or use the private registry command above |
| Uploaded images disappear on Azure | Confirm `Storage__UploadsPath=/home/uploads` and `WEBSITES_ENABLE_APP_SERVICE_STORAGE=true`; if the folder is not writable remove the `USER $APP_UID` line in the Dockerfile |
| Alternative to service principal | Download the Web App *publish profile* (Portal > Web App > Get publish profile), store as secret `AZURE_WEBAPP_PUBLISH_PROFILE`, and in the workflow replace `azure/login` + keep `azure/webapps-deploy` with `publish-profile: ${{ secrets.AZURE_WEBAPP_PUBLISH_PROFILE }}` |
