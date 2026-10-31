# Comenzile bucatariei: lista, sumar si statusuri

Sunt implementate cele doua queries ale bucatariei si cele doua commands pentru
marcarea unei comenzi ca ridicata sau no-show. Persistenta Order/OrderLine si
rezervarea initiala a stocului sunt responsabilitatea Persoanei 1.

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

## Marcarea unei comenzi

- `PATCH /api/v1/kitchen/orders/{id}/picked-up`
- `PATCH /api/v1/kitchen/orders/{id}/no-show`

Exista aceleasi aliasuri fara `/v1`. Cererile nu au body JSON.
Endpointurile apeleaza handlers CQRS; regulile raman in `Order.MarkPickedUp()` si
`Order.MarkNoShow(TimeProvider)`. Ceasul este injectat prin DI, nu trimis de client.

| Status initial | PickedUp | NoShow |
| --- | --- | --- |
| Placed | Permis | Permis de la EndsAt, inclusiv momentul exact |
| Cancelled | Refuzat | Refuzat |
| PickedUp | Refuzat | Refuzat |
| NoShow | Refuzat | Refuzat |

O tranzitie valida creste Version o singura data. Marcarea nu anuleaza comanda,
nu restituie portii si nu elibereaza locul rezervat. Repetarea aceleiasi cereri
pe un status final este refuzata cu 409. Nu s-a adaugat o restrictie noua privind
ora marcarii ca ridicata; este pastrata regula existenta din domeniu.

Cu un `IOrderRepository` inregistrat:
- 204, fara corp: tranzitie salvata cu succes;
- 400, string JSON: ID gol sau eroare de validare propagata de repository;
- 404, fara corp: comanda nu exista sau a disparut inainte de salvare;
- 409, string JSON: status incompatibil, no-show prea devreme sau conflict la salvare.

Exemplu, cu API pornit pe portul 5045:
```bash
curl -i -X PATCH http://localhost:5045/api/v1/kitchen/orders/ID_COMANDA/picked-up
curl -i -X PATCH http://localhost:5045/api/v1/kitchen/orders/ID_COMANDA/no-show
```
Inlocuieste ID_COMANDA cu un Guid existent. Fara persistenta conectata, raspunsul
este 503 ProblemDetails, chiar daca celelalte resurse ale API-ului functioneaza.

## Dependenta inca lipsa: persistenta comenzilor

Branch-ul curent nu contine implementarea SQLite pentru Order/OrderLine.
Ea a fost publicata separat pe `feature/order-persistence` (verificata la a6478c9),
dar nu a fost integrata aici. Nu este introdus un repository in-memory temporar
in productie.

`Domain/Orders/IOrderReadRepository.cs` este contractul de citire necesar:
GetByPickupWindowAsync(Guid pickupWindowId, CancellationToken) intoarce un snapshot
al comenzilor pentru acel window ID, cu Lines si PickupWindow incarcate.

Dupa integrarea persistentei, este necesara o implementare/adaptare a acestui
contract peste sursa reala a comenzilor. Ea trebuie inregistrata Scoped in DI
inainte de AddCqrsHandlers, de exemplu prin AddSqlitePersistence. Cele doua handlers
sunt apoi inregistrate automat, iar noile rute folosesc queries.
Pana atunci, rutele de citire raspund explicit 503 ProblemDetails. O lista goala nu este
folosita pentru a ascunde lipsa sursei de date.

Pentru queries, cu un reader inregistrat:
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

## Integrarea comenzilor de status

`Domain/Orders/IOrderRepository.cs` este identic cu interfata deja publicata de
coleg pe `feature/order-persistence` la a6478c9. Cele doua commands folosesc numai
GetByIdAsync si UpdateAsync. Rezultatul salvarii este verificat si erorile sunt
propagate; un simplu GetById reusit nu este tratat drept o salvare reusita.

Implementarea reala trebuie inregistrata Scoped inainte de AddCqrsHandlers.
Inregistrarea reader-ului pentru queries si cea a repository-ului pentru commands
sunt independente: fiecare grup de operatii raspunde cu 503 cand dependenta sa
lipseste. Inregistrarea IOrderRepository nu conecteaza automat IOrderReadRepository;
queries necesita in continuare adaptarea GetByPickupWindowAsync la
GetByPickupWindowIdAsync peste sursa reala.

Noile teste de status folosesc un fake IOrderRepository si ManualTimeProvider.
Fake-ul nu este o dovada a rollback-ului sau a concurentei SQLite. A fost facuta
separat o proba de compatibilitate intr-o copie izolata, combinata cu persistenta
colegului: 7 scenarii HTTP au trecut cu Order/OrderLine persistate si recitite din
SQLite intr-un scope nou. Acopera cele doua rute si aliasurile, no-show prea
devreme, un status final si un conflict determinist intre citire si salvare.
Stocul si rezervarile au ramas neschimbate dupa operatiile de status. Acest cod
de verificare si fisierele colegului nu sunt adaugate pe branch-ul curent.

Verificare locala: 410 teste trecute (369 existente + 41 cazuri noi), 0 esuate,
0 ignorate. Pentru cele doua handlers noi, cele 22 de cazuri unitare masoara
100% linii si ramuri (26/26 linii, 12/12 ramuri). Acest procent se refera numai
la MarkOrderPickedUpHandler si MarkOrderNoShowHandler, fara excluderi in aceste
tipuri, nu la intregul proiect.
