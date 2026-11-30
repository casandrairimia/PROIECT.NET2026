# CampusCanteen pe .NET 11

API-ul, proiectul xUnit și generatorul DemandSeed folosesc `net11.0`. Verificările din 27 noiembrie 2026 au folosit SDK 11.0.100 și runtime 11.0.0. Din rădăcina proiectului, `dotnet --version` trebuie să indice SDK-ul ales de `global.json`, care acceptă patch-uri stabile din seria 11.0.1xx. [SDK pentru Windows, Linux și macOS](https://dotnet.microsoft.com/en-us/download/dotnet/11.0)

## Ce se schimbă pentru proiect

| Componentă | Configurația pe .NET 10 | Configurația pe .NET 11 și efectul în proiect |
| --- | --- | --- |
| Build și suport | `net10.0`, SDK ales de stație, .NET 10 LTS | `net11.0`, SDK comun în dezvoltare și CI, .NET 11 STS. Ambele versiuni ajung la sfârșitul suportului pe 14 noiembrie 2028. [Politica Microsoft](https://dotnet.microsoft.com/en-us/platform/support/policy) |
| API HTTP | JWT Bearer și OpenAPI 10.0.12. `AddOpenApi()` genera implicit OpenAPI 3.1. | Pachete 11.0.0. În Development, `GET /openapi/v1.json` a returnat versiunea 3.2.0 și 51 de căi. Rutele de comenzi își descriu operațiile cu `WithName` și `WithSummary`. [Schimbarea versiunii OpenAPI](https://learn.microsoft.com/en-us/aspnet/core/breaking-changes/11/openapi-version-default-3-2) |
| Persistență | EF Core SQLite și Design 10.0.12. Lista de alergeni a profilului era configurată cu `Property`. | EF Core 11.0.0 folosește explicit `PrimitiveCollection(p => p.Allergens)`. Coloana JSON și valoarea implicită SQL `'[]'` corespund modelului existent. Testul verifică și `HasPendingModelChanges()`. [Modificări EF Core 11](https://learn.microsoft.com/en-us/ef/core/what-is-new/ef-core-11.0/breaking-changes) |
| Teste | MVC Testing 10.0.12, Test SDK 17.14.1, adaptor xUnit 3.1.4, Coverlet 6.0.4 | MVC Testing 11.0.0, Test SDK 18.12.0, adaptor 4.0.1 și Coverlet 10.1.1. Testul pentru ordinea comenzilor folosește `ExecuteSqlAsync` cu parametri pentru a citi și vechiul format al datei. |
| Forecast | ML.NET TimeSeries și MKL Redist 6.0.0. Algoritmul depinde de arhitectura procesului. | Aceleași pachete 6.0.0 rulează în aplicația migrată. Pe x64, SSA antrenează modelul ML.NET cu MKL. Pe ARM64, codul existent estimează media ultimelor 35 de observații și intervalul asociat. Contractul HTTP folosește `model=ssa` pe ambele arhitecturi. [ML.NET TimeSeries](https://www.nuget.org/packages/Microsoft.ML.TimeSeries/6.0.0) |

## Verificarea bazei populate

Am creat o copie consistentă a bazei de dezvoltare prin API-ul SQLite de backup, cu sursa deschisă doar pentru citire. Copia avea zece migrări EF Core 10.0.12, 80 de produse, patru comenzi și 10.890 de observații sintetice. După pornirea API-ului cu EF Core 11, exportul SQL complet a avut același SHA-256. `PRAGMA integrity_check` a returnat `ok`, iar `PRAGMA foreign_key_check` a returnat zero rânduri.

Pe aceeași copie, DemandSeed a generat 2.715 observații pentru fiecare dintre scenariile `realistic`, `noise`, `trend` și `shock`, acoperind 181 de zile de funcționare. Numărul de rânduri din tabelele operaționale a rămas identic după generare.

Pentru cazul cu migrări restante, `PersistenceMigrationTests` pornește de la un meniu cu stoc inițial 7 și stoc disponibil 4, pe schema primei migrări. Apelează inițializarea de două ori, verifică identificatorii meniului și poziției, stocurile și întregul istoric de migrări. Pentru baze mai vechi create cu `EnsureCreated`, proiectul are o procedură distinctă. [Procedura SQLite](database-migrations.md)

## Forecast pe mediile verificate

| Mediu | Verificare executată | Rezultat |
| --- | --- | --- |
| Windows ARM64 nativ | Build Release al soluției și întreaga suită backend, inclusiv migrarea, JWT și forecastul | 714 teste trecute, zero omise. Build cu zero avertismente. |
| Windows x64 emulat pe ARM64 | Host de test x64, filtrul `FullyQualifiedName~Forecast`, inclusiv antrenare SSA și cererea HTTP cu rolul bucătăriei | 22 de teste trecute, zero omise. Bibliotecile native MKL au fost exercitate. |
| Ubuntu 24.04 ARM64, WSL 2 | DemandSeed pe o bază temporară, pornirea API-ului Linux și cererea autentificată de mai jos | HTTP 200, cinci predicții finite, fiecare în intervalul returnat. |
| Ubuntu 24.04 x64 | Suita backend în matricea GitHub Actions. Pachetul Ubuntu `libomp-18-dev` furnizează `libiomp5.so`, cerut de MKL. | Rezultatul pe runner se obține la prima rulare CI. [Fișierele pachetului Ubuntu](https://packages.ubuntu.com/noble/amd64/libomp-18-dev/filelist) |

Cu un token `KitchenStaff` și minimum 60 de zile de istoric pentru scenariul ales, cererea care exercită explicit modelul este

```http
GET /api/v1/menu/forecast?source=synthetic&scenario=realistic&model=ssa&days=5
Authorization: Bearer <token>
```

Testul de integrare fixează data și verifică `selectedModel`, numărul de predicții, valorile finite și limitele intervalelor. Valorile numerice pot diferi între implementarea gestionată pe ARM64 și SSA pe x64.

## Reproducere și CI

Din rădăcina depozitului, comenzile pentru backend sunt

```sh
dotnet restore CampusCanteen/CampusCanteen.sln
dotnet build CampusCanteen/CampusCanteen.sln -c Release --no-restore
dotnet test CampusCanteen/CampusCanteen.Api.Tests -c Release --no-build
dotnet test CampusCanteen/CampusCanteen.Api.Tests -c Release --no-build --filter "FullyQualifiedName~Forecast|FullyQualifiedName~PersistenceMigrationTests"
```

Workflow-ul compilează toate cele trei proiecte și execută suita backend pe Windows și Ubuntu, fiecare pe x64 și ARM64. Jobul frontend folosește Node.js 24 pe Ubuntu, instalează dependențele cu `npm ci` din `CampusCanteen/CampusCanteen.Web` și execută `npm run build` pentru TypeScript și Vite. Workflow-ul rulează la push, la pull request și la declanșare manuală. [Configurația GitHub Actions](../../.github/workflows/ci.yml)

Local, instalarea curată din lockfile și buildul de producție au trecut pe Windows cu Node.js 26.13.0 și Vite 6.4.6. Colectorul Coverlet a generat un raport Cobertura pentru cele două teste din `ResultValidationTests`.
