# Jurnal de prompturi

## 2026-10-24 - Redactarea skill-ului CQRS

- Solicitare: scrierea skill-ului `cqrs`, pe baza temei si a regulilor CQRS/C# din
  imaginea furnizata, cu instructiuni clare si cod generat ulterior usor de inteles.
- Instrument folosit: Codex, cu ghidul `skill-creator`, pentru redactarea skill-ului.
  Skill-ul `cqrs` nu a fost inca rulat cu Claude pentru generarea codului aplicatiei.
- Continut: separarea commands/queries, handlers prin DI, Result comun, mapare HTTP,
  structura pe slice-uri, limitele validarii si exemple pentru GetMenuItemById.
- Adaptari la proiect: pastrarea repository-urilor sincrone si a contractelor HTTP
  existente; handler-ele sunt Scoped, repository-urile in-memory raman Singleton.
- Verificare: comparare cu cerinta, regulile din imagine si structura proiectului;
  validarea YAML si a formatului skill-ului. Nu s-a generat sau modificat cod C#.

## 2026-10-24 - Pregatirea pentru upload in Claude Desktop

- Solicitare: pregatirea skill-ului existent pentru upload.
- Schimbare: descrierea YAML a fost scurtata la 160 de caractere pentru compatibilitatea cu upload-ul; instructiunile au ramas identice.
- Nu s-a generat cod C# si nu s-a rulat skill-ul cu Claude.

## 2026-10-24 - Prima generare cu Claude Desktop

Skill folosit: `cqrs`, incarcat si activat in Claude Desktop. Au fost furnizate
arhiva skill-ului `cqrs.zip` si sursele din `CampusCanteen-pentru-Claude.zip`.

Promptul trimis:

```text
Foloseste skill-ul cqrs pe proiectul atasat.

Refactorizeaza doar GetMenuItemById si CreateMenuItem,
inclusiv tipurile comune necesare si inregistrarile DI.

Pastreaza rutele, contractele HTTP si regulile de domeniu.
Nu modifica celelalte operatii.

Returneaza fisierele modificate intr-o arhiva, pastrand
structura proiectului. Explica ce ai schimbat si semnaleaza
orice instructiune ambigua din skill.

Daca nu poti rula build-ul si testele in mediul tau,
spune explicit acest lucru.
```

Rezultatul generarii:

- Claude a returnat `CampusCanteen-cqrs-modificat.zip`, cu request, command/query,
  handler, response si endpoint pentru cele doua operatii, tipuri comune pentru
  CQRS si Result, mapper HTTP si inregistrarile DI.
- Domeniul si celelalte operatii au ramas neschimbate. Claude a pastrat contractele
  HTTP existente si a semnalat contradictiile din skill.
- Claude nu a putut rula build-ul sau testele, deoarece mediul sau nu avea SDK .NET.
- A indicat eliminarea claselor vechi `CreateMenuItem.cs` si `GetMenuItemById.cs`;
  suprapunerea arhivei nu elimina automat aceste fisiere.

Probleme observate si imbunatatiri necesare:

1. Skill-ul cere pastrarea contractelor HTTP, dar impune Conflict -> 409 si erori
   cu corp Error. API-ul existent foloseste 400 cu string pentru duplicat si 404
   fara corp. Trebuie precizata prioritatea contractelor existente pentru o
   refactorizare compatibila, fara schimbari HTTP cerute explicit.
2. Exemplul din skill returneaza 400 pentru Guid.Empty, desi comportamentul existent
   este 404. Exemplul trebuie aliniat cu regula de compatibilitate.
3. Trebuie precizat ca se genereaza doar metodele mapper necesare operatiilor cerute;
   lipsa ToNoContentResult este justificata pentru aceasta incercare.
4. Pentru livrarea in ZIP, trebuie ceruta o lista explicita a fisierelor de eliminat
   si separarea verificarilor rulate de Claude de cele efectuate ulterior local.

Verificare locala efectuata de Codex in copii separate:

- Compilare reusita pentru versiunea initiala si cea generata.
- Toate cele 139 de teste existente au trecut in fiecare versiune, fara esecuri.
- Au fost comparate 13 scenarii HTTP pentru fiecare versiune, cu rezultate identice:
  creare valida cu 201 si Location corect, citire valida, cinci cazuri de input invalid,
  ID inexistent, Guid.Empty, ID cu format invalid, lista dupa crearile invalide,
  stergere si cautare dupa stergere.
- Nu au fost adaugate teste pentru handler-ele noi si nu s-a masurat coverage-ul.
  Cazul Add duplicat nu a fost verificat separat printr-un fake de repository.

La acest moment, codul generat nu a fost aplicat in clona de lucru. Skill-ul nu a
fost inca modificat pe baza acestei generari si nu a avut loc a doua generare.
Schimbarile efective ale skill-ului si rezultatul urmatoarei rulari se vor consemna
dupa realizarea lor.
