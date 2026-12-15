# SportMatch paleidimas Azure

Visa svetainė (backend + frontend) veikia kaip viena Azure App Service programa:
backend'as rodo subuildintą frontend'ą iš `wwwroot`, API pasiekiamas per `/api/...`.
Duomenų bazė – SQLite failas `/home/data/app.db`, kuris išlieka po perkrovimų ir naujų deploy'ų.

## Ko reikia kompiuteryje

- Node.js ir .NET 9 SDK (tie patys, kaip kuriant)
- Azure CLI: `winget install -e --id Microsoft.AzureCLI` (po įdiegimo atidaryti naują terminalą)

## Vienkartinis paruošimas

PowerShell'e, repo šaknyje. `$app` – unikalus vardas, iš jo bus adresas `https://<vardas>.azurewebsites.net`.

```powershell
az login

$app = "sportmatch-lt"   # jei užimtas, pakeisti
az group create --name sportmatch-rg --location swedencentral
az appservice plan create --name sportmatch-plan --resource-group sportmatch-rg --sku F1 --is-linux
az webapp create --name $app --resource-group sportmatch-rg --plan sportmatch-plan --runtime "DOTNETCORE:9.0"

# atsitiktinis JWT raktas (64 simboliai)
$bytes = New-Object byte[] 48
[Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($bytes)
$jwtKey = [Convert]::ToBase64String($bytes)

az webapp config appsettings set --name $app --resource-group sportmatch-rg --settings `
  "Jwt__Key=$jwtKey" `
  "Jwt__Issuer=SportMatch.API" `
  "ConnectionStrings__DefaultConnection=Data Source=/home/data/app.db" `
  "Database__JournalMode=DELETE"

az webapp config set --name $app --resource-group sportmatch-rg --startup-file "dotnet SportMatch.API.dll"
az webapp update --name $app --resource-group sportmatch-rg --https-only true
```

Pastabos:
- Jei `az group create` meta klaidą apie neleidžiamą regioną (Azure for Students tai riboja),
  klaidos tekste bus leidžiamų regionų sąrašas – pasirinkti vieną iš jų, pvz. `northeurope`.
- `F1` planas nemokamas (60 CPU min. per dieną, užmiega be lankytojų, pirmas atidarymas lėtesnis).
  Jei reikia greitesnio: `az appservice plan update --name sportmatch-plan --resource-group sportmatch-rg --sku B1`
  (~13 $/mėn. iš studentų kreditų).

## Įkėlimas (kiekvieną kartą, kai norisi naujos versijos)

```powershell
.\deploy.ps1 -App sportmatch-lt
```

Skriptas subuildina frontend'ą, įdeda jį į `SportMatch.API/wwwroot`, sukuria `dotnet publish` ir įkelia į Azure.

## Jei kažkas neveikia

- Logai realiu laiku: `az webapp log tail --name sportmatch-lt --resource-group sportmatch-rg`
- Ar API gyvas: `https://<vardas>.azurewebsites.net/health/live`, ar pasiekia DB: `/health/ready`
- 500 klaida visur – greičiausiai nenustatytas `Jwt__Key` (žr. aukščiau).
