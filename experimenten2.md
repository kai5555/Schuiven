# Experimenten en verslag: opdracht 2

Dit verslag beschrijft hoe ik werelden laat oplossen en genereren, en welke experimenten ik daarbij heb gedaan. Elk experiment volgt hetzelfde patroon als in opdracht 1: wat ik heb ingesteld, wat ik zag (met een screenshot of tabel) en hoe ik dat verklaar. Alle screenshots staan in `docs/experimenten2/`, de gegenereerde werelden als JSON in `docs/experimenten2/werelden/`. Die bestanden kan je in het tabblad Solver of in Project1 laden en spelen.

De experimenten hebben een code: **S** voor solvers, **M** voor geheugen en **G** voor generators. Tenzij anders vermeld gebruiken de generatorexperimenten **seed 42**, zodat ze eerlijk te vergelijken zijn: met dezelfde seed maakt een generator exact dezelfde keuzes.

---

## 1. Algemene beschrijving

### 1.1 Wat de toepassing doet

`Project2` is een dashboard met twee tabbladen.

- **Solver.** Kies een wereld (uit MongoDB, uit het lokale bestand of uit een bewaard bestand met gegenereerde werelden), een solver en een grens (maximaal aantal bekeken toestanden en maximale rekentijd). Het resultaat toont de rekentijd, het aantal bekeken en bewaarde toestanden, het toegewezen geheugen en de lengte van de oplossing. De oplossing kan je zet per zet of automatisch afspelen in dezelfde 3D-weergave als in opdracht 1.
- **Generator.** Kies een generator, stel zijn parameters en de gewichten van de evaluatiefunctie in met schuifbalken, en start. Elke start is een aparte run met een eigen vooruitgang (beoordeelde werelden, herstart of temperatuur, huidige en beste score, verstreken tijd), een eigen grafiek en een eigen Stop-knop. Meerdere runs lopen tegelijk. Gevonden werelden komen in een overzicht met score, meetwaarden, generator en instellingen. Van daaruit kan je een wereld openen in de solver, of bewaren in een bestand.

Als extra kan `Project1`, het 3D-spel van opdracht 1, bewaarde werelden laden en spelen met de pijltjestoetsen.

![Instellingen van de generator](docs/experimenten2/dashboard-instellingen.png)

*Figuur 1: Het tabblad Generator: generator kiezen, parameters en gewichten instellen met schuifbalken.*

### 1.2 Opbouw van de solution

| Project | Inhoud | Afhankelijk van |
| --- | --- | --- |
| `Schuiven.Game` | Spelregels van opdracht 1 (`World`, `WorldParser`, `GameSession`, ...) | niets |
| `Schuiven.Data` | Werelden laden uit MongoDB of uit een JSON-bestand, en bewaren in een JSON-bestand | `Schuiven.Game` |
| `Schuiven.Solving` | `SolverState`, `SolverGrid`, BFS, A* en de heuristieken | `Schuiven.Game` |
| `Schuiven.Generation` | `Candidate`, buurfunctie, evaluatiefunctie, hill climbing en simulated annealing | `Schuiven.Game`, `Schuiven.Solving` |
| `Schuiven.Wpf` | Gedeelde WPF-code: 3D-weergave, thema's, MVVM-basisklassen, bestandsdialoog, cultuur | `Schuiven.Game` |
| `Project1` | Het spel van opdracht 1 | `Schuiven.Game`, `Schuiven.Data`, `Schuiven.Wpf` |
| `Project2` | Het dashboard | alle libraries hierboven |
| `*.Tests` | xUnit-testen voor `Game`, `Solving` en `Generation` | het geteste project |

De solvers en generators staan in een eigen project, zonder WPF en los van de spellogica. `Schuiven.Solving` en `Schuiven.Generation` zijn gewone .NET-libraries (`net10.0`, niet `net10.0-windows`), dus de compiler laat daar geen WPF-type toe.

Ik heb de 3D-weergave uit `Project1` naar `Schuiven.Wpf` verhuisd. Zo gebruiken beide toepassingen dezelfde code om een wereld te tekenen en te animeren, zonder kopie.

### 1.3 Uitwisselbaarheid en dependency injection

Alles wat uitwisselbaar moet zijn, zit achter een interface:

| Interface | Implementaties |
| --- | --- |
| `ISolver` | `BfsSolver`, `AStarSolver` |
| `IHeuristic` | `ColumnDistanceHeuristic`, `WallDistanceHeuristic` |
| `IEvaluator` | `DifficultyEvaluator` |
| `INeighbourhood` | `ChangeOneCellNeighbourhood` |
| `IGenerator` / `IGeneratorFactory` | hill climbing, simulated annealing |
| `IFileDialogService` | `FileDialogService` (Opslaan- en Openen-venster) |
| `IWorldLoader` | `WorldLoader` (databank, met het lokale bestand als terugval) |
| `IWorldRenderer`, `IAnimatedPieces` | `WorldRenderer`, `AnimatedPieces` (de 3D-weergave) |

Elke klasse vraagt haar afhankelijkheden via de constructor, als interface. Ze worden op 1 plaats samengesteld, in `App.xaml.cs`, met een DI-container (`Microsoft.Extensions.DependencyInjection`). Per interface registreer ik welke klasse erbij hoort; de container leest de constructors en maakt alles in de juiste volgorde aan. Wat een instelling nodig heeft (de connection string, de grens van de evaluatie) of twee implementaties van dezelfde interface combineert (de online en de lokale werelden), wordt met een fabrieksfunctie geregistreerd. Met `ValidateOnBuild` faalt een ontbrekende registratie meteen bij het opstarten in plaats van later in de toepassing. In een eerste versie maakte `App.xaml.cs` alle objecten zelf aan met `new` (manuele dependency injection); de constructors van de klassen zijn bij de overstap naar de container niet veranderd, alleen het samenstellen. Het dashboard kent alleen de interfaces: alle `ISolver`- en `IGeneratorFactory`-registraties komen als `IEnumerable` binnen, dus een nieuwe solver of generator is 1 regel in `App.xaml.cs`. Een generator beschrijft zelf zijn instellingen als een lijst `GeneratorParameter`-objecten (naam, uitleg, standaardwaarde, minimum, maximum) en het dashboard toont die met een `ItemsControl` als schuifbalken, welke generator het ook is. Simulated annealing toevoegen was daardoor een nieuwe factory en 1 registratie, zonder aanpassing aan de XAML.

### 1.4 Reageren en stoppen

Een solver of generator draait met `Task.Run` op een achtergrondthread. Elke run heeft een eigen `CancellationTokenSource`; de Stop-knop annuleert die, en de solver of generator controleert het token in zijn lus. Een gestopte generator geeft de beste wereld tot dan terug. De vooruitgang komt via `Progress<T>`, dat op de UI-thread gemaakt is en daarom zijn meldingen ook daar aflevert. Het dashboard blijft zo altijd bruikbaar, en de toepassing kan op elk moment gesloten worden (de threads van `Task.Run` zijn achtergrondthreads).

### 1.5 Unit-testen

Alle testen slagen (73 in `Schuiven.Solving.Tests`, 36 in `Schuiven.Generation.Tests`, plus die van opdracht 1).

- **`SolverContractTests`** is een abstracte klasse met de gevallen die elke solver moet doorstaan: doel al bereikt, kortste weg, rond een muur, een doos duwen, omlopen in plaats van twee dozen tegelijk te duwen, een ingesloten speler en een doos vast tegen de rand (geen oplossing), grens bereikt (`LimitReached` en niet `NoSolution`), annuleren en de geheugenmeting. Drie subklassen draaien ze voor BFS en beide A*-varianten. Een nieuwe solver krijgt alle testen met 1 klasse van drie regels.
- **`DatabaseWorldsTests`** lost elke databankwereld op (1 testgeval per wereld) en speelt de oplossing af op het echte spel: geen enkele zet mag geweigerd worden en de wereld moet gewonnen zijn. Ze controleert ook dat A* even korte oplossingen vindt als BFS en dat elke solver "Onoplosbaar" als onoplosbaar herkent. De werelden komen uit een JSON-export van de collectie, zodat de testen zonder internet draaien.
- **`DifficultyEvaluatorTests`** controleert de score van gekende werelden. Een nep-solver met een vaste oplossing laat toe de score exact na te rekenen (bv. 1 × 4 + 3 × 2 + 10 × log10(100) = 30).
- **`HillClimbingGeneratorTests`** en **`SimulatedAnnealingGeneratorTests`** controleren dat een gegenereerde wereld oplosbaar is, dat dezelfde seed dezelfde wereld geeft, dat de beste score nooit daalt, dat stoppen werkt, dat de instellingen uit het dashboard gebruikt worden en binnen hun grenzen blijven, het geometrisch afkoelen en dat simulated annealing nooit een onoplosbare wereld aanvaardt zodra de huidige wereld oplosbaar is.
- **`SavedWorldsTests`** en **`WorldDefinitionTests`** controleren dat een bewaarde wereld identiek terug geladen wordt en dat beschadigde werelden geweigerd worden.

### 1.6 Andere experimenten en keuzes

- **Bewaren en laden.** Gevonden werelden worden bewaard in hetzelfde JSON-formaat als `Levels/worlds.json` (sleutels `name`, `order`, `length`, `width`, `map`). Daardoor leest dezelfde `FileWorldRepository` uit opdracht 1 ze zonder extra code terug, in Project2 en in Project1. Een eerste versie liet een geldig JSON-bestand zonder werelden (bv. `[{"x": 1}]`) door, met een wereld zonder kaart die bij het tekenen zou crashen. Daarom controleert `WorldDefinition.IsValid()` nu elke wereld: `width` rijen van elk `length` vakjes. Mijn eerste versie van die controle vergeleek de lengte van de tekst met `length × width` en keurde zo mijn eigen bestand af: de kaart bevat een regeleinde na elke rij (144 vakjes + 8 regeleindes = 152 tekens). Dat is de enige toevoeging aan het model van opdracht 1.

  | Bestand | Melding |
  | --- | --- |
  | Eigen bewaard bestand | "2 wereld(en) geladen uit ..." |
  | `[{"x": 1}]` | "... bevat geen geldige werelden" |
  | Een `.url`-bestand (geen JSON) | "... is geen geldig wereldenbestand" |

  ![Gegenereerde werelden geladen in het tabblad Solver](docs/experimenten2/laden-ok.png)

  *Figuur 2: Bewaren en laden: twee gegenereerde werelden geladen uit een bestand in het tabblad Solver.*
  ![Een gegenereerde wereld gespeeld en gewonnen in Project1](docs/experimenten2/project1-gegenereerd.png)

  *Figuur 3: Bewaren en laden: een gegenereerde wereld gespeeld en gewonnen in Project1.*

- **Getallen in Nederlandse opmaak.** Tekst die in C# opgebouwd wordt (`$"{x:N0}"`) volgt de regio-instelling van Windows, maar WPF-bindings met `StringFormat` gebruiken altijd en-US. Op mijn laptop gaf dat `387,538` in de solver en `127,6` in de tabel. `UiCulture.Apply()` zet nu voor beide toepassingen `nl-BE`, voor C# (`CultureInfo.CurrentCulture`) en voor WPF (`FrameworkElement.LanguageProperty.OverrideMetadata`). De eerste versie riep dat aan in `OnStartup`, een `async void`-methode. Resultaat: de tabel was juist, maar de solver niet. Sinds .NET 4.6 reist `CurrentCulture` mee in de *execution context*, en een wijziging binnen een async methode wordt teruggedraaid zodra die methode terugkeert naar haar aanroeper. De oproep staat nu in de constructor van `App`, die synchroon is.

  ![Halve opmaak: de tabel is juist (127,6), de tekst nog niet (3,065)](docs/experimenten2/opmaak-async-generator.png)

  *Figuur 4: Nederlandse opmaak, eerste versie: de tabel is juist (127,6), de tekst erboven nog niet (3,065 en 127.6).*

- **Geheugen meten.** Zie hoofdstuk 3.3.
- **Een grafiek per run.** Zie hoofdstuk 5.4. De grafiek is een eigen `FrameworkElement` dat zijn lijnen in `OnRender` tekent, zonder bibliotheek.

---

## 2. Model en toestandsvoorstelling

### 2.1 Het model van opdracht 1 hergebruiken

Ik heb het model (`Schuiven.Game`) niet aangepast voor de solver, maar een **omzetfunctie** gebruikt: `SolverGrid` leest 1 keer een `World` uit en zet die om naar een voorstelling die geschikt is om te zoeken. De spelregels staan daardoor twee keer in code (`World.TryMove` en `SolverGrid.TryMove`), maar de testen bewaken dat ze gelijk zijn: elke oplossing van de solver wordt afgespeeld op het echte `World`, en geen enkele zet mag geweigerd worden.

Waarom niet gewoon `World` gebruiken? `World` is een klasse met een lijst dozen, gemaakt om 1 spel te spelen. Een solver maakt miljoenen toestanden aan, bewaart ze in een `Dictionary` en vergelijkt ze. Met `World` zou elke toestand een kopie van een object met een lijst vragen, en vergelijken of hashen zou door die lijst moeten lopen.

### 2.2 Een compacte toestand

Een wereld bestaat uit een vast deel (grootte en muren) en een veranderlijk deel (speler en dozen). `SolverGrid` houdt het vaste deel bij, 1 keer per wereld. Een toestand is alleen het veranderlijke deel:

```csharp
public readonly record struct SolverState(int Player, ulong Boxes0, ulong Boxes1, ulong Boxes2)
```

- **Vakjes als nummers.** Elk vakje krijgt een nummer `rij × kolommen + kolom` (0 tot 143 voor 16 × 9).
- **Dozen als bitmasker.** Bit *n* staat aan als er een doos op vakje *n* staat. Drie `ulong`'s geven 192 bits, genoeg voor 144 vakjes. Een doos verschuiven is twee bits omdraaien met XOR.
- **32 bytes per toestand**, een `int` en drie `ulong`'s, zonder verwijzingen naar andere objecten.
- **Vergelijken en hashen.** Een `record struct` genereert `Equals` en `GetHashCode` over alle velden. Twee toestanden vergelijken is vier getallen vergelijken; een lijst dozen overlopen of sorteren is niet nodig. Omdat het een `struct` is, staat een toestand rechtstreeks in de arrays van `Dictionary` en `Queue`, zonder aparte heap-allocatie per toestand.
- **Doeltest** in 1 bewerking: `Player % Columns == Columns - 1`.

### 2.3 Voorstelling van een wereld voor de generator

De generator werkt op een `Candidate`: een onveranderlijk rooster van 16 × 9 vakjes, elk `Empty`, `Wall` of `Box`. De speler staat altijd op vakje 0, linksboven. `With(index, cell)` geeft een nieuwe kandidaat met 1 vakje anders, zonder het origineel te wijzigen; zo kan een generator vrij buren proberen. `ToWorld()` zet een kandidaat om naar een gewone `World` (via `WorldParser`, dezelfde code als bij het laden), zodat de evaluatie dezelfde solver gebruikt als het tabblad Solver.

---

## 3. Solvers

### 3.1 De algoritmes

- **BFS** (breadth-first search) bekijkt eerst alle toestanden op 1 zet, dan op 2 zetten, enzovoort. Omdat elke zet even veel kost, is de eerste oplossing die BFS vindt de kortste. Eén `Dictionary` dient tegelijk als lijst bezochte toestanden (zo wordt elke toestand maar 1 keer bekeken) en als weg terug: per toestand de vorige toestand en de zet.
- **A\*** ordent de wachtrij (`PriorityQueue`) op *f = g + h*: het aantal zetten tot nu toe plus een schatting van de zetten die nog nodig zijn. Zolang de schatting nooit te hoog is, is de eerste oplossing die uit de wachtrij komt nog altijd de kortste. Bij een gelijke *f* gaat de toestand met de meeste zetten voor, omdat die dichter bij het doel ligt.
- **Heuristiek 1, kolommen tot het doel:** `Columns − 1 − kolom van de speler`. Een zet verschuift de speler hoogstens 1 kolom, dus deze schatting is nooit te hoog.
- **Heuristiek 2, loopafstand rond de muren:** 1 BFS achteruit vanuit de doelkolom over alle vakjes zonder muur, dozen genegeerd, 1 keer per wereld. Dozen kunnen een weg alleen langer maken, dus ook deze schatting is nooit te hoog. Ze is wel altijd minstens zo hoog als de eerste, dus beter.

Elke solver stopt bij een grens (aantal bekeken toestanden of rekentijd) en geeft dan `LimitReached` terug, niet `NoSolution`: er kan dan nog een oplossing bestaan. `NoSolution` betekent dat alle bereikbare toestanden geprobeerd zijn.

### 3.2 Rekentijd, bekeken toestanden en lengte (S1, S2, S3)

Gemeten met `DatabaseWorldsTests` op alle oplosbare databankwerelden. De rekentijd komt uit de `Stopwatch` van de solver, zonder het inlezen van de wereld.

| Wereld | Zetten | BFS toestanden | A* kolommen | A* loopafstand | BFS (ms) | A* kolommen (ms) | A* loopafstand (ms) |
| --- | --- | --- | --- | --- | --- | --- | --- |
| AP | 19 | 692 745 | 292 | 292 | 826,4 | 0,3 | 0,3 |
| Overvol | 39 | 811 031 | 93 102 | 93 199 | 615,1 | 122,5 | 114,7 |
| Pakhuis | 28 | 387 538 | 12 527 | 323 | 363,1 | 22,5 | 0,3 |
| Dozenzee | 72 | 433 448 | 260 824 | 248 803 | 260,7 | 316,6 | 312,6 |
| Twee muren | 21 | 24 751 | 72 | 72 | 23,7 | 0,2 | 0,2 |
| Twee dozen | 19 | 2 862 | 41 | 35 | 3,2 | 0,1 | 0,1 |
| Omweg | 38 | 1 993 | 464 | 383 | 1,4 | 0,7 | 0,6 |
| Eerste doos | 19 | 617 | 41 | 35 | 0,6 | 0,1 | 0,1 |
| Sluis | 37 | 603 | 349 | 135 | 0,6 | 0,4 | 0,2 |
| Doolhof | 27 | 111 | 75 | 46 | 0,1 | 0,1 | 0,1 |
| Kennismaking | 15 | 91 | 16 | 16 | 0,1 | 0,0 | 0,1 |

![Testuitvoer: BFS lost alle databankwerelden op](docs/experimenten2/s1-bfs-testen.png)

*Figuur 5: S1: testuitvoer, BFS lost alle databankwerelden op.*
![Testuitvoer: A* vindt overal even korte oplossingen als BFS](docs/experimenten2/s2-s3-astar-testen.png)

*Figuur 6: S2 en S3: testuitvoer, A\* vindt overal even korte oplossingen als BFS.*

**Bespreking**

- **Overal dezelfde lengte.** Beide heuristieken schatten nooit te hoog, dus A* blijft optimaal. De test controleert dat per wereld.
- **BFS haalt ongeveer 1 miljoen toestanden per seconde**, dus zijn rekentijd volgt het aantal toestanden.
- **Het aantal dozen voorspelt het werk niet.** Omweg (41 dozen) kost BFS 1 993 toestanden, Pakhuis (8 dozen) 387 538. Wat telt, is hoeveel verschillende duwen mogelijk zijn voor de speler het doel haalt. De lengte voorspelt het ook niet: Dozenzee heeft de langste oplossing (72 zetten) maar minder toestanden dan Overvol (39 zetten), omdat de dozen er zo dicht staan dat er weinig keuze is.
- **Open werelden: A\* wint enorm.** AP gaat van 692 745 naar 292 toestanden. A* volgt het vrije pad naar rechts in plaats van eerst alle duwen in de buurt te proberen. Kennismaking: 16 toestanden = 15 zetten + de start, dus A* gaat rechtstreeks naar het doel.
- **Muren: de loopafstand wint.** In Pakhuis, met lange muren en smalle doorgangen, trekt "kolommen tellen" A* recht tegen een muur aan. De loopafstand kent de doorgangen: van 12 527 naar 323 toestanden. Ook Sluis en Doolhof winnen.
- **Dozen: A\* verliest.** In Dozenzee komt de omweg door dozen, en die negeren beide heuristieken. A* bekijkt 40 % minder toestanden dan BFS, maar is toch 21 % trager, omdat een toestand bij A* ongeveer 1,3 µs kost tegenover 0,64 µs bij BFS (priority queue, een extra `HashSet`, de kost per toestand bijhouden).
- **Een betere schatting garandeert niet altijd minder werk.** In Overvol bekijkt de loopafstand 97 toestanden meer dan de kolommen (0,1 %). Bij gelijke *f*-waarden haalt de priority queue de toestanden in een andere volgorde op.

### 3.3 Geheugengebruik (M1)

Elke solver meet twee dingen:

- **Bewaarde toestanden:** de grootte van de dictionary met alle bereikte toestanden, dus de bekeken toestanden plus die nog in de wachtrij staan.
- **Toegewezen geheugen:** `GC.GetAllocatedBytesForCurrentThread()` voor en na het zoeken. Dat telt per thread, zodat parallel lopende testen of generators elkaar niet storen.

Toegewezen is niet hetzelfde als tegelijk in gebruik: een volle `Dictionary` maakt een ongeveer dubbel zo grote array en laat de oude achter voor de garbage collector. Daarom meet ik ook de bewaarde toestanden, die niet van de interne werking van .NET afhangen.

| Wereld | BFS bewaard | BFS MB | A* kolommen bewaard | A* kolommen MB | A* loopafstand bewaard | A* loopafstand MB |
| --- | --- | --- | --- | --- | --- | --- |
| AP | 1 530 717 | 511,6 | 740 | 0,2 | 740 | 0,2 |
| Overvol | 1 012 311 | 231,8 | 134 339 | 41,8 | 134 438 | 41,8 |
| Pakhuis | 567 293 | 120,1 | 22 292 | 8,3 | 661 | 0,2 |
| Dozenzee | 479 120 | 108,1 | 292 510 | 81,5 | 281 832 | 81,5 |
| Twee muren | 51 955 | 13,6 | 133 | 0,0 | 133 | 0,0 |
| Twee dozen | 4 839 | 1,4 | 63 | 0,0 | 90 | 0,0 |
| Omweg | 2 471 | 0,6 | 645 | 0,2 | 542 | 0,2 |
| Eerste doos | 884 | 0,2 | 63 | 0,0 | 88 | 0,0 |
| Sluis | 673 | 0,1 | 398 | 0,1 | 156 | 0,0 |
| Doolhof | 122 | 0,0 | 81 | 0,0 | 54 | 0,0 |
| Kennismaking | 99 | 0,0 | 30 | 0,0 | 30 | 0,0 |

Geheugen per bewaarde toestand (toegewezen bytes gedeeld door bewaarde toestanden), alleen waar een solver minstens tienduizenden toestanden bewaart. Bij weinig toestanden is de deling onbetrouwbaar: het geheugen is afgerond op 0,1 MB en een vast deel (het rooster, de afstandstabel van de heuristiek, de beginarrays van de dictionary en de wachtrij) hangt niet af van het aantal toestanden. Daarom staat er een streepje bij A* in AP (740 toestanden) en bij A* met loopafstand in Pakhuis (661).

| Wereld | BFS | A* kolommen | A* loopafstand |
| --- | --- | --- | --- |
| AP | ≈ 350 B | – | – |
| Pakhuis | ≈ 222 B | ≈ 390 B | – |
| Overvol | ≈ 240 B | ≈ 326 B | ≈ 326 B |
| Dozenzee | ≈ 237 B | ≈ 292 B | ≈ 303 B |

![AP met BFS: 1.530.717 toestanden bewaard, 511,6 MB](docs/experimenten2/m1-ap-bfs.png)

*Figuur 7: M1: AP met BFS, 1.530.717 toestanden bewaard, 511,6 MB toegewezen.*
![AP met A* (loopafstand): 740 toestanden bewaard, 0,2 MB](docs/experimenten2/m1-ap-astar-muren.png)

*Figuur 8: M1: AP met A\* (loopafstand), 740 toestanden bewaard, 0,2 MB toegewezen.*

**Bespreking**

- **BFS bewaart veel meer dan het bekijkt.** Bij AP heeft BFS 692 745 toestanden bekeken, maar 1 530 717 bewaard. Toen het doel gevonden werd, stond dus meer dan de helft van het geheugen in de wachtrij: toestanden die gevonden maar nooit bekeken zijn. De rand van een breedte-eerst zoektocht groeit met elke stap.
- **A\* gebruikt meer geheugen per toestand**, ongeveer 1,2 tot 1,8 keer zoveel. Een toestand staat bij A* in drie structuren: de dictionary met de beste kost en de weg terug, de set van al uitgewerkte toestanden, en de priority queue (soms meer dan eens). BFS heeft 1 dictionary en een gewone queue.
- **Toch wint A\* ruim in totaal**, omdat het veel minder toestanden bewaart: bij AP 0,2 MB tegenover 511,6 MB. Bij Dozenzee, waar de heuristiek weinig helpt, is het verschil klein (81,5 tegenover 108,1 MB).
- **De bytes per toestand schommelen** (bij BFS 222 tot 350 B), omdat een dictionary in sprongen groeit. AP valt net na een vergroting.
- **Gevolg voor de grens.** Met de standaardgrens van 1 000 000 bekeken toestanden kan BFS ongeveer 2 miljoen toestanden bewaren, dus enkele honderden MB. Daarom is het aantal toestanden een zinvolle grens, naast de rekentijd.
- **Herhaalbaar.** In de app gaf AP exact dezelfde aantallen en hetzelfde geheugen als in de test, maar een andere rekentijd (BFS 828 ms tegenover 681 ms): de JIT-compiler bij de eerste oproep en wat de pc nog doet. Om solvers te vergelijken is het aantal toestanden een betere maat dan de tijd.

### 3.4 Een onoplosbare wereld herkennen (S4)

| Solver | Uitkomst | Bekeken toestanden | Rekentijd (ms) |
| --- | --- | --- | --- |
| BFS | `NoSolution` | 27 997 | 30,4 |
| A* (kolommen) | `NoSolution` | 27 997 | 33,6 |
| A* (loopafstand) | `NoSolution` | 27 997 | 33,4 |

![Testuitvoer: alle drie de solvers herkennen "Onoplosbaar"](docs/experimenten2/s4-testuitvoer.png)

*Figuur 9: S4: testuitvoer, alle drie de solvers herkennen "Onoplosbaar" na 27 997 toestanden.*
![De melding in het tabblad Solver](docs/experimenten2/s4-app.png)

*Figuur 10: S4: de melding voor "Onoplosbaar" in het tabblad Solver.*

In "Onoplosbaar" zit de speler linksboven opgesloten. De twee dozen in de afsluitende rij helpen niet: onder de ene staat nog een doos (twee tegelijk duwen mag niet), en boven de andere staat een muur (de speler kan er niet achter gaan staan).

- **Bewijzen kost altijd alles.** Om te weten dat er geen oplossing is, moet elke solver elke bereikbare toestand geprobeerd hebben. De volgorde maakt dan niet uit, dus komen alle drie op hetzelfde aantal. Een heuristiek helpt niet om onoplosbaarheid sneller vast te stellen; A* is hier zelfs iets trager door zijn hogere kost per toestand.
- **De test eist `NoSolution`, niet `LimitReached`:** stoppen aan de grens is geen bewijs.

### 3.5 Besluit over de solvers

A* met de loopafstand rond de muren is de beste keuze voor dit spel: altijd een kortste oplossing, en in werelden met muren honderden tot duizenden keren minder toestanden en geheugen dan BFS. Alleen waar dozen de omweg veroorzaken, wint BFS door zijn lagere kost per toestand. Daarom gebruikt de generator A* met de loopafstand om duizenden kandidaten te beoordelen.

---

## 4. Evaluatiefunctie

### 4.1 Hoe ik moeilijkheid meet

De evaluatie lost elke kandidaat op met A* (loopafstand), met een grens van 200 000 toestanden of 2 seconden. Lukt dat niet, dan is de score **0**: een gegenereerde wereld moet oplosbaar zijn. Anders komt de score uit zes meetwaarden, die ik uit de oplossing haal door ze af te spelen op het echte spel:

| Meetwaarde | Wat ze meet |
| --- | --- |
| Zetten | Lengte van de kortste oplossing |
| Duwen | Aantal zetten in de oplossing die een doos duwen |
| Zoekwerk | log10 van het aantal toestanden dat de solver nodig had |
| Verschillende geduwde dozen | Hoeveel verschillende dozen de oplossing minstens 1 keer duwt |
| Omweg | Zetten in de oplossing min de kortste wandeling rond de muren zonder dozen: hoeveel langer de dozen de weg maken |
| Ongebruikte dozen | Dozen in de wereld die de oplossing nooit duwt: rommel |

Het zoekwerk is logaritmisch, omdat het aantal toestanden over vele grootteordes gaat (van 100 tot 200 000). De gewichten zijn instelbaar in het dashboard, zodat ik alternatieven kon vergelijken zonder de code aan te passen.

### 4.2 Van eerste versie tot eindkeuze

Ik ben vertrokken van drie meetwaarden en heb na elk experiment bijgestuurd wat het zwakste punt bleek. Alle runs gebruiken hill climbing (10 herstarts, 100 buren per stap, 20 % muren en 10 % dozen in de startwereld) en, vanaf G2, seed 42. In G1 bestonden de meetwaarden "verschillende dozen" en "omweg" nog niet; de omweg is daar geschat als zetten min 15 kolommen. De scores zijn tussen verschillende formules niet te vergelijken, de meetwaarden wel.

| Run | Gewichten (zetten / duwen / zoekwerk / dozen / omweg / ongebruikt) | Zetten | Duwen | Geduwde dozen | Omweg | Toestanden | Dozen in de wereld | Probleem dat de run toonde |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| G1 | 1 / 3 / 10 / – / – / – | 24 | 19 | – | ≈ 9 | 3 415 | – | 19 duwen in 24 zetten: 1 doos voortduwen levert de helft van de score |
| G2 | 1 / 3 / 10 / 0 / 0 / 0 | 35 | 19 | 7 | 12 | 165 365 | – | Duwen leveren nog 40 % |
| G3 | 1 / 0 / 10 / 0 / 0 / 0 | 44 | 11 | 8 | 22 | 197 647 | – | Langere weg, maar zoekwerk zit tegen de grens; 12 keer trager |
| G4 | 1 / 0 / 10 / 10 / 3 / 0 | 47 | 28 | 19 | 24 | 197 677 | – | "Verschillende dozen" levert 52 % van de score |
| G9 | 1 / 1 / 10 / 3 / 2 / 0 | 43 | 21 | 14 | 26 | 185 872 | 36 | In evenwicht, maar 61 % van de dozen wordt nooit geduwd |
| G10 | idem, startwereld 10 % / 5 % | 23 | 15 | 6 | 8 | 52 809 | 22 | Snel, maar makkelijk; nog altijd 73 % ongebruikte dozen |
| **G11** | **1 / 1 / 10 / 3 / 2 / 3** | **51** | **25** | **17** | **34** | **197 104** | **22** | **Nog 5 ongebruikte dozen (23 %)** |

![G1: de eerste versie, een wereld vol dozen die je gewoon voortduwt](docs/experimenten2/g1-wereld.png)

*Figuur 11: G1: de beste wereld met de eerste evaluatiefunctie (1 / 3 / 10): vol dozen die je gewoon voortduwt.*

**G1, de eerste versie** (zetten + 3 × duwen + 10 × zoekwerk). Bijna elke zet is een duw: de generator zet dozen op de kortste weg en de speler duwt ze voor zich uit. Dat zijn veel duwen, maar geen moeilijke keuzes. Een vroegere run (G1b, score 132) was op dezelfde manier vol maar makkelijk: A* loste ze op in 2 ms en 1 639 toestanden.

**G2 tot G4: 1 meetwaarde zwaarder of lichter.** Zonder punten voor duwen (G3) zoekt de generator lange omwegen (44 zetten, 22 omweg). Daarbij botst hij op een tweede probleem: het zoekwerk zit vlak onder de grens van 200 000, want daarboven geeft de solver `LimitReached` en wordt de score 0. Het zoekwerk kan dus nooit meer dan 10 × log10(200 000) ≈ 53 punten opleveren. Bovendien kosten zulke kandidaten honderdduizenden toestanden om te beoordelen, waardoor G3 12 keer trager was dan G2 (9 tegenover 68 werelden per seconde). In G4 belonen twee nieuwe meetwaarden verschillende dozen (10) en omweg (3). De weg wordt de langste tot dan toe, maar de dozen leveren nu de helft van de score.

![G4: verschillende dozen (gewicht 10) leveren de helft van de score](docs/experimenten2/g4-wereld.png)

*Figuur 12: G4: de beste wereld met gewichten 1 / 0 / 10 / 10 / 3: verschillende dozen leveren de helft van de score.*

**De les van G1 tot G4: elke meetwaarde met een hoog gewicht wordt uitgebuit.** Wat je beloont, krijg je, ook als het niet echt moeilijk is. Een beter zoekalgoritme maakt dat alleen erger: in G7 vond simulated annealing met dezelfde gewichten nog meer dozen (24, goed voor 56 % van de score).

**G9: gewichten in evenwicht.** Ik heb de gewichten gekozen op basis van de typische waarden uit G2 tot G4, zodat elke meetwaarde ongeveer evenveel kan opleveren:

| Meetwaarde | Typisch | Gewicht | Levert op |
| --- | --- | --- | --- |
| Zetten | 35–47 | 1 | 35–47 |
| Duwen | 11–28 | 1 | 11–28 |
| Zoekwerk | ≈ 5,3 | 10 | ≈ 53 |
| Verschillende dozen | 7–19 | 3 | 21–57 |
| Omweg | 12–24 | 2 | 24–48 |

Dat werkte: geen enkele meetwaarde haalde meer dan 25 % van de score. Maar de generator voegt zelf dozen toe. In de gevonden wereld, geopend in het tabblad Solver, telde ik 36 dozen; de oplossing duwt er 14, dus 22 worden nooit geduwd. Een minder volle startwereld (G10) loste dat niet op: van ongeveer 7 dozen bij de start naar 22 op het einde, waarvan 16 ongebruikt. Elke extra doos kan de oplossing een beetje langer maken, en niets houdt de generator tegen.

![G9: in evenwicht, maar vol overbodige dozen](docs/experimenten2/g9-wereld.png)

*Figuur 13: G9: de beste wereld met gewichten in evenwicht (1 / 1 / 10 / 3 / 2): 36 dozen, waarvan 22 nooit geduwd.*

**G11: strafpunten voor ongebruikte dozen.** Een zesde meetwaarde wordt van de score afgetrokken, met gewicht 3, gelijk aan de beloning per geduwde doos. Een doos die de oplossing gebruikt levert dan +3 op, een overbodige doos kost −3. Met een strafterm kan de score van een oplosbare wereld onder 0 zakken, de score van een onoplosbare wereld. De generator zou dan een onoplosbare wereld verkiezen. Daarom krijgt een oplosbare wereld altijd minstens 0,1 (getest in `Penalty_NeverDropsASolvableWorldToZero`).

| Meetwaarde | G9 (zonder straf) | G11 (straf 3) |
| --- | --- | --- |
| Dozen in de wereld | 36 | 22 |
| Ongebruikte dozen | 22 (61 %) | 5 (23 %) |
| Zetten / omweg | 43 / 26 | 51 / 34 |
| Verschillende geduwde dozen | 14 | 17 |
| Grootste aandeel in de score | 25 % | 29 % (omweg) |

De rommel verdween grotendeels, en de andere meetwaarden werden niet slechter maar beter. De straf dwingt de generator om dozen alleen te zetten waar ze de weg echt versperren. Wel steeg het aantal muren van 28 naar 40: de generator bouwt nu gangen in plaats van rommel. Muren straf ik niet af, omdat een muur die de weg vormt geen rommel is.

![G11: minder dozen, en die er staan doen ertoe](docs/experimenten2/g11-wereld.png)

*Figuur 14: G11: de beste wereld met de strafterm voor ongebruikte dozen (1 / 1 / 10 / 3 / 2 / 3): 22 dozen, waarvan 5 ongebruikt.*

### 4.3 Eindkeuze

> **score = 1 × zetten + 1 × duwen + 10 × log10(toestanden) + 3 × verschillende geduwde dozen + 2 × omweg − 3 × ongebruikte dozen**
>
> met 0 voor een wereld die de solver niet (binnen de grens) oplost, en minstens 0,1 voor een oplosbare wereld.

Dit zijn ook de standaardwaarden in het dashboard. Per term:

- **Zetten:** de lengte van de oplossing, de basis van moeilijkheid.
- **Duwen, met een laag gewicht.** Bij gewicht 3 leverden ze 40 tot 49 % van de score (G1, G2) en buitte de generator dat uit met 1 doos die lang voortgeduwd werd.
- **Zoekwerk:** hoe moeilijk de wereld is voor een algoritme, los van de lengte. Een wereld waarin de solver veel moet proberen, heeft veel doodlopende keuzes.
- **Verschillende geduwde dozen:** een puzzel waarin meerdere dozen weg moeten. Met gewicht 3 en niet 10, want bij 10 domineerde deze term (G4).
- **Omweg:** de dozen moeten de weg echt versperren; een wereld waar je gewoon rechtdoor loopt, is niet moeilijk.
- **Ongebruikte dozen:** straf voor rommel (G9 en G10 tegenover G11).

### 4.4 Zijn de gegenereerde werelden echt moeilijk?

De beste wereld, uit G13 (hoofdstuk 5.4), heeft een oplossing van 59 zetten waarin 24 verschillende dozen geduwd moeten worden, met 41 zetten omweg en 193 740 toestanden voor A*. Ter vergelijking: de moeilijkste databankwereld voor A* (Dozenzee) vraagt 248 803 toestanden, en de meeste databankwerelden minder dan 1 000.

![G13: de beste gegenereerde wereld (score 304,9)](docs/experimenten2/g13-wereld.png)

*Figuur 15: G13: de beste gegenereerde wereld, simulated annealing 5 → 1 met de gekozen evaluatiefunctie (score 304,9).*

- **Voor een algoritme: ja.** Ze vragen A* bijna 200 000 toestanden, BFS nog veel meer, en een kortste oplossing is twee tot vier keer langer dan de 15 zetten van een lege wereld.
- **Voor een mens: deels.** Er zijn echte gangen en versperringen, en weinig overbodige stukken. Maar het blijft een willekeurig ogend rooster zonder een duidelijk "idee" zoals bij de handgemaakte werelden (Sluis, Pakhuis). De evaluatie meet moeilijkheid voor een solver, en dat is niet hetzelfde als een puzzel die een mens interessant vindt: een mens kijkt vooruit en ziet patronen, een solver probeert alles.
- **Het zoekwerk heeft een plafond.** In bijna alle runs vanaf G3 zit het zoekwerk vlak onder de grens van 200 000 toestanden, dus maakt die term tussen moeilijke werelden geen onderscheid meer. Een hogere grens zou de evaluatie trager maken (zie de rekentijd van G3).

---

## 5. Generators

### 5.1 Voorstelling, buurfunctie en acceptatieregels

- **Voorstelling:** een `Candidate` (hoofdstuk 2.3). Een willekeurige startwereld krijgt per vakje een kans op een muur (standaard 20 %) en op een doos (10 %).
- **Buurfunctie:** `ChangeOneCellNeighbourhood` kiest 1 willekeurig vakje (nooit het startvakje van de speler) en maakt er een van de twee andere soorten van: leeg → muur of doos, muur → leeg of doos, doos → leeg of muur. Zo kan elke wereld elke andere wereld bereiken, en is een buur een kleine stap: de score van een buur ligt meestal dicht bij die van de huidige wereld.
- **Hill climbing (first-choice, met random restart):** probeer willekeurige buren en neem de eerste die beter scoort. Is geen van *n* buren beter (standaard 100), dan zit hij op een lokaal maximum en begint hij opnieuw met een nieuwe willekeurige wereld.
- **Simulated annealing:** probeer een willekeurige buur. Een betere wordt altijd aanvaard, een slechtere met kans e^(Δ/T). De temperatuur *T* daalt geometrisch van een begin- naar een eindtemperatuur. Eerst zwerft de zoektocht vrij en ontsnapt hij aan lokale maxima, op het einde aanvaardt hij bijna alleen nog verbeteringen.
- **Instelbaar in het dashboard:** herstarts, buren per stap, aantal stappen, begin- en eindtemperatuur, startwereld (% muren, % dozen), seed (0 = willekeurig) en de zes gewichten.

**Altijd oplosbaar.** Een onoplosbare wereld scoort 0 en wordt nooit als beste wereld onthouden. Bij simulated annealing bleek dat niet genoeg (G6, hoofdstuk 5.2).

### 5.2 Hill climbing tegenover simulated annealing, met de gewichten van G4

Zelfde gewichten (1 / 0 / 10 / 10 / 3) en seed 42.

| Meetwaarde | G4: HC | G5: SA 20 → 1 | G6: SA 100 → 1 (oude regel) | G6b: SA 100 → 1 | G7: SA 20 → 1 |
| --- | --- | --- | --- | --- | --- |
| Beoordeelde werelden | 5 234 | 3 001 | 3 001 | 3 001 | 5 235 |
| Verstreken tijd | 5 min 38 s | 4 min 38 s | 25 s | 1 min 51 s | 6 min 48 s |
| Beste score | 362,0 | 318,9 | 141,1 | 277,7 | **430,8** |
| Score op het einde | 146,9 | 318,4 | 0,0 | 277,1 | 430,8 |
| Zetten | 47 | 36 | 29 | 32 | 46 |
| Verschillende geduwde dozen | 19 | 17 | 5 | 15 | 24 |
| Omweg | 24 | 20 | 7 | 15 | 31 |

![G6: te warm, de huidige wereld eindigt op score 0](docs/experimenten2/g6-generator.png)

*Figuur 16: G6: simulated annealing 100 → 1 met de oude acceptatieregel; de huidige wereld eindigt op score 0.*

- **G6: een ontwerpfout gevonden.** Bij temperatuur 100 aanvaardt simulated annealing een buur die 10 punten slechter is nog met kans e^(−10/100) ≈ 90 %. Hij zwierf zo naar onoplosbare werelden (score 0) en raakte daar niet meer weg: naast een onoplosbare wereld liggen vooral andere onoplosbare werelden met dezelfde score 0, en een gelijke buur wordt altijd aanvaard. Hij dwaalde rond op een vlakte van nullen, ook toen het al koud was. Dat ging snel (25 s), omdat de solver een ingesloten speler snel als onoplosbaar herkent.
- **De oplossing:** simulated annealing aanvaardt nooit nog een onoplosbare buur zodra de huidige wereld oplosbaar is. Met dezelfde instellingen steeg de beste score van 141,1 naar 277,7 (G6b). Een test controleert dat met een zeer warme run (500 → 100).
- **Bij evenveel beoordelingen wint simulated annealing** (G7, 430,8 tegenover 362,0). Hill climbing gooit bij elke herstart zijn werk weg; simulated annealing bouwt het hele afkoelen verder op dezelfde wereld.

### 5.3 Lokale optima

Hill climbing met random restart toont rechtstreeks hoe vaak hij vastloopt: elke herstart eindigt op een lokaal maximum, en die liggen ver uit elkaar. In G2 eindigde de laatste herstart op 78,5 terwijl de beste 144,2 haalde; in G4 op 146,9 tegenover 362,0. De grafiek van G12 (hieronder) toont het voor alle tien de herstarts: de beste wereld kwam uit de eerste herstart, en de negen andere bleven tussen ongeveer 50 en 110 steken. Met deze buurfunctie en evaluatie zit hill climbing dus bijna altijd vast ver onder het beste wat mogelijk is, en is een herstart vooral een nieuwe gok.

### 5.4 Met de gekozen evaluatiefunctie: G12 en G13

Elke run toont nu een grafiek: grijs is de score van de huidige wereld, oranje de beste score tot nu toe, horizontaal het aantal beoordeelde werelden. Gemeten op de laptop, met de gekozen gewichten, seed 42 en evenveel beoordelingen voor elke generator.

| Meetwaarde | HC (G12) | SA 20 → 1 (G12) | SA 5 → 1 (G13) |
| --- | --- | --- | --- |
| Beoordeelde werelden | 5 929 | 5 930 | 5 930 |
| Verstreken tijd | 7 min 13 s* | 8 min 25 s* | 18 min 20 s |
| Beste score | 232,9 | 244,9 | **304,9** |
| Zetten | 51 | 56 | 59 |
| Duwen | 25 | 23 | 42 |
| Verschillende geduwde dozen | 17 | 17 | 24 |
| Omweg | 34 | 40 | 41 |
| Bekeken toestanden | 197 104 | 193 951 | 193 740 |
| Ongebruikte dozen | 5 | 6 | 1 |

\* De twee runs van G12 liepen tegelijk.

![G12: hill climbing, de zaagtand van tien herstarts](docs/experimenten2/g12-grafiek-hc.png)

*Figuur 17: G12: hill climbing, de zaagtand van tien herstarts; de beste wereld komt uit de eerste.*
![G12: simulated annealing 20 → 1, lang rondzwerven en pas op het einde klimmen](docs/experimenten2/g12-grafiek-sa.png)

*Figuur 18: G12: simulated annealing 20 → 1, lang rondzwerven en pas na het afkoelen klimmen.*
![G13: simulated annealing 5 → 1, meteen klimmen en tot het einde verbeteren](docs/experimenten2/g13-grafiek.png)

*Figuur 19: G13: simulated annealing 5 → 1, meteen klimmen en tot het einde verbeteren.*

**Bespreking**

- **Herhaalbaar op een andere pc.** De hill climbing-run van G12 gaf op de laptop vakje voor vakje dezelfde wereld als G11 op de desktop. Alleen de tijd verschilt. Eén voorbehoud: de evaluatie stopt ook na 2 seconden, en op een tragere pc zou een zware kandidaat die grens kunnen halen en dan 0 scoren. Een grens op het aantal toestanden is volledig herhaalbaar, een tijdsgrens niet.
- **Simulated annealing 20 → 1 zwierf ongeveer 60 % van de stappen rond** op een lage score. Bij temperatuur 20 wordt een buur die 10 punten slechter is nog met kans e^(−10/20) ≈ 61 % aanvaard, dus klimt hij niet. Pas na het afkoelen stijgt hij gestaag, en op het einde was hij nog aan het stijgen.
- **Met begintemperatuur 5 (G13) is het rondzwerven weg.** De kans voor dezelfde stap terug is nu e^(−10/5) ≈ 14 %. De oranje lijn stijgt meteen en blijft in trappen stijgen tot het einde; grijs blijft vlak onder oranje, met af en toe een kleine stap terug. Resultaat: de beste wereld van alle experimenten, 25 % hoger dan G12 bij evenveel beoordelingen, en beter op elk criterium (langste weg, meeste geduwde dozen, 1 ongebruikte doos van 25).
- **Een temperatuur is alleen hoog of laag in verhouding tot de scoreverschillen tussen buren.** Met deze evaluatie verschillen buren enkele tot enkele tientallen punten; 20 is dan nauwelijks een drempel, 5 wel.
- **Klimmen is duurder.** G13 duurde alleen 18 min 20 s, langer dan G12 terwijl die naast een tweede run liep. Omdat G13 vroeg klimt, zijn bijna al zijn kandidaten moeilijke werelden die de solver tot vlak onder de grens dwingen. G12 beoordeelde meer dan de helft van zijn stappen goedkope, makkelijke werelden. Hoe snel een generator een goede wereld vindt, moet je dus in beoordelingen meten en niet in tijd.

### 5.5 Parallel (G8)

Hill climbing (G4) en simulated annealing (G7) tegelijk gaven exact dezelfde werelden als apart. Dat bevestigt dat elke run een eigen `Random`, generator en evaluator heeft, en dat de gedeelde solver niets bewaart tussen twee oproepen. Samen waren ze klaar in 7 min 15 s in plaats van 12 min 26 s na elkaar: 1,7 keer sneller. Niet volledig 2 keer, omdat elke run 7 tot 8 % trager was dan alleen: ze delen geheugenbandbreedte en caches. Het dashboard bleef ondertussen bruikbaar.

![G8: twee generators parallel, elk met eigen vooruitgang en Stop-knop](docs/experimenten2/g8-parallel.png)

*Figuur 20: G8: hill climbing en simulated annealing parallel, elk met eigen vooruitgang en Stop-knop.*

### 5.6 Buurfuncties

Ik heb 1 buurfunctie gebouwd en gemeten: 1 vakje wijzigen. Ze zit achter de interface `INeighbourhood`, dus een tweede buurfunctie is een nieuwe klasse en 1 regel in `App.xaml.cs`. Een alternatief dat ik overwogen maar niet gemeten heb, is twee vakjes van soort wisselen (een doos en een leeg vakje bijvoorbeeld). Dat behoudt het aantal muren en dozen, zodat de generator stukken verplaatst in plaats van toevoegt. Na G11 is dat minder nodig, omdat de strafterm het aantal dozen al in toom houdt.

### 5.7 Besluit over de generators

Met dezelfde evaluatie, seed en hetzelfde aantal beoordelingen:

1. **Simulated annealing 5 → 1** (304,9) is de beste. Hij verbetert 1 wereld geleidelijk en ontsnapt nog af en toe aan een lokaal maximum.
2. **Simulated annealing 20 → 1** (244,9): te warm voor deze scoreverschillen, zodat meer dan de helft van de stappen verloren gaat aan rondzwerven.
3. **Hill climbing met random restart** (232,9) vindt snel een redelijke wereld, maar zit na elke herstart vast op een lokaal maximum en verspilt zo het grootste deel van zijn beoordelingen.

De belangrijkste parameter is de begintemperatuur van simulated annealing, en de belangrijkste les is dat een beter zoekalgoritme ook sneller de zwakke plekken van de evaluatiefunctie vindt (G4, G7, G9).

---

## 6. Beperkingen en verder werk

- **Eén run per instelling.** De vergelijkingen steunen telkens op 1 run met seed 42. Om een verschil hard te maken zou ik elke instelling met meerdere seeds draaien en de gemiddelden en spreiding vergelijken.
- **Het plafond van het zoekwerk.** De grens van 200 000 toestanden begrenst die term tot ongeveer 53 punten en maakt een klif in het zoeklandschap: een buur die net iets moeilijker is, scoort 0. Zoekwerk afknotten op een lagere waarde zou die klif wegnemen.
- **Moeilijk voor een solver is niet hetzelfde als interessant voor een mens.** Meetwaarden zoals het aantal doodlopende keuzes of de lengte van de langste gang zouden daar dichter bij komen.
- **Eén buurfunctie** (hoofdstuk 5.6).

---

## 7. Bronvermelding

### Lesmateriaal

- Slides Applied Programming 2026-27 (Odisee): pathfinding (BFS, A*, heuristieken, knippen van gekende toestanden) en local search (hill climbing, random restart, simulated annealing, afkoelschema's).
- Opgave "Opdracht 2: Genereren van werelden", Applied Programming 2026-27.

### Achtergrond

- S. Russell en P. Norvig, *Artificial Intelligence: A Modern Approach*, 4e editie, Pearson, 2020: hoofdstuk 3 (BFS, A*, toelaatbare heuristieken) en hoofdstuk 4 (hill climbing, random restart, simulated annealing).

### Documentatie

- [`PriorityQueue<TElement, TPriority>`](https://learn.microsoft.com/dotnet/api/system.collections.generic.priorityqueue-2): de wachtrij van A*.
- [`GC.GetAllocatedBytesForCurrentThread`](https://learn.microsoft.com/dotnet/api/system.gc.getallocatedbytesforcurrentthread): geheugenmeting per thread.
- [`CultureInfo.CurrentCulture`](https://learn.microsoft.com/dotnet/api/system.globalization.cultureinfo.currentculture): het gedrag van de cultuur in async methodes.
- [`FrameworkElement.Language`](https://learn.microsoft.com/dotnet/api/system.windows.frameworkelement.language): de taal van WPF-bindings.
- [`UIElement.OnRender`](https://learn.microsoft.com/dotnet/api/system.windows.uielement.onrender) en [`StreamGeometry`](https://learn.microsoft.com/dotnet/api/system.windows.media.streamgeometry): de grafiek tekenen.
- [`Progress<T>`](https://learn.microsoft.com/dotnet/api/system.progress-1) en [`CancellationToken`](https://learn.microsoft.com/dotnet/api/system.threading.cancellationtoken): vooruitgang en stoppen.

### Bibliotheken

- [HelixToolkit.Wpf](https://github.com/helix-toolkit/helix-toolkit) 3.1.2: camerabesturing in de 3D-weergave (MIT-licentie)
- [MongoDB.Driver](https://www.nuget.org/packages/MongoDB.Driver) 3.12.0: toegang tot de databank
- [DotNetEnv](https://www.nuget.org/packages/DotNetEnv) 3.2.0: het `.env`-bestand laden
- [Microsoft.Extensions.DependencyInjection](https://www.nuget.org/packages/Microsoft.Extensions.DependencyInjection) 11.0.0: de DI-container
- [xUnit](https://xunit.net) 2.9.3: unit-testen

Afbeeldingen en textures zijn dezelfde als in opdracht 1 (zie `experimenten.md`, hoofdstuk 7).
