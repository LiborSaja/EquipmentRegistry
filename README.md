# EquipmentRegistry – Evidence firemního vybavení

Jednostránková webová aplikace pro evidenci firemního vybavení (notebooky, monitory, telefony…), které se přiděluje zaměstnancům.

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

- tabulka s hlavními údaji: inventární číslo, název, kategorie, stav, přiděleno; dlouhé texty se zkrátí
  a celé se zobrazí při najetí myší,
- u každého řádku menu akcí (⋯): Upravit a Zrušit, u zrušených záznamů Detail a Obnovit; kliknutí
  na řádek (nebo Enter) otevře záznam,
- přidělené vybavení nabízí Zrušit zašedle – tooltip i dialog po kliknutí vysvětlí proč,
- nad tabulkou hledání, přepínač „Zobrazit zrušené“ a tlačítka Nový záznam a Export CSV,
- řazení kliknutím na záhlaví kteréhokoli sloupce: vzestupně ▲ → sestupně ▼ → výchozí pořadí
  (kategorie a přiděleno se řadí podle zobrazeného jména),
- fulltextové hledání v inventárním čísle a názvu (bez ohledu na velikost písmen a diakritiku),
- filtr podle kategorie a stavu přes ikonu filtru v záhlaví sloupce; aktivní filtry jsou vidět jako
  štítky nad tabulkou a lze je jednotlivě i najednou zrušit,
- stránkování po 10 záznamech **na straně serveru** (« ‹ 5 / 95 › », kliknutím na číslo stránky lze
  skočit na libovolnou stránku),
- srozumitelný stav načítání, chyby a prázdného výsledku; úspěšná akce se oznámí krátkým oznámením
  v rohu, chyba akce dialogem.

**Popup okno** – jedno modální okno pro vytvoření, zobrazení i úpravu záznamu

- u aktivního záznamu se okno otevře rovnou pro úpravu, zrušený záznam je jen pro čtení včetně data
  zrušení (upravit ho lze až po obnovení),
- u nového záznamu je předvyplněné další volné inventární číslo (nejvyšší existující + 1, včetně
  zrušených); uživatel ho může přepsat, jedinečnost dál ověřuje server,
- kategorie se vybírá z rozbalovacího seznamu (číselník je předvyplněný v `categories.json`, správa
  v UI není potřeba),
- validace na klientu i na serveru, chyby se zobrazují u konkrétních polí,
- po uložení se okno zavře a tabulka obnoví bez načtení celé stránky,
- zavření s neuloženými změnami vyžaduje potvrzení; stránka pod otevřeným oknem je zablokovaná
  (`inert`) pro myš i klávesnici, takže rozepsaný formulář nejde přepsat ani otevřením jiného záznamu.

**Zrušení záznamu (soft delete)**

- zrušení vyžaduje potvrzení,
- záznam se fyzicky nemaže, nastaví se příznak a datum zrušení,
- zrušené záznamy jsou skryté, po zapnutí přepínače se zobrazí přeškrtnutě a lze je obnovit,
- vybavení ve stavu _Přiděleno_ nelze zrušit.

**Obchodní pravidla**

- inventární číslo je povinné, ve formátu `INV-0000` a jedinečné i mezi zrušenými záznamy; lze ho
  změnit, jedinečnost se kontroluje i při úpravě,
- název je povinný (max. 100 znaků), poznámka nepovinná (max. 1000 znaků),
- kategorie je povinná a musí existovat v číselníku,
- stav _Přiděleno_ vyžaduje jméno zaměstnance (max. 100 znaků) a datum přidělení, ostatní stavy je
  nesmí mít vyplněné,
- datum pořízení nesmí být v budoucnosti, „Záruka do“ nesmí být dříve než datum pořízení,
- datum přidělení nesmí být v budoucnosti ani dříve než datum pořízení,
- pořizovací cena je nezáporné číslo s nejvýše dvěma desetinnými místy,
- souběžná editace je chráněna kontrolou verze (optimistic concurrency).

---

## Technologie

| Oblast         | Volba                                                                       |
| -------------- | --------------------------------------------------------------------------- |
| Backend        | .NET 10 (LTS), ASP.NET Core Web API s controllery                           |
| Frontend       | Blazor WebAssembly hostovaný v API projektu, vlastní komponenty + Bootstrap |
| Úložiště       | JSON soubory na disku (databáze se dle zadání nepoužívá)                    |
| Testy          | xUnit, `WebApplicationFactory` (integrační testy), Playwright (E2E)         |
| Správa balíčků | Central Package Management (`Directory.Packages.props`)                     |

Aplikace běží zcela offline, bez externích služeb a bez přihlašování.

**Proč Blazor, a ne React:**

Obě možnosti jsou pro tuto aplikaci validní. Rozhodla přiměřenost: rozsah aplikace (jedna evidence,
interní použití) nevyžaduje samostatný frontendový stack s vlastním jazykem, buildem a synchronizací
typů s backendem. Blazor jsme zvolili, protože:

- celá aplikace je v jednom jazyce a ekosystému (.NET), takže ji udrží jeden tým bez npm a JS build
  nástrojů a spouští se jedním příkazem `dotnet run`,
- klient a server sdílejí DTO i validační pravidla polí přímo přes projekt `Common`. U Reactu se tohle
  běžně řeší generováním typů a schémat z OpenAPI – což je další nástroj a krok v buildu, který tu odpadá,
- jde o interní firemní aplikaci, takže nevadí hlavní nevýhoda Blazor WebAssembly – pomalejší první
  načtení.

React by byl vhodnější při větším rozsahu – veřejná aplikace, samostatný frontendový tým nebo API sdílené
více klienty. Backend je na frontendu nezávislý, takže by výměna klienta backend neovlivnila.

Server je v obou případech zdrojem pravdy – klientská validace slouží jen pro okamžitou odezvu ve formuláři.

**Proč WebAssembly, a ne Blazor Server / Interactive Auto:**

- kód UI běží v prohlížeči a s backendem komunikuje **jen přes REST API** – frontend a backend jsou
  skutečně oddělené, stejně jako by byly u Reactu. U Blazor Serveru by komponenty mohly volat business
  vrstvu napřímo a API by bylo jen formalita,
- režim Auto kombinuje oba přístupy (kód musí fungovat na serveru i v prohlížeči), což přidává
  složitost, kterou aplikace nepotřebuje,
- nevýhodou je pomalejší první načtení (stahuje se .NET runtime), což u interní firemní aplikace nevadí.

**Proč controllery, a ne minimal API:**

Pro tuto aplikaci jsou obě možnosti rovnocenné – žádná technická potřeba projektu mezi nimi nerozhoduje.
Rozhodla zavedenost: controllery jsou standard ve většině existujících .NET projektů, takže je kód hned
čitelný pro většinu .NET vývojářů.

**Proč vlastní komponenty, a ne knihovna (MudBlazor, Radzen):**

Aplikace potřebuje jen tabulku, stránkování, modální okno a potvrzovací dialog – celá knihovna by byla
zbytečná závislost. Vzhled zajišťuje Bootstrap ze šablony.

---

## Spuštění

**Požadavky:** .NET 10 SDK (verze je zafixovaná v `global.json` na 10.0.404, povolena je novější
10.0.x). Při prvním sestavení se stáhnou NuGet balíčky, potom aplikace běží zcela offline.

**Stažení zdrojového kódu** – jednou z cest:

- přes git:

  ```bash
  git clone https://github.com/LiborSaja/EquipmentRegistry.git
  cd EquipmentRegistry
  ```

- jako ZIP: na stránce repozitáře **Code → Download ZIP**, archiv rozbalit (pravé tlačítko →
  Extrahovat vše) a přejít do složky `EquipmentRegistry-main`, ve které je tento `README.md`.
  Rozbalení obvykle vytvoří dvě vnořené složky stejného jména – správná je ta vnitřní.

Všechny následující příkazy se spouštějí z této kořenové složky.

**Z příkazové řádky:**

```bash
dotnet run --project src/EquipmentRegistry.Api
```

Aplikace poběží na adrese `http://localhost:5000` – otevřete ji v prohlížeči. Při startu se v konzoli
zaloguje použitý datový adresář a počet načtených záznamů. Ukončí se klávesou Ctrl+C.

**Ve Visual Studiu 2026** s workloadem „ASP.NET and web development“: otevřete `EquipmentRegistry.slnx`,
jako spouštěný projekt ponechte `EquipmentRegistry.Api` a stiskněte F5. Prohlížeč se otevře sám.

Pro jednoduché spuštění na jakémkoli počítači běží aplikace lokálně na HTTP – bez nutnosti instalovat
a důvěřovat vývojovému certifikátu. V produkci by běžela na HTTPS, typicky za reverzní proxy (IIS,
nginx) s platným certifikátem.

Výchozí data jsou v `src/EquipmentRegistry.Api/data/` (přiložená testovací sada). Aplikace soubory při
změnách přepisuje – pro opakované zkoušení stačí vrátit jejich obsah přes `git checkout -- src/EquipmentRegistry.Api/data`.

**Vlastní datový adresář:**

```bash
dotnet run --project src/EquipmentRegistry.Api -- --Storage:DataDirectory=C:/cesta/k/datum
```

Například velká sada (1000 záznamů): `--Storage:DataDirectory=../../tests/TestData/velka-sada`
(relativní cesta se počítá od složky projektu `src/EquipmentRegistry.Api`).

**Pozor:** aplikace soubory v adresáři při každé změně přepisuje. Pokud adresář ukazuje do
`tests/TestData` (velká i základní sada), změní se data, nad kterými běží automatické testy, a testy
pak mohou selhat. Po zkoušení data vraťte:

- u klonu z gitu příkazem `git checkout -- tests/TestData`,
- u staženého ZIPu rozbalením složky `tests/TestData` z archivu znovu.

### Testy

Unit a integrační testy nepotřebují nic dalšího:

```bash
dotnet test --filter "FullyQualifiedName!~E2ETests"
```

E2E test (Playwright) potřebuje jednorázově stáhnout prohlížeč Chromium. Po prvním sestavení:

```powershell
# Windows (PowerShell 5.1)
dotnet build
powershell -ExecutionPolicy Bypass -File tests/EquipmentRegistry.E2ETests/bin/Debug/net10.0/playwright.ps1 install chromium
```

```bash
# Linux / macOS / PowerShell 7
dotnet build
pwsh tests/EquipmentRegistry.E2ETests/bin/Debug/net10.0/playwright.ps1 install chromium
```

Poté se spustí všechny testy:

```bash
dotnet test
```

Ve Visual Studiu: **Test → Průzkumník testů → Spustit všechny testy**. Před spuštěním je potřeba
zastavit běžící aplikaci (Shift+F5), jinak build testů selže na zamčených souborech. I tady E2E test
potřebuje nainstalovaný Chromium (příkaz výše).

Bez nainstalovaného prohlížeče E2E test selže s chybou Playwrightu „Executable doesn't exist“. Příkaz,
který Playwright v hlášce doporučí, počítá s PowerShellem 7 (`pwsh`) a jinou složkou – na Windows
použijte instalační příkaz výše.

**Sledování E2E testu v okně prohlížeče.** Test běží bez okna (headless), aby byl rychlý a fungoval
i na počítači bez displeje (CI). Pro sledování scénáře stačí v `AppFixture.InitializeAsync` dočasně
změnit spuštění prohlížeče:

```csharp
_browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Headless = false, SlowMo = 500 });
```

`Headless = false` otevře okno prohlížeče a `SlowMo = 500` zpomalí každou akci o půl sekundy. Místo
Chromia od Playwrightu lze použít i nainstalovaný prohlížeč – `Channel = "msedge"` (Edge) nebo
`Channel = "chrome"` (Chrome). Změna slouží jen pro ruční sledování a necommituje se.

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
│  stránkování, export                        │   │  polí                │
└──────────────────────┬──────────────────────┘   │  Helpery             │
                       │                          │                      │
┌──────────────────────▼──────────────────────┐   │  (sdílí všechny      │
│  DataAccess – repozitáře                    │   │   vrstvy i klient)   │
│  dotazy (filtr, hledání, řazení, stránka),  │   │                      │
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
pro cokoli registrovaného v DI. Zajišťují validaci, vyhodnocení obchodních pravidel, soft delete, obnovu,
normalizaci stránkování, nastavení času změny (`updatedAt`, `deletedAt`) a export. Výsledek zápisu
z repozitáře převedou na `OperationResult`.

**DataAccess (repozitáře)** – zajišťují přístup k datům: filtrování, hledání, řazení a výběr stránky
(`SearchAsync` vrací jen požadovanou stránku a celkový počet), při zápisu vynucují jedinečnost
inventárního čísla a kontrolu verze a přidělují `Id` a `Version`. Business vrstva zná pouze rozhraní
`IEquipmentRepository` / `ICategoryRepository` a nikdy nenačítá všechna data, aby je filtrovala sama.
Výměna JSON úložiště za databázi proto znamená napsat novou implementaci rozhraní, ve které se filtr,
řazení a stránka přeloží na `WHERE`, `ORDER BY` a `OFFSET/FETCH` (např. EF Core s českou collation
bez rozlišení diakritiky), a změnit registraci DI – managery, controllery ani klient se nemění.

**Common** – věci sdílené všemi vrstvami, které nejsou business logikou: DTO, result pattern, enumy,
konstanty, čistá validační pravidla polí, pravidla stavu záznamu (co lze upravit, zrušit, obnovit)
a helpery (formát inventárního čísla, práce s cenou,
odstranění diakritiky, české řazení, tvorba CSV).

### Příklad toku požadavku – uložení úpravy

1. **Client** – `EquipmentApiClient` pošle `PUT /api/equipment/{id}` včetně `version`.
2. **Controller** – předá požadavek manageru.
3. **Manager** – ověří, že request obsahuje verzi, načte záznam z repozitáře a zkontroluje, že existuje,
   že verze není zastaralá a že zrušený záznam se neupravuje. Pak zvaliduje vstupní data včetně
   existence kategorie, přenese hodnoty na entitu a nastaví čas změny.
4. **Repository** – pod jedním zámkem načte aktuální záznam, ověří jeho verzi a jedinečnost inventárního
   čísla včetně zrušených záznamů. Z kontroly jedinečnosti vynechá upravovaný záznam. Pokud kontroly projdou,
   zvýší verzi a atomicky zapíše soubor.
5. **Controller** – převede výsledek: `200` / `400` (chyby polí) / `404` / `409`.
6. **Client** – zavře popup a obnoví tabulku, případně zobrazí chyby u polí nebo hlášku o konfliktu.

---

## Struktura řešení

```
EquipmentRegistry/
├── Directory.Build.props          společné nastavení projektů (net10.0, Nullable…)
├── Directory.Packages.props       centrální verze NuGet balíčků
├── global.json                    verze .NET SDK
├── nuget.config                   jen nuget.org – stejný restore na každém počítači
├── EquipmentRegistry.slnx         solution
├── README.md
├── src/
│   ├── EquipmentRegistry.Common/        sdílené: Dto, Results, Enums, Constants, Validation, Helpers
│   ├── EquipmentRegistry.DataAccess/    Entities, Interfaces, Repositories, Queries, Storage (JsonFileStore), Options
│   ├── EquipmentRegistry.Business/      Interfaces, Managers, Validation, Queries (stránkování), Mapping, Time, Options
│   ├── EquipmentRegistry.Api/           Controllers, Extensions, ErrorHandling, data, Program.cs
│   └── EquipmentRegistry.Client/        Pages, Components, Layout, Services, Models, wwwroot
└── tests/
    ├── EquipmentRegistry.UnitTests/         Common, Business, DataAccess
    ├── EquipmentRegistry.IntegrationTests/  celé API nad dočasnou kopií dat
    ├── EquipmentRegistry.E2ETests/          Playwright – hlavní scénář
    └── TestData/
        ├── zakladni-sada/                   pevná kopie přiložených dat pro testy (40 záznamů)
        └── velka-sada/                      1000 záznamů pro stránkování a výkon
```

Hlavní komponenty klienta:

| Komponenta       | Účel                                                                                                                                            |
| ---------------- | ----------------------------------------------------------------------------------------------------------------------------------------------- |
| `EquipmentPage`  | stránka se seznamem: panel nástrojů (hledání, „Zobrazit zrušené“, nový záznam, export), aktivní filtry, stav filtrů, řazení, stránky a načítání |
| `EquipmentTable` | tabulka s řazením kliknutím na záhlaví, filtry kategorie a stavu v záhlaví a menu akcí řádků; klik na řádek otevře záznam                       |
| `PopupMenu`      | malé menu u tlačítka (akce řádku, volba filtru) – ovládání klávesnicí, zavření Escapem a klikem mimo                                            |
| `FilterChip`     | štítek aktivního filtru s tlačítkem pro jeho odebrání                                                                                           |
| `Pagination`     | přepínání stránek (« ‹ 5 / 95 › ») a skok na zadanou stránku                                                                                    |
| `EquipmentModal` | popup pro nový záznam / detail / úpravu                                                                                                         |
| `ConfirmDialog`  | potvrzení zrušení a zavření s neuloženými změnami; bez tlačítka „zpět“ informační dialog                                                        |
| `Toast`          | oznámení o úspěchu v rohu stránky, samo zmizí po 5 s                                                                                            |
| `StateMessage`   | načítání / chyba / prázdný výsledek                                                                                                             |
| `StatusBadge`    | barevný štítek stavu záznamu v tabulce                                                                                                          |

---

## API

| Metoda   | Cesta                                   | Popis                                                                                                                                                         |
| -------- | --------------------------------------- | ------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| `GET`    | `/api/equipment`                        | seznam – parametry `page`, `pageSize`, `search`, `categoryId`, `status`, `includeDeleted`, `sortBy`, `sortDir`; vrací `{ items, totalCount, page, pageSize }` |
| `GET`    | `/api/equipment/{id}`                   | detail záznamu                                                                                                                                                |
| `POST`   | `/api/equipment`                        | vytvoření – vrací `201 Created` s hlavičkou `Location`                                                                                                        |
| `PUT`    | `/api/equipment/{id}`                   | úprava (v těle `version`)                                                                                                                                     |
| `DELETE` | `/api/equipment/{id}?version=N`         | zrušení (soft delete) – vrací záznam s novou verzí                                                                                                            |
| `POST`   | `/api/equipment/{id}/restore?version=N` | obnovení zrušeného záznamu – vrací záznam s novou verzí                                                                                                       |
| `GET`    | `/api/equipment/next-inventory-number`  | návrh dalšího volného inventárního čísla `{ inventoryNumber }` (`null`, když je řada vyčerpaná)                                                              |
| `GET`    | `/api/equipment/export`                 | CSV export – stejné filtry a řazení jako seznam, bez stránkování                                                                                              |
| `GET`    | `/api/categories`                       | číselník kategorií                                                                                                                                            |

Parametry seznamu (všechny nepovinné): `sortBy` = `InventoryNumber` | `Name` | `Category` | `Status` | `AssignedTo`,
`sortDir` = `Ascending` | `Descending` (velikost písmen nehraje roli), `status` = `InStock` | `Assigned` |
`InRepair` | `Retired`. Výchozí je první stránka po 10 záznamech seřazená podle inventárního čísla;
velikost stránky je omezená na 100 záznamů.

**Chyby** vrací API v jednotném formátu `ProblemDetails` (česká hláška je v `title`):

| Kód   | Kdy                                                                                         |
| ----- | ------------------------------------------------------------------------------------------- |
| `400` | validační chyba – `ValidationProblemDetails` s chybami podle polí (např. `inventoryNumber`) |
| `404` | záznam neexistuje (i neznámá cesta pod `/api`)                                              |
| `409` | záznam mezitím upravil někdo jiný, pokus o zrušení přiděleného vybavení, úprava zrušeného záznamu |
| `500` | neočekávaná chyba (zalogována přes `ILogger`)                                               |

Verzi záznamu uživatel nikdy nezadává – klient si ji pamatuje z načteného záznamu a sám ji posílá zpět.
U úpravy, zrušení i obnovení je **povinná**: požadavek bez verze server odmítne s `400`, aby nešlo kontrolu
souběžné editace obejít.

---

## Klíčová rozhodnutí

### Vlastní result pattern místo výjimek

Validační chyby, nenalezený záznam a konflikt verzí jsou v této aplikaci běžné, očekávané situace
(uživatel zadá chybná data, záznam mezitím změní někdo jiný), ne výjimečné stavy. Managery je proto
nevyhazují jako výjimky, ale **vracejí** `OperationResult<T>` s typem chyby `Validation`, `NotFound`
nebo `Conflict`. Z podpisu metody je tak vidět, že může selhat. Business vrstva chyby nepojmenovává podle HTTP – převod na `400/404/409` dělá až
`ToActionResult()` v API. Výjimky zůstávají jen pro neočekávané chyby, které zachytí
`GlobalExceptionHandler` a vrátí `500`.

Result pattern je napsaný vlastní (bez knihovny) – aplikace potřebuje jen tři typy chyb a chyby
u polí, což je pár desítek řádků kódu, takže knihovna by byla zbytečná závislost.

### Dependency injection

- Každá vrstva si registruje své služby sama přes extension metodu (`AddDataAccess()`, `AddBusiness()`),
  `Program.cs` je jen skládá dohromady.
- Třídy přebírají závislosti přes primary constructor.
- **Repozitáře jsou `Singleton`** – drží data v paměti a zámek, který musí být pro všechny požadavky jeden.
  **Managery jsou `Scoped`** – nová instance pro každý požadavek.

### Ukládání do JSON souborů

- Při startu se data načtou do paměti, dotazy běží nad nimi (`EquipmentQueryBuilder` v DataAccess).
  Data v paměti jsou neměnný seznam (`ImmutableList`), který zápis nahradí novou verzí – čtení proto
  nepotřebuje zámek a nikdy nevidí napůl provedenou změnu.
- Pole `updatedAt` z dodaných dat se zachovává a Business vrstva ho nastavuje při každé změně, aby se
  při přepisu souboru neztratilo. V datovém modelu zadání není, proto se v UI nezobrazuje.
- **Souběžné požadavky:** vytvoření i úprava ověřují jedinečnost inventárního čísla pod stejným zámkem
  (`SemaphoreSlim`), pod kterým ukládají změnu. Zámek chrání jen zápisy. Dva souběžné požadavky
  tak nemohou uložit stejné číslo ke dvěma záznamům. Stav v paměti se aktualizuje až po úspěšném nahrazení souboru.
- **Pád uprostřed zápisu:** data se zapíší nejdřív do dočasného souboru, ten se uloží na disk
  a teprve pak se atomicky přejmenuje přes původní soubor. Soubor tedy nikdy nezůstane napůl zapsaný.
- **Úklid po pádu:** pokud při startu zůstal dočasný soubor po přerušeném zápisu, aplikace to zaloguje
  jako varování a soubor zahodí. Platná data jsou vždy v původním souboru – nedokončená změna nebyla
  uživateli nikdy potvrzena jako uložená.
- Cesta k datovému adresáři je v `appsettings.json` (`Storage:DataDirectory`, výchozí `data` –
  `data/equipment.json` a `data/categories.json` podle zadání). Relativní cesta se počítá od kořene
  aplikace, ne od složky, ze které se spouští `dotnet run`.

### Logování

Logování probíhá přes `ILogger`, úrovně se nastavují v `appsettings.json`:

- **Information** – start aplikace (použitý datový adresář, počet načtených záznamů) a změny dat
  (vytvoření, úprava, zrušení a obnovení s inventárním číslem),
- **Warning** – odmítnuté konflikty verzí, úklid dočasného souboru po pádu, chybějící soubor kategorií,
- **Error** – neočekávané chyby.

### Souběžná editace (optimistic concurrency)

Každý záznam má pole `Version`. Klient při uložení posílá verzi, kterou načetl. Pokud se liší od
uložené, znamená to, že záznam mezitím upravil někdo jiný – server vrátí `409` a uživatel si může
data znovu načíst. Zabraňuje to tomu, aby druhý uživatel tiše přepsal změny prvního starými daty
z formuláře.

Repozitář drží stejný zámek od kontroly verze až po dokončení zápisu. U úpravy pod tímto zámkem
ověří také jedinečnost inventárního čísla.

Manager u úpravy, zrušení i obnovení kontroluje v tomto pořadí: chybějící verze (`400`) → záznam
neexistuje (`404`) → zastaralá verze (`409`) → stav záznamu (zrušený záznam nelze upravit, přidělené
vybavení nelze zrušit – `409`) → validace polí (`400`) → zápis. Zastaralá verze je před kontrolou stavu
schválně: pokud záznam mezitím změnil někdo jiný, hláška o stavu by vycházela ze starých dat, kdežto
„načtěte data znovu“ je správná rada. Pravidla stavu kontroluje manager na záznamu, který si přečetl –
to je bezpečné, protože každá změna mezitím by změnila i verzi a zápis by skončil konfliktem.

Duplicitní inventární číslo vrací `400` s chybou u pole (ne `409`) – uživatel ji opraví přímo ve formuláři.

### Validace na jednom místě

Čistá pravidla polí (formát `INV-0000`, délky, data, cena, pole podmíněná stavem) jsou
v `Common/Validation`. Používá je klient pro okamžitou odezvu i serverový `EquipmentValidator`,
který navíc ověřuje existenci kategorie. Jedinečnost inventárního čísla ověřuje repozitář při zápisu.
Stejně tak pravidla stavu záznamu (`EquipmentStateRules` – zrušený záznam nelze upravit, přidělené
vybavení nelze zrušit) používá klient pro zašedlé akce v tabulce i manager na serveru. Validátor vrací
už normalizované hodnoty s vyplněnými povinnými poli (`ValidEquipmentValues`), takže je zbytek
serveru nemusí znovu kontrolovat. Server je vždy zdrojem pravdy.

### Hledání a řazení v češtině

- Hledání ignoruje velikost písmen i diakritiku („ctecka“ najde „Čtečka“).
- Řazení používá českou kulturu (`cs-CZ`), takže „Ch“ je za „H“ a „Č“ za „C“.
- Jako druhý klíč se vždy řadí podle inventárního čísla, aby bylo pořadí mezi stránkami stabilní.

### „Dnes“

Kontrola „datum pořízení nesmí být v budoucnosti“ závisí na tom, jaký je dnes den – a ten se liší podle
časového pásma. Kdyby server běžel v jiném pásmu než uživatelé (např. v Dockeru nebo cloudu s UTC),
datum „dnes“ by mohlo krátce po půlnoci vyjít jako „zítra“ a projít by validací neprošlo.

- „Dnes“ se proto počítá v **časovém pásmu firmy** nastaveném v `appsettings.json`
  (`Business:TimeZone`, výchozí `Europe/Prague`) – nezávisle na tom, kde server běží.
  Pro firmu v jiné zemi stačí změnit nastavení, kód zůstává stejný.
- Aktuální čas se získává přes `TimeProvider` (v Business vrstvě obalený třídou `BusinessClock`),
  aby šlo v testech nastavit konkrétní „dnešek“ a spolehlivě otestovat hraniční případy.

### Rozhodnutí nad rámec zadání

Zadání tyto situace neřeší, proto jsme zvolili chování, které odpovídá logice evidence:

- **Datum přidělení nesmí být v budoucnosti ani dříve než datum pořízení.** Vychází ze stejné
  logiky jako pravidla zadání pro datum pořízení a záruku – vybavení nelze přidělit dřív, než bylo
  koupeno, ani dopředu. Přiložená data toto pravidlo splňují.
- **Inventární číslo lze změnit.** Zadání vyžaduje jeho formát a jedinečnost, ne neměnnost. Překlep
  v čísle by jinak nešlo opravit; jedinečnost se kontroluje i při úpravě.
- **Zrušený záznam je jen pro čtení.** Zrušené vybavení je vyřazené z evidence, jeho tichá úprava
  by byla matoucí. Popup ho zobrazí včetně data zrušení; upravit ho lze až po obnovení.
- **Návrh dalšího inventárního čísla.** U nového záznamu se předvyplní nejvyšší existující číslo + 1
  (včetně zrušených), aby uživatel nemusel hledat volné číslo. Je to jen návrh – číslo lze přepsat
  a jedinečnost dál ověřuje server při zápisu. Mezery v řadě se nehledají, aby byl návrh předvídatelný.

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
- **Testy** se nedokumentují, jejich název popisuje scénář: `Metoda_Situace_OčekávanýVýsledek`
  (např. `Update_WithStaleVersion_ReturnsConflict`).

Ukázka:

```csharp
namespace EquipmentRegistry.Business.Managers;

/// <summary>
/// Business logic for equipment: validation, business rules, soft delete and optimistic concurrency.
/// </summary>
public class EquipmentManager(
    IEquipmentRepository equipmentRepository,
    EquipmentValidator validator,
    BusinessClock clock,
    ILogger<EquipmentManager> logger) : IEquipmentManager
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
    - filtr a řazení sdílí se seznamem (stejný dotaz do repozitáře, jen bez stránkování),
      exportuje se tedy přesně to, co uživatel vidí – ale všechny stránky,
    - `CsvWriter` řeší escapování, oddělovač `;` a UTF-8 s BOM, aby soubor správně otevřel český Excel.
2. **E2E test hlavního scénáře (Playwright)**
    - aplikace se v testu spustí nad dočasnou kopií dat,
    - scénář: seznam → nový záznam s chybou validace → oprava a uložení → vyhledání → úprava →
      zavření s neuloženými změnami → zrušení → zobrazení zrušených → obnovení; navíc řazení, filtr
      se štítky, stránkování, předvyplněné inventární číslo, zašedlé zrušení přiděleného vybavení
      a zablokování stránky pod otevřeným popupem,
    - test běží v okně 1920×969 (maximalizovaný prohlížeč na Full HD) a ověřuje, že seznam
      ani popup nepotřebují posuvník.

---

## Testy

| Projekt            | Počet | Co testuje                                                                                                                                        |
| ------------------ | ----: | ------------------------------------------------------------------------------------------------------------------------------------------------- |
| `UnitTests`        |   273 | validační pravidla a hraniční hodnoty, helpery, české řazení, hledání bez diakritiky, managery, atomický a souběžný zápis do JSON, kontrolu verze |
| `IntegrationTests` |    37 | celé API přes `WebApplicationFactory` – mimo jiné scénáře z přiložených testovacích dat                                                           |
| `E2ETests`         |     1 | hlavní scénář v reálném prohlížeči (Playwright)                                                                                                   |

Všechny testy procházejí. Unit a integrační testy používají pevně nastavené „dnes“ (3. 12. 2026,
ke kterému jsou připravena testovací data) přes `FakeTimeProvider`, takže výsledek nezávisí na dni
spuštění. E2E test běží s reálným časem a zadává jen data v minulosti.

Kontroly ověřované proti přiloženým datům:

- seznam: 37 aktivních / 40 se zrušenými,
- `search=ctecka` najde „Čtečka čárových kódů“,
- vytvoření `INV-0900` (existuje mezi zrušenými) → `400` s chybou u inventárního čísla,
- zrušení `INV-0034` se starou verzí → `409`, zrušení přiděleného `INV-0001` → `409`,
- obnovení `INV-0036` → `200`,
- velká sada: 949 aktivních záznamů, 95 stránek.

Testy vždy pracují s **dočasnou kopií** dat, původní soubory se nemění. Základní sada pro testy je
uložená zvlášť v `tests/TestData/zakladni-sada/`, takže testy nezávisí na tom, co uživatel změnil
v datech běžící aplikace.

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
10. Revize kvality kódu – filtrování, řazení a stránkování přesunuté z Business do repozitáře,
    sdílená pravidla stavu záznamu, jednotný typ chyb u polí, zjednodušení validace a popupu

---

## Známá omezení a další kroky

- **Jedna instance aplikace.** Zámek pro zápis i data v paměti patří jednomu běžícímu procesu.
  Řešení je kompletní pro jednu instanci, což odpovídá zadání. Pro běh ve více instancích je
  správnou cestou databáze, na kterou je aplikace díky repozitářům připravená.
- **Celý soubor se přepisuje při každé změně.** S rostoucím objemem dat roste i doba každého zápisu
  a paměť, ve které jsou data drženy. Pro velké objemy je řešením databáze (díky repozitářům bez
  zásahu do zbytku aplikace).
- **Jedno časové pásmo pro celou aplikaci.** „Dnes“ se počítá v časovém pásmu firmy z konfigurace.
  Pokud by aplikaci používali současně lidé v různých časových pásmech, dalším krokem by bylo
  počítat „dnes“ podle časového pásma konkrétního uživatele (posílaného z prohlížeče).
- **„Dnes“ na klientu podle prohlížeče.** Klientská validace bere dnešní datum z počítače uživatele,
  server z časového pásma firmy. Pokud má počítač uživatele jiné časové pásmo než firma, mohou se
  kontroly kolem půlnoci lišit: když je u uživatele ještě „včera“, klient odmítne datum, které je
  ve firmě už dnešní, a formulář neodešle; v opačném případě klient datum pustí a odmítne ho server.
  U uživatelů ve stejném časovém pásmu jako firma rozdíl nevzniká.
- **Poškozený požadavek vrací anglickou hlášku.** Neplatné JSON tělo nebo hodnota nečitelného typu
  (např. text místo čísla) skončí standardní odpovědí ASP.NET `400` s anglickým textem. Klient takový
  požadavek nikdy nepošle, proto se tyto hlášky nepřekládají.
- **Klient se servíruje v prostředí Development nebo z publikovaného výstupu.** `dotnet run` používá
  launch profil s prostředím Development, takže vše funguje. Při spuštění v prostředí Production bez
  `dotnet publish` by statické soubory klienta (z odkazovaného projektu) nebyly k dispozici.
- **CSV export neošetřuje vzorce.** Hodnota začínající `=`, `+`, `-` nebo `@` se v Excelu může
  vyhodnotit jako vzorec. Pro interní aplikaci jsme to nechali, dalším krokem by bylo takové hodnoty
  v `CsvWriter` prefixovat apostrofem.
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
