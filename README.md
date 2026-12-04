# EquipmentRegistry – Evidence firemního vybavení

Jednostránková webová aplikace pro evidenci firemního vybavení (notebooky, monitory, telefony…), které se přiděluje zaměstnancům.

> **Stav dokumentu:** první verze – popisuje plánovaný návrh a postup. Během implementace se bude doplňovat
> (přesné příkazy, výsledky testů, známá omezení).

---

## Obsah

1. [Co aplikace umí](#co-aplikace-umí)
2. [Technologie](#technologie)
3. [Spuštění](#spuštění)
4. [Architektura](#architektura)
5. [Struktura řešení](#struktura-řešení)
6. [API](#api)
7. [Klíčová rozhodnutí](#klíčová-rozhodnutí)
8. [Konvence kódu](#konvence-kódu)
9. [Bonusové úlohy](#bonusové-úlohy)
10. [Testy](#testy)
11. [Postup vývoje](#postup-vývoje)
12. [Známá omezení a další kroky](#známá-omezení-a-další-kroky)

---

## Co aplikace umí

**Seznam vybavení**

- tabulka s hlavními údaji: inventární číslo, název, kategorie, stav, přiděleno,
- řazení kliknutím na záhlaví sloupce,
- fulltextové hledání v inventárním čísle a názvu (bez ohledu na velikost písmen a diakritiku),
- filtr podle kategorie a stavu, přepínač „Zobrazit zrušené“,
- stránkování po 10 záznamech **na straně serveru**,
- srozumitelný stav načítání, chyby a prázdného výsledku.

**Popup okno** – jedno modální okno pro vytvoření, zobrazení i úpravu záznamu

- validace na klientu i na serveru, chyby se zobrazují u konkrétních polí,
- po uložení se okno zavře a tabulka obnoví bez načtení celé stránky,
- zavření s neuloženými změnami vyžaduje potvrzení.

**Zrušení záznamu (soft delete)**

- záznam se fyzicky nemaže, nastaví se příznak a datum zrušení,
- zrušené záznamy jsou skryté, po zapnutí přepínače se zobrazí přeškrtnutě a lze je obnovit,
- vybavení ve stavu _Přiděleno_ nelze zrušit.

**Obchodní pravidla**

- inventární číslo je povinné, ve formátu `INV-0000` a jedinečné i mezi zrušenými záznamy,
- stav _Přiděleno_ vyžaduje jméno zaměstnance a datum přidělení, ostatní stavy je nesmí mít vyplněné,
- datum pořízení nesmí být v budoucnosti, „Záruka do“ nesmí být dříve než datum pořízení,
- pořizovací cena je nezáporné číslo s nejvýše dvěma desetinnými místy,
- souběžná editace je chráněna kontrolou verze (optimistic concurrency).

---

## Technologie

| Oblast         | Volba                                                               |
| -------------- | ------------------------------------------------------------------- |
| Backend        | .NET 10 (LTS), ASP.NET Core Web API s controllery                   |
| Frontend       | Blazor WebAssembly, hostovaný v API projektu                        |
| Úložiště       | JSON soubory na disku (databáze se dle zadání nepoužívá)            |
| Testy          | xUnit, `WebApplicationFactory` (integrační testy), Playwright (E2E) |
| Správa balíčků | Central Package Management (`Directory.Packages.props`)             |

**Proč Blazor WebAssembly:**

- celá aplikace je v jednom jazyce (C#) a spouští se jedním příkazem `dotnet run` – bez Node.js a `npm`,
- klient i server sdílejí stejná DTO a stejná validační pravidla polí, takže se klientská a serverová validace nerozejdou,
- server přesto zůstává zdrojem pravdy – klientská validace slouží jen pro okamžitou odezvu ve formuláři.

---

## Spuštění

> Doplní se po implementaci. Plánovaný stav:

**Požadavky:** .NET 10 SDK.

```bash
dotnet run --project src/EquipmentRegistry.Api
```

Aplikace pak poběží na adrese vypsané v konzoli (např. `https://localhost:5001`).

**Vlastní datový adresář:**

```bash
dotnet run --project src/EquipmentRegistry.Api -- --Storage:DataDirectory=C:/cesta/k/datum
```

**Testy:**

```bash
dotnet test
```

E2E testy potřebují jednorázově stáhnout prohlížeče pro Playwright (postup bude doplněn).

---

## Architektura

Řešení používá klasickou vrstvenou architekturu. Každá vrstva má jednu odpovědnost a závislosti vedou
**jen shora dolů**:

```
┌─────────────────────────────────────────────┐
│  Client (Blazor WebAssembly)                │   UI: stránka, tabulka, popup, volání API
└──────────────────────┬──────────────────────┘
                       │ HTTP / JSON
┌──────────────────────▼──────────────────────┐   ┌──────────────────────┐
│  Api – tenké controllery                    │   │                      │
│  přijmou požadavek → zavolají manager →     │   │  Common              │
│  převedou výsledek na HTTP odpověď          │   │                      │
└──────────────────────┬──────────────────────┘   │  DTO                 │
                       │                          │  Result pattern      │
┌──────────────────────▼──────────────────────┐   │  Enumy               │
│  Business – managery a obchodní pravidla    │   │  Konstanty           │
│  validace, kontrola pravidel, mapování,     │   │  Validační pravidla  │
│  dotazy (filtr, hledání, řazení), export    │   │  polí                │
└──────────────────────┬──────────────────────┘   │  Helpery             │
                       │                          │                      │
┌──────────────────────▼──────────────────────┐   │  (sdílí všechny      │
│  DataAccess – repozitáře                    │   │   vrstvy i klient)   │
│  rozhraní + implementace nad JSON soubory   │   │                      │
└──────────────────────┬──────────────────────┘   └──────────────────────┘
                       │
             data/equipment.json
             data/categories.json
```

**Reference mezi projekty:** `Api → Business → DataAccess`, všechny projekty (včetně `Client`) → `Common`.
`Common` nezávisí na ničem serverovém, protože běží i v prohlížeči.

### Odpovědnosti vrstev

**Api (controllery)** – žádná logika. Controller přijme požadavek, zavolá manager a výsledek převede
na HTTP odpověď jedinou extension metodou:

```csharp
/// <summary>
/// Updates an existing equipment record.
/// </summary>
/// <param name="id">Identifier of the equipment record.</param>
/// <param name="request">New values including the version loaded by the client.</param>
/// <returns>The updated record, or 400 / 404 / 409 as ProblemDetails.</returns>
[HttpPut("{id:guid}")]
public async Task<IActionResult> Update(Guid id, SaveEquipmentRequest request, CancellationToken ct)
{
    var result = await equipmentManager.UpdateAsync(id, request, ct);
    return result.ToActionResult(this);
}
```

**Business (managery)** – třídy s business logikou se jmenují `*Manager` (`EquipmentManager`,
`CategoryManager`, `EquipmentExportManager`), aby se nepletly s pojmem „service“, který .NET používá
pro cokoli registrovaného v DI. Obsahují veškerou logiku: validace, obchodní pravidla, kontrola verze, jedinečnost
inventárního čísla, soft delete a obnova, filtrování, řazení, stránkování a export. O HTTP nic neví –
vrací `OperationResult`.

**DataAccess (repozitáře)** – jen práce s daty, žádná pravidla. Business vrstva zná pouze rozhraní
`IEquipmentRepository` / `ICategoryRepository`, takže výměna JSON úložiště za databázi znamená napsat
novou implementaci a změnit jeden řádek v registraci DI.

**Common** – věci sdílené všemi vrstvami, které nejsou business logikou: DTO, result pattern, enumy,
konstanty, čistá validační pravidla polí a helpery (formát inventárního čísla, práce s cenou,
odstranění diakritiky, české řazení, tvorba CSV).

### Příklad toku požadavku – uložení úpravy

1. **Client** – `EquipmentApiClient` pošle `PUT /api/equipment/{id}` včetně `version`.
2. **Controller** – předá požadavek manageru.
3. **Manager** – zvaliduje data, ověří existenci záznamu a jedinečnost inventárního čísla, namapuje
   request na entitu.
4. **Repository** – uvnitř zámku ověří verzi, zvýší ji a atomicky zapíše soubor.
5. **Controller** – převede výsledek: `200` / `400` (chyby polí) / `404` / `409`.
6. **Client** – zavře popup a obnoví tabulku, případně zobrazí chyby u polí nebo hlášku o konfliktu.

---

## Struktura řešení

```
EquipmentRegistry/
├── Directory.Build.props          společné nastavení projektů (net10.0, Nullable…)
├── Directory.Packages.props       centrální verze NuGet balíčků
├── EquipmentRegistry.slnx         solution
├── README.md
├── src/
│   ├── EquipmentRegistry.Common/        sdílené: Dto, Results, Enums, Constants, Validation, Helpers, Extensions
│   ├── EquipmentRegistry.DataAccess/    Entities, Interfaces, Repositories, Storage (JsonFileStore), Options
│   ├── EquipmentRegistry.Business/      Interfaces, Managers, Validation, Queries, Mapping, Time
│   ├── EquipmentRegistry.Api/           Controllers, Extensions, ErrorHandling, App_Data, Program.cs
│   └── EquipmentRegistry.Client/        Pages, Components, Services, Models, wwwroot
└── tests/
    ├── EquipmentRegistry.UnitTests/         Common, Business, DataAccess
    ├── EquipmentRegistry.IntegrationTests/  celé API nad dočasnou kopií dat
    ├── EquipmentRegistry.E2ETests/          Playwright – hlavní scénář
    └── TestData/velka-sada/                 1000 záznamů pro stránkování a výkon
```

Hlavní komponenty klienta:

| Komponenta         | Účel                                                              |
| ------------------ | ----------------------------------------------------------------- |
| `EquipmentPage`    | stránka se seznamem, drží stav filtrů, řazení, stránky a načítání |
| `EquipmentFilters` | hledání, kategorie, stav, přepínač „Zobrazit zrušené“             |
| `EquipmentTable`   | tabulka s řazením a akcemi řádků                                  |
| `Pagination`       | přepínání stránek                                                 |
| `EquipmentModal`   | popup pro nový záznam / detail / úpravu                           |
| `ConfirmDialog`    | potvrzení zrušení a zavření s neuloženými změnami                 |
| `StateMessage`     | načítání / chyba / prázdný výsledek                               |

---

## API

| Metoda   | Cesta                                   | Popis                                                                                                                                                         |
| -------- | --------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `GET`    | `/api/equipment`                        | seznam – parametry `page`, `pageSize`, `search`, `categoryId`, `status`, `includeDeleted`, `sortBy`, `sortDir`; vrací `{ items, totalCount, page, pageSize }` |
| `GET`    | `/api/equipment/{id}`                   | detail záznamu                                                                                                                                                |
| `POST`   | `/api/equipment`                        | vytvoření                                                                                                                                                     |
| `PUT`    | `/api/equipment/{id}`                   | úprava (v těle `version`)                                                                                                                                     |
| `DELETE` | `/api/equipment/{id}?version=N`         | zrušení (soft delete)                                                                                                                                         |
| `POST`   | `/api/equipment/{id}/restore?version=N` | obnovení zrušeného záznamu                                                                                                                                    |
| `GET`    | `/api/equipment/export`                 | CSV export – stejné filtry a řazení jako seznam, bez stránkování                                                                                              |
| `GET`    | `/api/categories`                       | číselník kategorií                                                                                                                                            |

**Chyby** vrací API v jednotném formátu `ProblemDetails`:

| Kód   | Kdy                                                                                         |
| ----- | ------------------------------------------------------------------------------------------- |
| `400` | validační chyba – `ValidationProblemDetails` s chybami podle polí (např. `inventoryNumber`) |
| `404` | záznam neexistuje                                                                           |
| `409` | záznam mezitím upravil někdo jiný, nebo pokus o zrušení přiděleného vybavení                |
| `500` | neočekávaná chyba (zalogována přes `ILogger`)                                               |

---

## Klíčová rozhodnutí

### Vlastní result pattern místo výjimek

Managery očekávané chyby nevyhazují, ale **vracejí** `OperationResult<T>` s typem chyby `Validation`,
`NotFound` nebo `Conflict`. Z podpisu metody je tak vidět, že může selhat, a řízení toku nestojí na
výjimkách. Business vrstva chyby nepojmenovává podle HTTP – převod na `400/404/409` dělá až
`ToActionResult()` v API. Výjimky zůstávají jen pro neočekávané chyby, které zachytí
`GlobalExceptionHandler` a vrátí `500`.

Result pattern je napsaný vlastní (bez knihovny), aby byl jednoduchý a celý vysvětlitelný.

### Dependency injection

- Každá vrstva si registruje své služby sama přes extension metodu (`AddDataAccess()`, `AddBusiness()`),
  `Program.cs` je jen skládá dohromady.
- Třídy přebírají závislosti přes primary constructor.
- **Repozitáře jsou `Singleton`** – drží data v paměti a zámek, který musí být pro všechny požadavky jeden.
  **Managery jsou `Scoped`** – nová instance pro každý požadavek.

### Ukládání do JSON souborů

- Při startu se data načtou do paměti, dotazy běží nad nimi.
- **Souběžné požadavky:** každý zápis prochází zámkem (`SemaphoreSlim`), takže dva současné zápisy
  proběhnou postupně a žádný se neztratí.
- **Pád uprostřed zápisu:** data se zapíší nejdřív do dočasného souboru, ten se uloží na disk
  a teprve pak se atomicky přejmenuje přes původní soubor. Soubor tedy nikdy nezůstane napůl zapsaný.
- **Úklid po pádu:** pokud při startu zůstal dočasný soubor po přerušeném zápisu, aplikace to zaloguje
  jako varování a soubor zahodí. Platná data jsou vždy v původním souboru – nedokončená změna nebyla
  uživateli nikdy potvrzena jako uložená.
- Cesta k datovému adresáři je v `appsettings.json` (`Storage:DataDirectory`).

### Souběžná editace (optimistic concurrency)

Každý záznam má pole `Version`. Klient při uložení posílá verzi, kterou načetl. Pokud se liší od
uložené, znamená to, že záznam mezitím upravil někdo jiný – server vrátí `409` a uživatel si může
data znovu načíst. Zabraňuje to tomu, aby druhý uživatel tiše přepsal změny prvního starými daty
z formuláře.

Ověření verze a zápis probíhají v repozitáři uvnitř jednoho zámku, aby mezi kontrolou a zápisem
nemohl proběhnout jiný zápis.

### Validace na jednom místě

Čistá pravidla polí (formát `INV-0000`, délky, data, cena, pole podmíněná stavem) jsou
v `Common/Validation`. Používá je klient pro okamžitou odezvu i serverový `EquipmentValidator`,
který navíc ověřuje pravidla vyžadující data (jedinečnost inventárního čísla, existence kategorie).
Server je vždy zdrojem pravdy.

### Hledání a řazení v češtině

- Hledání ignoruje velikost písmen i diakritiku („ctecka“ najde „Čtečka“).
- Řazení používá českou kulturu (`cs-CZ`), takže „Ch“ je za „H“ a „Č“ za „C“.
- Jako druhý klíč se vždy řadí podle inventárního čísla, aby bylo pořadí mezi stránkami stabilní.

### „Dnes“

Datum „dnes“ (kontrola data pořízení v budoucnosti) se počítá v časovém pásmu Europe/Prague
přes `TimeProvider`, aby šly hraniční případy spolehlivě testovat.

---

## Konvence kódu

- **Jazyk:** kód, názvy, XML dokumentace i komentáře jsou v angličtině. Texty pro uživatele
  (chybové hlášky, popisky v UI, názvy stavů) jsou česky a soustředěné na jednom místě.
- **Pojmenování:** názvy tříd, metod a proměnných musí být samovysvětlující. Business třídy se
  jmenují `*Manager`, repozitáře `*Repository`.
- **Zápis metod:** vždy s tělem ve složených závorkách (každá na vlastním řádku), bez zkráceného
  zápisu `=>`. Mezivýsledky se ukládají do pojmenovaných proměnných – kód se lépe čte i ladí.
- **XML dokumentace (`/// <summary>`):**
    - každý typ má summary popisující jeho účel (jeden typ na soubor, hned pod file-scoped namespace),
    - endpointy controllerů a veřejné metody managerů mají `<summary>`, `<param>` a `<returns>`,
    - dokumentace se píše na rozhraní, implementace ji převezme přes `/// <inheritdoc />`,
    - DTO a requesty (kontrakt API) mají popsané i vlastnosti,
    - Blazor komponenty mají popsané `[Parameter]` vlastnosti,
    - private metody a samozřejmé členy se nedokumentují.
- **Komentáře** jen tam, kde z kódu není hned zřejmé **proč** se něco děje – ne co se děje.
- **Dokumentace API:** `GenerateDocumentationFile` je zapnutý, takže XML dokumentace controllerů
  a DTO se promítne do vygenerovaného popisu API (OpenAPI).
- **Testy** se nedokumentují, jejich název popisuje scénář: `Metoda_Situace_OčekávanýVýsledek`
  (např. `Update_WithStaleVersion_ReturnsConflict`).

Ukázka:

```csharp
namespace EquipmentRegistry.Business.Managers;

/// <summary>
/// Business logic for equipment: validation, business rules, soft delete and optimistic concurrency.
/// </summary>
public class EquipmentManager(IEquipmentRepository repository, EquipmentValidator validator)
    : IEquipmentManager
{
    /// <inheritdoc />
    public async Task<OperationResult<EquipmentDetailDto>> UpdateAsync(
        Guid id, SaveEquipmentRequest request, CancellationToken ct)
    {
        ...
    }
}
```

---

## Bonusové úlohy

Vybrané dvě:

1. **Export aktuálně filtrovaného seznamu do CSV**
    - controller jen vrátí soubor, logiku má `EquipmentExportManager`,
    - filtr a řazení sdílí se seznamem (`EquipmentQueryBuilder`), exportuje se tedy přesně to,
      co uživatel vidí – ale všechny stránky,
    - `CsvWriter` řeší escapování, oddělovač `;` a UTF-8 s BOM, aby soubor správně otevřel český Excel.
2. **E2E test hlavního scénáře (Playwright)**
    - aplikace se v testu spustí nad dočasnou kopií dat,
    - scénář: seznam → nový záznam s chybou validace → oprava a uložení → vyhledání → úprava →
      zavření s neuloženými změnami → zrušení → zobrazení zrušených → obnovení.

---

## Testy

| Projekt            | Co testuje                                                                                                                                        |
| ------------------ | ------------------------------------------------------------------------------------------------------------------------------------------------- |
| `UnitTests`        | validační pravidla a hraniční hodnoty, helpery, české řazení, hledání bez diakritiky, managery, atomický a souběžný zápis do JSON, kontrolu verze |
| `IntegrationTests` | celé API přes `WebApplicationFactory` – mimo jiné scénáře z přiložených testovacích dat                                                           |
| `E2ETests`         | hlavní scénář v reálném prohlížeči (Playwright)                                                                                                   |

Kontroly ověřované proti přiloženým datům:

- seznam: 37 aktivních / 40 se zrušenými,
- `search=ctecka` najde „Čtečka čárových kódů“,
- vytvoření `INV-0900` (existuje mezi zrušenými) → `400` s chybou u inventárního čísla,
- zrušení `INV-0034` se starou verzí → `409`, zrušení přiděleného `INV-0001` → `409`,
- obnovení `INV-0036` → `200`,
- velká sada: 949 aktivních záznamů, 95 stránek.

Testy vždy pracují s **dočasnou kopií** dat, původní soubory se nemění.

---

## Postup vývoje

Práce probíhá po vrstvách:

1. Kostra solution – projekty, reference, `Directory.*.props`, `.gitignore`
2. Common – DTO, result pattern, enumy, konstanty, validační pravidla, helpery + unit testy
3. DataAccess – entity, rozhraní, JSON repozitáře, atomický zápis + unit testy
4. Business – managery, validátor, dotazy, mapování + unit testy
5. Api – controllery, převod výsledků na HTTP, error handling, konfigurace + integrační testy
6. Client – seznam, filtry, řazení, stránkování
7. Client – popup, validace, konflikt verzí, zrušení a obnova
8. Bonusy – CSV export, E2E test
9. Dokončení README

---

## Známá omezení a další kroky

> Doplní se během implementace. Již nyní známé:

- **Jedna instance aplikace.** Zámek pro zápis i data v paměti patří jednomu běžícímu procesu.
  Řešení je kompletní pro jednu instanci, což odpovídá zadání. Pro běh ve více instancích je
  správnou cestou databáze, na kterou je aplikace díky repozitářům připravená.
- **Celý soubor se přepisuje při každé změně.** Pro desítky tisíc záznamů by to bylo pomalé –
  řešením je databáze (díky repozitářům bez zásahu do zbytku aplikace).
- **Konflikt verzí je hrubý** – stačí, aby kdokoli změnil jakékoli pole. Dalším krokem by mohlo
  být posílání jen změněných polí (PATCH) a konflikt hlásit jen při změně stejného pole.
- **Rozšíření o další oblasti → modulární monolit.** Aplikace má zatím jedinou oblast (evidence
  vybavení), proto je řešení rozdělené jen podle vrstev. Pokud by přibyly další oblasti s jasnými
  hranicemi (např. Zaměstnanci, Objednávky), dalším krokem by byl modulární monolit – každá oblast
  jako samostatný modul se svými vrstvami a sdíleným hostem:

    ```
    src/
    ├── Host/        EquipmentRegistry.Api (skládá moduly), EquipmentRegistry.Client (shell UI)
    ├── Shared/      EquipmentRegistry.Common
    └── Modules/
        ├── Equipment/   Equipment.Contracts, Equipment.Business, Equipment.DataAccess, Equipment.Api
        └── Employees/   stejná struktura
    ```
