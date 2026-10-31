# Comenzile bucatariei: lista si sumar

Sunt implementate numai cele doua operatii de citire ale Persoanei 4.
Marcarea ca ridicata/no-show, salvarea comenzilor, rezervarea stocului si
tranzactiile nu fac parte din aceasta schimbare.

## Rute

- `GET /api/v1/kitchen/orders?startsAt=2026-11-02T12:00:00Z`
- `GET /api/v1/kitchen/orders/summary?startsAt=2026-11-02T12:00:00Z`

Exista si aliasurile `/api/kitchen/orders` si `/api/kitchen/orders/summary`,
conform compatibilitatii v1/legacy deja folosite pentru celelalte resurse.
`startsAt` este inceputul intervalului configurat, cu data si offset UTC.
Un alt offset care reprezinta acelasi moment identifica acelasi interval.

Lista contine metadatele intervalului si comenzile ordonate dupa PlacedAt si Id.
Pentru fiecare comanda sunt incluse Id, StudentId, statusul, momentul plasarii si
liniile cu preparat, cantitate, ingrediente si alergeni. Sunt afisate toate
statusurile, inclusiv Cancelled, astfel incat bucataria sa le poata identifica.

Sumarul grupeaza dupa MenuItemId, inclusiv cand acelasi preparat apare in intrari
sau meniuri diferite, si insumeaza cantitatile, nu numarul liniilor/comenzilor.
Exclude Cancelled si include Placed, PickedUp si NoShow: portiile din comenzile
ridicate sau nerevendicate au facut parte din pregatirea intervalului.
Cantitatile agregate sunt long. Rezultatul este ordonat dupa numele preparatului
si apoi ID. Ambele queries sunt read-only: nu rezerva locuri, portii sau stoc.

## Dependenta inca lipsa: persistenta comenzilor

La implementarea acestor queries, main nu contine inca repository-ul sau maparea
SQLite pentru Order/OrderLine. Aceasta este partea Persoanei 1, confirmata ca fiind
inca in lucru. Nu este introdus un repository in-memory temporar in productie.

`Domain/Orders/IOrderReadRepository.cs` este contractul de citire necesar:
GetByPickupWindowAsync(Guid pickupWindowId, CancellationToken) intoarce un snapshot
al comenzilor pentru acel window ID, cu Lines si PickupWindow incarcate.

Dupa integrarea persistentei, este necesara o implementare/adaptare a acestui
contract peste sursa reala a comenzilor. Ea trebuie inregistrata Scoped in DI
inainte de AddCqrsHandlers, de exemplu prin AddSqlitePersistence. Cele doua handlers
sunt apoi inregistrate automat, iar noile rute folosesc queries.
Pana atunci, rutele raspund explicit 503 ProblemDetails. O lista goala nu este
folosita pentru a ascunde lipsa sursei de date.

Cu un reader inregistrat:
- 200: interval existent, inclusiv o lista goala de comenzi/preparate;
- 400: startsAt lipsa, neparsabil sau default;
- 404: interval neconfigurat;
- 409: o comanda refera un meniu, o intrare sau un preparat indisponibil.

Detaliile preparatelor provin din meniul si catalogul existente; OrderLine nu
stocheaza in prezent nume/ingrediente/alergeni istorice. Lipsa unei referinte este
raportata explicit, nu inlocuita cu un preparat inventat.

## Testare si limite

Testele unitare folosesc fakes pentru repository-uri. Testele HTTP folosesc
WebApplicationFactory si SQLite real pentru preparate, meniuri si intervale;
numai sursa comenzilor este furnizata printr-un fake al noului contract de citire.
Aceste teste verifica queries, serializarea, DI, rutele, statusurile si lipsa
modificarilor de stoc. Nu demonstreaza persistenta SQLite a Order/OrderLine sau
compatibilitatea unei implementari viitoare a colegilor.

Testele pentru 503 ruleaza fara acest fake si confirma comportamentul real al
aplicatiei actuale. Integrarea completa pe comenzi persistate trebuie verificata
dupa finalizarea task-ului Persoanei 1.
