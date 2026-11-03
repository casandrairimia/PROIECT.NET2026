# Comenzile bucatariei

Partea Persoanei 4 este conectata la persistenta SQLite din main (07d8b87).
Lista, sumarul si actualizarile de status folosesc aceleasi comenzi persistate
ca operatiile studentului. Nu este necesar un repository temporar in memorie.

## Rute

- GET /api/v1/kitchen/orders?startsAt=2026-11-03T10:00:00Z
- GET /api/v1/kitchen/orders/summary?startsAt=2026-11-03T10:00:00Z
- PATCH /api/v1/kitchen/orders/{id}/picked-up
- PATCH /api/v1/kitchen/orders/{id}/no-show

Exista aliasurile cu /api/kitchen/orders. PATCH nu necesita body JSON.
startsAt identifica inceputul unui interval configurat; include data si offsetul.

Lista contine toate statusurile, inclusiv Cancelled, si detalii de pregatire:
preparat, cantitate, ingrediente si alergeni. Comenzile sunt ordonate dupa
PlacedAt si Id. Sumarul grupeaza dupa MenuItemId si insumeaza cantitatile ca long;
exclude Cancelled si include Placed, PickedUp si NoShow. Un interval existent
fara comenzi intoarce liste goale. Citirile nu modifica stocul sau rezervarile.
Numele, ingredientele si alergenii provin din catalogul actual, nu dintr-un
snapshot istoric al preparatului.

## Statusuri

Numai Placed poate deveni PickedUp sau NoShow. NoShow este permis de la EndsAt,
inclusiv momentul exact, folosind TimeProvider injectat. Cancelled, PickedUp si
NoShow sunt statusuri finale: orice noua marcare, inclusiv repetarea, este refuzata.
O tranzitie valida creste Version o singura data. Marcarea nu restituie portii
si nu elibereaza locuri rezervate.

- 200: lista sau sumar, inclusiv rezultate goale;
- 204 fara corp: status salvat;
- 400: input invalid (de exemplu Guid.Empty sau startsAt invalid);
- 404 fara corp: comanda inexistenta sau interval neconfigurat;
- 409: status incompatibil, no-show timpuriu, referinte indisponibile ori conflict
  la salvare. Conflictul de concurenta nu suprascrie actualizarea castigatoare.

## Integrare

EfKitchenOrderReadRepository implementeaza IOrderReadRepository si incarca Lines
si PickupWindow fara tracking. Este inregistrat Scoped prin AddSqlitePersistence.
Queries folosesc acest contract, fara dependenta de DbContext in handlers.
Commands folosesc contractul actual IOrderRepository din main:
GetByIdForUpdateAsync pentru entitatea urmarita, apoi metoda de domeniu si
SaveChangesAsync. Erorile de citire si salvare sunt propagate catre mapper.

Raspunsul 503 ramane doar ca protectie daca o implementare nu este inregistrata
intr-o configuratie alternativa. Configuratia normala contine ambele repository-uri.
Initializarea schemei ramane cea din main: EnsureCreated pentru o baza noua.
Migrarea bazelor vechi este responsabilitatea task-ului de persistenta; aceasta
schimbare nu sterge baze de date si nu introduce migrari sau seed in productie.

## Verificare

481 teste trecute, 0 esuate, 0 ignorate. Testele existente cu fakes sunt pastrate
pentru validari izolate. KitchenSqliteEndpointTests verifica prin HTTP, cu SQLite
real si fara repository-uri inlocuite: filtrarea intervalului, detaliile de
pregatire, sumarul fara anulate, ambele aliasuri, persistarea statusurilor,
statusuri finale si refuzul no-show-ului cu un tick inainte de sfarsit.
Starea este recitita dintr-un scope nou, inclusiv stocul si locurile rezervate.
KitchenStatusPersistenceTests verifica doua contexte concurente si confirma ca
actualizarea castigatoare ramane salvata, iar handler-ul pierzator primeste Conflict.

Rulare:
```bash
dotnet test CampusCanteen/CampusCanteen.sln
```
