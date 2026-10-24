---
name: cqrs
description: >-
  Creeaza sau refactorizeaza CRUD in CampusCanteen cu commands, queries si handlers
  prin DI. Foloseste pentru CQRS si mutarea logicii din endpointuri in handlers.
---

# CQRS pentru CampusCanteen

## Scop si limite

Separa operatiile care modifica datele de cele care citesc datele, pastrand codul
clar si potrivit pentru un proiect de facultate. CQRS nu cere baze de date separate,
event sourcing sau infrastructura de mesagerie.

- Create, Update si Delete sunt commands; GetById si GetAll sunt queries.
- Scrie handlers expliciti, prin interfete mici si DI. Nu adauga MediatR sau alta
  biblioteca de mediator, reflection, auto-discovery ori un framework CRUD generic.
- Aplica skill-ul numai resurselor si operatiilor cerute. Nu crea automat API-uri
  pentru Order doar pentru ca exista clasele de domeniu.
- Nu implementa aici migrarea EF Core, raportul de coverage sau celelalte skill-uri.
- Daca solicitarea este doar redactarea skill-ului, modifica numai documentatia
  skill-ului si jurnalul aferent; nu refactoriza aplicatia.
- Nu face commit, push sau pull request fara o cerere explicita.

## Inainte de generare

Citeste instructiunile repository-ului, fisierul proiectului, endpointurile,
request/response-urile, entitatile, interfetele repository-urilor, inregistrarile
DI si testele existente pentru operatiile vizate.

In acest proiect, aplicatia este in `CampusCanteen/CampusCanteen.Api/`, iar testele
in `CampusCanteen/CampusCanteen.Api.Tests/`. Verifica structura reala inainte de editare.

Pentru fiecare operatie ceruta, identifica ruta, request-ul, raspunsul de succes
si raspunsurile de eroare: status, corp, mesaje, erori pe campuri si Location.
Acestea definesc contractul de pastrat in refactorizare, inclusiv cazurile limita.

Prioritatea este cererea explicita a utilizatorului. Daca nu cere schimbarea
contractului HTTP, pastreaza-l integral; introducerea CQRS nu autorizeaza
normalizarea statusurilor sau a corpurilor de eroare. Exemplele de mai jos descriu
contracte concrete, nu reguli HTTP universale.

Pastreaza regulile de domeniu si numele proprietatilor JSON. De exemplu, `Title`
din Create/GetMenuItem si `Name` din UpdateMenuItem nu se redenumesc automat.
Daca solicitarea ramane contradictorie dupa aceasta ordine de prioritate,
semnaleaza conflictul inainte sa schimbi comportamentul public.

## Structura si conventii

Un folder pentru fiecare use case, sub `Features/<Resursa>/<UseCase>/`:

```text
CampusCanteen/CampusCanteen.Api/
  Common/
    Cqrs/
      ICommandHandler.cs
      IQueryHandler.cs
    Results/
      Result.cs
      Error.cs
      ErrorType.cs
    Http/
      ResultHttpMapper.cs
  Features/
    MenuItems/
      MenuItemEndpoints.cs
      CreateMenuItem/
        CreateMenuItemRequest.cs
        CreateMenuItemCommand.cs
        CreateMenuItemHandler.cs
        CreateMenuItemResponse.cs
        CreateMenuItemEndpoint.cs
      GetMenuItemById/
        GetMenuItemByIdRequest.cs
        GetMenuItemByIdQuery.cs
        GetMenuItemByIdHandler.cs
        GetMenuItemByIdResponse.cs
        GetMenuItemByIdEndpoint.cs
    DailyMenus/
      DailyMenuEndpoints.cs
      ...
```

- Aplica acelasi model pentru Update, Delete si GetAll; pastreaza numele existente
  `GetMenuItems` si `GetDailyMenus` pentru liste.
- Commands: `CreateMenuItemCommand`, `UpdateDailyMenuCommand`, `DeleteMenuItemCommand`.
  Queries: `GetMenuItemByIdQuery`, `GetDailyMenusQuery`.
- Request, response, command si query sunt `sealed record`. Un record fara date,
  precum `GetMenuItemsRequest`, poate fi fara parametri; nu inventa filtre.
- Tipuri, metode, proprietati si parametri de record positional: PascalCase.
  Parametri obisnuiti si variabile locale: camelCase. Campuri private: `_camelCase`.
- Un fisier per tip; namespace-ul urmeaza folderele. Pastreaza versiunea .NET existenta.
- Record-urile nu fac automat colectiile imutabile: nu expune `List<T>` modificabile.
  Cand colectiile trec o limita de responsabilitate, foloseste copii protejate prin
  `IReadOnlyList<T>`; nu transmite mai departe colectii de entitati mutabile.
- Un slice nu importa alt slice si nu apeleaza handlerul lui. Tipurile realmente
  comune merg in `Common/`; politicile de business comune raman in `Domain/`.
  Fiecare query are propriile DTO-uri de raspuns, inclusiv pentru elementele listei.

## Contractele handlerelor

Defineste o singura data cele doua interfete in `Common/Cqrs/`:

```csharp
public interface ICommandHandler<TCommand, TResult>
{
    TResult Handle(TCommand command, CancellationToken cancellationToken = default);
}

public interface IQueryHandler<TQuery, TResult>
{
    TResult Handle(TQuery query, CancellationToken cancellationToken = default);
}
```

`TResult` este `Result<TResponse>` pentru operatii cu date si `Result<bool>` pentru
succes fara corp; pentru acesta, succesul se reprezinta prin `Success(true)`.

- Un handler rezolva un singur use case si depinde de interfetele repository-urilor,
  niciodata de clasele in-memory, `DbContext`, ASP.NET, `HttpContext` sau `IResult`.
- Interfetele repository-urilor existente sunt sincrone: pastreaza-le si foloseste
  `Handle` sincron. Nu introduce `Task.Run`, `.Result`, `.Wait()` sau async fictiv.
  Daca proiectul are deja contracte repository asincrone, adapteaza ambele interfete
  consecvent la `Task<TResult> HandleAsync(...)`, cu `await` si propagarea tokenului.
- Primeste `CancellationToken` din endpoint. Pentru apelurile sincrone verifica-l
  la inceput; pentru cele asincrone transmite-l mai departe. Nu transforma anularea
  cererii intr-o eroare de validare.
- Injecteaza `TimeProvider` daca use case-ul are reguli temporale; nu folosi
  `DateTime.Now`, `DateTime.UtcNow` sau ceasul static in logica de business.

## Rezultate si validare

Defineste sau reutilizeaza un singur contract, independent de ASP.NET, in
`Common/Results/`. Nu crea variante diferite de Result in fiecare slice.

- `ErrorType`: `Validation`, `NotFound`, `Conflict`.
- `Error`: record cu `Type`, `Code` si `Message`; coduri stabile, precum
  `MenuItem.NotFound`. Este un tip intern aplicatiei, nu un corp HTTP obligatoriu.
  Nu expune stack traces sau detalii interne. Daca un contract existent returneaza
  erori pe campuri, pastreaza si acele date in rezultatul handlerului, prin tipuri
  .NET independente de ASP.NET; nu le reduce la un singur mesaj.
- `Result<T>`: clasa sealed cu `IsSuccess`, `Value`, `Error`. Constructori privati si fabrici
  `Success(value)`, `Validation(code, message)`, `NotFound(code, message)` si
  `Conflict(code, message)`. Succesul nu are eroare; esecul are eroare si nu are
  valoare utilizabila. Nu permite rezultate simultan de succes si esec.

Handlerul verifica formatul/inputul necesar apelului si existenta resurselor
referentiate prin repository-uri. Entitatile si politicile de domeniu pastreaza
invariantele: pret pozitiv, stoc valid, preparate neduplicate, tranzitii de status
si reguli de anulare. Nu muta aceste reguli in endpoint sau exclusiv in handler.

Returneaza Result pentru esecurile asteptate; handlerul nu arunca pentru ele.
La adaptarea domeniului existent, poti captura strict exceptiile cunoscute de
validare ale constructorului/metodei apelate si le poti traduce in Result. Limiteaza
`try/catch` la apelul respectiv; nu captura generic `Exception`, toate
`InvalidOperationException` sau erorile de infrastructura ca fiind validari.
Nu rescrie intreg domeniul doar pentru a introduce CQRS.

Verifica rezultatul `bool` al Add/Update/Delete, nu presupune succesul dupa un
GetById. Pentru contractele actuale: Add duplicat devine Conflict, Update/Delete
pentru o resursa disparuta devin NotFound. Acestea sunt categorii interne; statusul
HTTP se stabileste separat, dupa contractul operatiei. Pastreaza politica de stergere a unui
MenuItem referentiat de DailyMenu; aceasta ramane in domeniu, cu comportamentul
HTTP existent de 400. Nu implementa stergeri in cascada.

Valideaza toate modificarile inainte de aplicare. Un esec asteptat nu trebuie sa
lase entitatea partial modificata; dictionary-ul concurent nu protejeaza automat
starea obiectelor din el. Daca observi o astfel de problema, identifica metoda de
domeniu afectata si limita schimbarea la validarea ei inainte de mutatii.

## Queries

- Nu modifica entitati, stocuri sau statusuri si nu apeleaza Add, Update ori Delete.
- Proiecteaza rezultatele in response DTO-uri; nu returna direct entitati de domeniu.
- GetAll returneaza un snapshot proiectat, iar lista goala este succes cu `[]`.
  GetById pentru o resursa inexistenta este NotFound.
- Nu adauga validari care schimba cazurile limita existente: GetMenuItemById cu
  Guid.Empty ramane NotFound/404. GetDailyMenuById are deja validare cu 400 pentru
  Guid.Empty; pastreaza diferenta, nu aplica automat exemplul MenuItem tuturor queries.

## Endpointuri si HTTP

Endpointul doar leaga parametrii HTTP de request, construieste command/query,
apeleaza handlerul injectat prin interfata si mapeaza rezultatul. Nu acceseaza
repository-uri, nu verifica reguli de business si nu construieste entitati.

Centralizeaza maparea in `Common/Http/ResultHttpMapper.cs`, folosind `TypedResults`
si uniuni `Results<...>` explicite. Nu ascunde toate raspunsurile sub `IResult`.
Genereaza numai metodele de mapare necesare operatiilor cerute si numai variantele
HTTP pe care acestea le pot returna. De exemplu, Create/GetById nu necesita un
mapper pentru 204. Pentru operatii cu contracte diferite, foloseste metode mici,
cu nume explicite sau overload-uri; nu forta un contract global si nu introduce
un framework de configurare a maparii.

Pentru cele doua operatii folosite la prima verificare, contractul existent este:

| Operatie | Succes | Esecuri |
| --- | --- | --- |
| GetMenuItemById | 200 cu response | NotFound -> 404 fara corp, inclusiv Guid.Empty |
| CreateMenuItem | 201 cu response si Location | Validation si Conflict -> 400 cu mesaj string |

Handlerul CreateMenuItem returneaza tot Result.Conflict pentru Add duplicat;
mapper-ul ii pastreaza reprezentarea HTTP existenta de 400 cu string. Nu schimba
automat aceasta reprezentare in 409 sau in corp Error. Alte operatii, precum
CreateDailyMenu, folosesc deja 409 pentru duplicat; pastreaza contractul lor.
Nu elimina raspunsurile ValidationProblem sau DTO-urile de eroare existente atunci
cand refactorizezi operatiile care le folosesc. Pastreaza maparea in metodele comune,
fara switch-uri copiate in fiecare endpoint. Daca mediul permite, verifica prin
compilare conversiile dintre uniunile de rezultate tipizate.

Create foloseste 201 si Location catre GetById, de exemplu `/api/menu-items/{id}`.
GetById/GetAll folosesc 200; Delete foloseste 204. Pastreaza 200 cu response pentru
Update-urile care returneaza deja date; 204 este pentru un Update proiectat fara corp.
Nu inventa un response de succes pentru 204. Pastreaza rutele `{id:guid}`; un ID cu
format invalid poate fi respins de routing inainte sa ajunga la handler.

## DI si inregistrarea rutelor

- Inregistreaza fiecare handler cu interfata sa inchisa, prin `AddScoped`.
- Foloseste o singura extensie explicita `AddCqrsHandlers(IServiceCollection)` in
  `Common/Cqrs/`, apelata din Program.cs. Fara service locator sau scanare automata.
- Pastreaza repository-urile in-memory `Singleton`; nu le schimba durata de viata
  odata cu handler-ele. Migrarea EF Core va putea folosi repository-uri Scoped,
  schimband infrastructura si DI, fara schimbari in slice-uri sau handlers.
- `MenuItemEndpoints` si `DailyMenuEndpoints` pastreaza `MapGroup` existent si
  apeleaza `Map` din fiecare endpoint, exact o data per ruta.
- Daca inlocuiesti un endpoint vechi cu unul redenumit, elimina implementarea veche
  inlocuita si actualizeaza referintele; nu lasa rute duplicate.

## Exemplu mic de output

Un handler pentru citire primeste query-ul si intoarce date sau eroare, nu HTTP:

```csharp
public sealed record GetMenuItemByIdQuery(Guid Id);

public sealed class GetMenuItemByIdHandler(IMenuItemRepository repository)
    : IQueryHandler<GetMenuItemByIdQuery, Result<GetMenuItemByIdResponse>>
{
    public Result<GetMenuItemByIdResponse> Handle(
        GetMenuItemByIdQuery query, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var item = repository.GetById(query.Id);
        if (item is null)
            return Result<GetMenuItemByIdResponse>.NotFound(
                "MenuItem.NotFound", "Menu item not found.");

        var response = new GetMenuItemByIdResponse(
            item.Id, item.Title, item.Description, item.Price,
            Array.AsReadOnly(item.Ingredients.ToArray()),
            Array.AsReadOnly(item.Allergens.ToArray()));
        return Result<GetMenuItemByIdResponse>.Success(response);
    }
}
```

Acesta este un fragment: tipurile comune si response-ul sunt definite in fisierele
lor, iar codul generat complet include namespace-uri si using-uri. Lipsa unei
validari separate pentru Guid.Empty pastreaza raspunsul existent 404.

Endpointul lui are doar urmatorul flux, fara acces direct la repository.
`ToGetMenuItemByIdResult` mapeaza succesul la Ok(response) si NotFound la un
TypedResults.NotFound() fara corp; nu adauga variante 400/409 pentru aceasta query.

```csharp
private static Results<Ok<GetMenuItemByIdResponse>, NotFound> Handle(
    [AsParameters] GetMenuItemByIdRequest request,
    IQueryHandler<GetMenuItemByIdQuery, Result<GetMenuItemByIdResponse>> handler,
    CancellationToken cancellationToken)
{
    var query = new GetMenuItemByIdQuery(request.Id);
    var result = handler.Handle(query, cancellationToken);
    return ResultHttpMapper.ToGetMenuItemByIdResult(result);
}
```

Request-ul este `public sealed record GetMenuItemByIdRequest(Guid Id);`.
Inregistrarea DI corespunzatoare este explicita:

```csharp
services.AddScoped<
    IQueryHandler<GetMenuItemByIdQuery, Result<GetMenuItemByIdResponse>>,
    GetMenuItemByIdHandler>();
```

## Verificare si jurnal

Daca mediul are SDK .NET si poate executa proiectul, ruleaza build-ul si testele
existente inainte si dupa generare, pentru a separa problemele preexistente de
regresii. Daca nu are, livreaza codul si spune explicit ca verificarile sunt
nerulate; nu modifica proiectul pentru a ocoli lipsa SDK-ului si nu pretinde succes.

La verificarea locala, pentru operatiile schimbate compara succesul, resursa
inexistenta, inputul invalid si conflictul daca operatia il permite, inclusiv
statusurile si corpurile erorilor. Confirma ca esecurile nu schimba datele,
GetAll gol ramane 200 cu `[]`, iar Create are Location corect. Nu modifica testele
existente doar pentru a ascunde o regresie.

Verifica si ca endpointurile nu mai folosesc repository-uri, handler-ele nu depind
de ASP.NET/infrastructura, queries nu scriu si toate handler-ele sunt rezolvate
prin DI. Nu pretinde teste sau coverage pe care nu le-ai rulat.

Adauga o intrare scurta in `PROMPTS.md`: solicitarea reala, skill-ul folosit,
rezultatul generarii, problemele observate si verificarile efectuate. Distinge
verificarile rulate de Claude de cele efectuate ulterior local.

Cand este ceruta o noua iteratie, corecteaza instructiunea relevanta din skill si
regenereaza codul cu Claude; nu repara manual codul generat. Daca solicitarea este
numai generarea codului, raporteaza ambiguitatile, fara sa rescrii automat skill-ul.
Documenteaza separat ce instructiune s-a schimbat si de ce, apoi rezultatul noii
rulari dupa ce exista. Nu inventa rulari sau imbunatatiri care nu au avut loc.

## Livrare prin arhiva

In Claude Chat/Desktop, daca este cerut un ZIP, include fisierele noi si modificate
cu aceleasi cai relative si aceeasi radacina ca proiectul primit. Fara bin, obj sau
.git. Enumera separat, in raspuns si intr-un fisier `DELETED_FILES.txt` din radacina
proiectului inclus in arhiva, caile relative la proiect ale fisierelor de eliminat
(de exemplu `CampusCanteen/CampusCanteen.Api/Features/...`). Daca nu exista
stergeri, precizeaza explicit acest lucru, fara sa creezi un fisier gol.

Suprapunerea unui ZIP nu elimina fisierele vechi. Nu afirma ca fisierele au fost
sterse din copia utilizatorului. In cazul redenumirilor de endpointuri, lista de
stergeri trebuie sa includa implementarile inlocuite. Precizeaza ce verificari au
fost rulate efectiv si ce ramane de rulat local.
