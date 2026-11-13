# Experimenten en verslag

Dit verslag beschrijft hoe ik het 3D-schuifpuzzelspel in WPF heb opgebouwd en welke experimenten ik daarbij heb gedaan. Elk experiment volgt hetzelfde patroon: wat ik heb ingesteld, wat ik zag (met een screenshot) en hoe ik dat verklaar. Alle screenshots staan in `docs/experimenten/`.

Tenzij anders vermeld, gebruiken de lichtexperimenten de wereld "Kennismaking" in het kleurenthema, met de camera op zijn beginpositie. De meeste screenshots zijn genomen toen de speler nog een kubus was; in de eindversie is de speler een bol (zie 2.4).

---

## 1. Algemene beschrijving

### 1.1 Het spel

De speler duwt dozen over een rooster van 16 bij 9 vakjes en moet de meest rechtse kolom bereiken, op eender welke rij. De speler beweegt met de pijltjestoetsen, kan één doos tegelijk duwen, kan niet trekken en kan niet door muren of buiten het rooster. Met R herstart de huidige wereld, met Enter ga je na het winnen naar de volgende wereld, en door op een wereld in de lijst te klikken kan je een wereld kiezen. De speler is een bol die springt en naar het volgende vakje glijdt, en geduwde dozen schuiven mee. Je kan kiezen tussen een overzichtscamera, die je vrij kan draaien en zoomen, en een vaste camera die de speler van achteren volgt. De werelden komen uit een MongoDB-databank; is die onbereikbaar, dan speelt het spel verder met lokale werelden.

### 1.2 Opbouw van de solution

Ik heb de toepassing opgesplitst in vier projecten, zodat de spellogica volledig los staat van de grafische omgeving en van de databank:

| Project | Inhoud | Afhankelijk van |
| --- | --- | --- |
| `Schuiven.Game` | Spelregels: `World`, `Position`, `Direction`, `GameSession`, `WorldParser` | niets |
| `Schuiven.Data` | Werelden laden uit MongoDB of uit een lokaal JSON-bestand | `Schuiven.Game` |
| `Schuiven.Game.Tests` | Unit-testen voor de spelregels (xUnit) | `Schuiven.Game` |
| `Project1` | De WPF-toepassing: views, viewmodels, 3D-weergave | `Schuiven.Game`, `Schuiven.Data` |

Alle afhankelijkheden lopen in één richting, naar `Schuiven.Game` toe. Die library kent geen WPF en geen MongoDB, en de compiler dwingt dat af: wie per ongeluk een WPF-type in het model gebruikt, krijgt het niet gebouwd. De libraries hebben een naam die zegt wat erin zit, en niet een naam naar de opdracht, omdat opdracht 2 verder bouwt op opdracht 1.

De WPF-toepassing volgt het MVVM-patroon. `MainWindow.xaml` bevat enkel de layout en bindings. `MainViewModel` houdt de toestand bij (de huidige wereld, de 3D-scène, de belichting, het thema) en meldt wijzigingen via `INotifyPropertyChanged`. Knoppen zijn gekoppeld aan `ICommand`-objecten (`RelayCommand`). De klassen `ViewModelBase` en `RelayCommand` heb ik zelf geschreven in plaats van een pakket zoals CommunityToolkit.Mvvm te gebruiken: ze zijn kort, en zo heeft de toepassing geen extra afhankelijkheid.

De interface `IWorldRepository` staat in `Schuiven.Game`: het spel bepaalt *wat* het nodig heeft (een lijst werelden), en `Schuiven.Data` bepaalt *hoe* die opgehaald worden. Alle objecten worden op één plaats samengesteld, in `App.xaml.cs` (de *composition root*), en via de constructor doorgegeven (dependency injection).

Na de eerste evaluatie heb ik dat uitgebreid (zie hoofdstuk 8). De ViewModel vraagt nu ook voor de andere onderdelen een interface in plaats van een concrete klasse: `IWorldLoader` voor het laden van de werelden, `IWorldRenderer` voor de vaste 3D-scène en `IAnimatedPieces` voor de bewegende speler en dozen. En `App.xaml.cs` maakt de objecten niet meer zelf aan met `new`, maar registreert ze in een DI-container (`Microsoft.Extensions.DependencyInjection`): per interface welke klasse erbij hoort. De container leest de constructors en maakt alles in de juiste volgorde aan. Wat een instelling nodig heeft, zoals de connection string, of twee implementaties van dezelfde interface combineert (de online en de lokale werelden), registreer ik met een fabrieksfunctie. Met `ValidateOnBuild` geeft een ontbrekende registratie meteen bij het opstarten een duidelijke fout, en niet pas later tijdens het spelen. De constructors van de klassen zijn daarvoor niet veranderd: ze vroegen hun afhankelijkheden al via de constructor.

### 1.3 Andere experimenten en keuzes

- **Toetsenbord en MVVM.** Een `KeyBinding` in XAML werkt enkel als het element met de focus de toets niet zelf gebruikt. De sliders en de Helix-viewport gebruiken de pijltjestoetsen zelf, waardoor een pijltje een slider zou verschuiven in plaats van de speler. Daarom vang ik de toetsen op met `PreviewKeyDown` op het venster, dat de toets ziet vóór elk ander element. De code-behind vertaalt enkel een toets naar een command en bevat geen spellogica. Een volledig code-behind-vrije oplossing (met behaviors) kan ook, maar is veel omslachtiger voor hetzelfde resultaat.
- **3D-resources in XAML.** De kubus-mesh en de materialen staan één keer als resources in XAML, en de code plaatst per vakje een kopie. Dat is lichter voor de CPU dan per vakje nieuwe geometrie te bouwen (zie hoofdstuk 2).
- **Extra's.** Naast de verplichte functionaliteit heb ik een levelkeuze, een instelbare zonrichting, een lamp boven de speler (puntlicht of spotlicht), een springende bol als speler met schuivende dozen, een derde-persoonscamera en een knop om opnieuw met de databank te verbinden toegevoegd.

---

## 2. 3D in WPF

### 2.1 De kubus: mesh, driehoeken, normalen en texture-coördinaten

De muren, dozen en vloertegels zijn kubussen met ribbe 1, gecentreerd in de oorsprong. De speler is een bol (zie 2.4). De kubus is een `MeshGeometry3D` met vier eigenschappen:

- **`Positions`**: de hoekpunten. Ik gebruik er 24 in plaats van 8: vier per vlak. Een hoekpunt van een kubus hoort bij drie vlakken, en elk vlak heeft op dat punt andere informatie nodig. Zo is hetzelfde hoekpunt de linkerbovenhoek van de ene afbeelding en de rechteronderhoek van een andere. Met aparte hoekpunten krijgt elk vlak ook zijn eigen normaal, waardoor de randen scherp blijven. Met 8 gedeelde hoekpunten zou WPF de normalen van de aangrenzende vlakken uitmiddelen, en zou de kubus er afgerond uitzien.
- **`TriangleIndices`**: welke hoekpunten samen een driehoek vormen. 3D-graphics werken enkel met driehoeken, dus elk vierkant vlak bestaat uit twee driehoeken (`0 1 2` en `0 2 3`). Een kubus heeft er dus 12.
- **Volgorde van de hoekpunten (winding order).** De hoekpunten van elk vlak staan tegen de wijzers van de klok in, gezien van buitenaf. WPF gebruikt die volgorde om te bepalen welke kant van een driehoek de voorkant is, en tekent enkel de voorkant (*backface culling*). Staat een vlak in de verkeerde volgorde, dan is het van buitenaf onzichtbaar.
- **Normalen.** Ik geef geen normalen op; WPF berekent ze zelf uit de driehoeken. Een normaal staat loodrecht op het vlak en bepaalt hoeveel licht een vlak opvangt (zie hoofdstuk 3).
- **`TextureCoordinates`**: welk punt van een afbeelding bij elk hoekpunt hoort, van 0 tot 1. Omdat (0,0) bij een afbeelding linksboven ligt, krijgt de linkeronderhoek van een vlak (0,1) en de rechterbovenhoek (1,0).

In de tussentijdse demo bouwde ik deze kubus in C# (`CubeBuilder`). In het spel staat dezelfde mesh in `Rendering/WorldResources.xaml`:

```xml
<MeshGeometry3D x:Key="CubeMesh" po:Freeze="True"
    Positions="-0.5,-0.5,0.5  0.5,-0.5,0.5  0.5,0.5,0.5  -0.5,0.5,0.5  ..."
    TextureCoordinates="0,1 1,1 1,0 0,0  ..."
    TriangleIndices="0 1 2 0 2 3  4 5 6 4 6 7  ..."/>
```

### 2.2 De wereld opbouwen

Per soort object staat er één materiaal als resource: muur, doos, speler, vloer en doel. Alle objecten delen dezelfde mesh. `WorldRenderer` maakt per object enkel een `GeometryModel3D` aan die naar die gedeelde mesh verwijst, met een eigen materiaal en een eigen transformatie:

- eerst een `ScaleTransform3D` (een doos is 0,9 van een vakje, een vloertegel is 0,1 dik),
- daarna een `TranslateTransform3D` naar het juiste vakje. Omgekeerd zou de schaal ook de verplaatsing vergroten, en zou alles op de verkeerde plaats staan.

Kolom wordt X (naar rechts), rij wordt Z (naar de camera toe), en Y is omhoog. Rij 0, de bovenste regel van de map-tekst, ligt dus het verst van de camera, zodat het level eruitziet zoals de map en "pijltje omhoog" van je weg beweegt.

De mesh en materialen zijn bevroren met `po:Freeze="True"`. WPF hoeft bevroren objecten niet op te volgen voor wijzigingen, en ze kunnen veilig door alle objecten gedeeld worden. Dat spaart CPU-werk ten opzichte van nieuwe geometrie per vakje.

De scène bestaat uit twee delen:

- **Statisch**: de vloer, de doelkolom en de muren. Die veranderen nooit tijdens een level en worden één keer per wereld opgebouwd.
- **Dynamisch**: de dozen en de speler. Die worden één keer per wereld aangemaakt, en na elke zet met een animatie naar hun nieuwe vakje verschoven (zie 2.4).

De vloer bestaat uit één tegel per vakje. Oorspronkelijk was het één uitgerekte plaat; waarom ik die heb opgesplitst, beschrijf ik in experiment L11 (hoofdstuk 3).

### 2.3 Camera en camerabesturing

Ik gebruik een `PerspectiveCamera` op positie (7.5, 16, 22), met `LookDirection` (0, −16, −18). Die kijkrichting wijst precies naar het midden van het rooster (7.5, 0, 4). Het `FieldOfView` is 45°. In WPF is dat de horizontale kijkhoek; daarom staat de camera ongeveer 24 eenheden van het midden, zodat de 16 kolommen net in beeld passen.

Voor de camerabesturing gebruik ik **HelixToolkit.Wpf**. Die levert de `HelixViewport3D`, een omhulsel rond de gewone WPF-`Viewport3D` dat de camera met de muis laat draaien (rechtermuisknop), zoomen (scrollwiel) en verplaatsen (middelste muisknop). Ik koos die bibliotheek omdat ze gemaakt is voor de ingebouwde WPF 3D en de camera bestuurt zonder de scène zelf over te nemen. Alle 3D-vormen, materialen en lichten zijn gewone WPF; de hulpklassen van Helix voor vormen en licht (zoals `BoxVisual3D` of `DefaultLights`) gebruik ik niet.

#### Experiment C1: de kijkhoek (FieldOfView)

| 20° | 45° | 90° |
| --- | --- | --- |
| ![FieldOfView 20](docs/experimenten/camera-fov-20.png) | ![FieldOfView 45](docs/experimenten/camera-fov-45.png) | ![FieldOfView 90](docs/experimenten/camera-fov-90.png) |

Met dezelfde camerapositie bepaalt de kijkhoek hoeveel van de scène in beeld komt. Bij 20° zie je maar een klein stuk van het level. Bij 90° wordt het level klein en ligt het ver weg. 45° toont het volledige level zonder veel lege ruimte.

#### Experiment C2: orthografische camera

![Orthografische camera](docs/experimenten/camera-orthografisch.png)

Bij een `OrthographicCamera` zijn verre en nabije objecten even groot: er is geen perspectief. Het rooster wordt een rechthoek in plaats van een trapezium, en de muren lijken eerder een 2D-plattegrond. Dat geeft een goed overzicht, maar je verliest het gevoel van diepte. Ik heb voor de perspectiefcamera gekozen, omdat de opgave een 3D-voorstelling vraagt en omdat de diepte helpt om te zien welke muren en dozen voor of achter elkaar staan.

#### De derde-persoonscamera

Naast de overzichtscamera kan de speler kiezen voor een camera die hem volgt. Die hangt 4,5 eenheden links van en 3,5 boven de speler, en kijkt naar rechts, naar de doelkolom, net een stukje voor de speler uit. In die modus zijn draaien, zoomen en verplaatsen met de muis uitgeschakeld: de eigenschappen `IsRotationEnabled`, `IsPanEnabled` en `IsZoomEnabled` van de `HelixViewport3D` zijn gebonden aan `IsFreeCamera` in de ViewModel.

Mijn eerste versie keek in dezelfde richting als de overzichtscamera, van voren naar achteren. Het doel lag dan opzij, en je zag vooral de muren naast de speler. Daarom kijkt de camera nu naar het doel. Daardoor kloppen de pijltjes niet meer met het scherm: "pijltje rechts" zou de speler het scherm in laten gaan. In de derde persoon zijn de pijltjes daarom relatief aan de camera, zoals in de meeste games: omhoog is vooruit (een kolom naar rechts), omlaag is achteruit, en links en rechts gaan opzij (een rij naar boven of naar onder). Die omzetting zit in de ViewModel, omdat ze afhangt van hoe je kijkt en niet van de spelregels; het model krijgt nog steeds gewoon een richting in het rooster. Het zijpaneel legt dat uit.

De ViewModel bepaalt waar de camera moet staan (`CameraPosition` en `CameraLookDirection`). De view, `MainWindow.xaml.cs`, verplaatst de camera daarheen met een animatie van 250 ms. Die animatie zet eerst de echte waarde op de eindwaarde en laat zichzelf na afloop los (`FillBehavior.Stop`). Een animatie die op haar eindwaarde blijft hangen, zou de camera vastzetten, en dan zou Helix hem in het overzicht niet meer kunnen draaien. In het overzicht volgt de camera de speler niet, zodat een zet de zelf gekozen camerahoek niet ongedaan maakt.

### 2.4 De speler als bol, en animaties

#### De bol

De speler is een bol met straal 0,35, opgebouwd als een raster van ringen: 16 ringen van boven naar onder, elk verdeeld in 32 stukken rondom. Dat geeft 561 hoekpunten en 1024 driehoeken, met per vakje van het raster twee driehoeken, tegen de wijzers van de klok in gezien van buitenaf.

Anders dan bij de kubus geef ik hier zelf de **normalen** op. Bij een bol is de normaal op elk punt gewoon de richting vanuit het middelpunt. Omdat die normalen geleidelijk veranderen, ziet de bol er glad uit in plaats van hoekig. En omdat er veel hoekpunten zijn, werken het puntlicht en de belichting veel beter op de bol dan op een kubus (zie L11).

Voor de **texture-coördinaten** heb ik twee aanpakken geprobeerd:

- **Projectie van voren.** Eerst projecteerde ik de afbeelding recht van voren op de bol, zoals een dia-projector: elk hoekpunt kreeg het punt van de afbeelding dat er van voren gezien voor ligt. Het gezicht werd zo niet uitgerekt, maar de afbeelding verscheen aan de achterkant nog eens, in spiegelbeeld. De smiley stond er dus twee keer op.
- **Rondgewikkeld, zoals een wereldbol.** Nu wordt de afbeelding één keer rond de bol gewikkeld. De horizontale coördinaat u gaat rond de bol (van 0 tot 1 is 360°), de verticale v van de bovenkant (0) naar de onderkant (1). De hoek rond de bol begint aan de achterkant (`+ Math.PI`), zodat het midden van de afbeelding, waar het gezicht staat, naar de camera kijkt. De naad, waar u van 1 naar 0 springt, ligt aan de achterkant. Daar ligt een dubbele rij hoekpunten, één met u = 1 en één met u = 0, zodat de afbeelding daar niet achterstevoren uitgerekt wordt. Aan de polen wordt de afbeelding samengeknepen, net zoals de poolgebieden op een wereldkaart, maar daar staat enkel effen geel.

De bol staat niet in XAML, zoals de kubus, maar wordt in code gemaakt (`SphereBuilder`). Honderden hoekpunten met de hand uitschrijven is niet haalbaar. Hij wordt wel maar één keer gemaakt, bevroren en gedeeld, zodat het voordeel voor de CPU hetzelfde blijft.

#### Animaties

Zolang de dozen en de speler na elke zet opnieuw opgebouwd werden, kon ik niets animeren: het object dat moest bewegen, bestond een frame later al niet meer. De klasse `AnimatedPieces` maakt daarom per wereld één model per doos en één voor de speler aan, en verschuift die daarna.

- Elk stuk heeft een `TranslateTransform3D` voor zijn vakje. Na een zet vergelijkt `MoveTo` het vakje van elk stuk met de wereld, en laat het de verschoven stukken in 150 ms naar hun nieuwe vakje glijden, met een `DoubleAnimation` op `OffsetX` en `OffsetZ`. Een `QuadraticEase` laat de beweging snel starten en zacht afremmen.
- De speler heeft een tweede `TranslateTransform3D` voor de sprong: in 75 ms 0,4 omhoog, en met `AutoReverse` even snel terug. Omdat de sprong en het glijden elk hun eigen transformatie hebben, storen ze elkaar niet.
- Een animatie zonder beginwaarde vertrekt van de waarde waar ze nu staat. Druk je snel na elkaar op een pijltje, dan beweegt de bol dus vloeiend verder.
- Bij herstarten stopt `SnapTo` alle animaties met `BeginAnimation(..., null)` en zet het de stukken meteen terug op hun startplaats.
- Doos nummer N houdt zijn eigen model. Daardoor schuift een geduwde doos mee in plaats van te verspringen: hier kwam het vaste nummer van de dozen (zie 4.1) goed van pas.
- Het model blijft de baas: `World` heeft de zet al uitgevoerd voor er iets beweegt. Een animatie kan dus nooit een spelregel breken, en de unit-testen blijven gelden.

---

## 3. Licht

### 3.1 De lichtsoorten in het spel

Alle lichtinstellingen zijn aan te passen in het zijpaneel, zonder het spel te herstarten. Omdat de lichtobjecten niet bevroren zijn, tekent WPF de scène meteen opnieuw wanneer een eigenschap verandert. In WPF bepaalt de kleur van een licht ook zijn sterkte: wit is volle sterkte, zwart is uit. Een slider van 0 tot 255 zet ik daarom om naar een grijswaarde.

| Licht | WPF-klasse | Instellingen in de GUI |
| --- | --- | --- |
| Omgevingslicht | `AmbientLight` | sterkte |
| Zonlicht | `DirectionalLight` | sterkte, richting rond het level, hoogte boven de horizon |
| Lamp boven de speler | `PointLight` of `SpotLight` | type (uit, puntlicht, spotlicht), sterkte, breedte van de lichtkegel |

### 3.2 Omgevingslicht tegenover zonlicht

#### L1: standaardinstelling

![Standaardbelichting](docs/experimenten/licht-standaard.png)

Omgevingslicht 64, zonlicht 255. Dit is het vergelijkingspunt voor de andere experimenten. De voorkanten van de muren zijn het lichtst, de bovenkanten iets donkerder, en de zijkanten het donkerst.

#### L2: enkel omgevingslicht

![Enkel omgevingslicht](docs/experimenten/licht-alleen-omgeving.png)

Omgevingslicht 255, zonlicht 0. Alles is even fel. De voorkant, bovenkant en zijkant van een muur hebben dezelfde kleur, waardoor je de vorm van de muren nauwelijks nog ziet: ze lijken platte figuren. Dat komt doordat omgevingslicht niet kijkt naar de richting van een vlak. Elk vlak krijgt evenveel licht, ongeacht hoe het staat.

#### L3: enkel zonlicht

![Enkel zonlicht](docs/experimenten/licht-alleen-zon.png)

Omgevingslicht 0, zonlicht 255. Nu zie je duidelijk verschil tussen de vlakken: de voorkanten zijn licht, de bovenkanten donkerder, en de zijkanten die van de zon wegdraaien zijn bijna zwart. Een `DirectionalLight` verlicht een vlak volgens de hoek tussen de normaal van dat vlak en de richting naar het licht: hoe rechter het vlak naar het licht kijkt, hoe feller. Dat is het **Lambert-model**: de helderheid is evenredig met de cosinus van die hoek. Vlakken die van het licht wegkijken, krijgen geen licht, en zonder omgevingslicht zijn ze dus zwart.

#### L4: weinig licht

![Weinig licht](docs/experimenten/licht-donker.png)

Omgevingslicht 30, zonlicht 80. Het level blijft speelbaar, maar de muren en de vloer zijn moeilijk van elkaar te onderscheiden.

**Besluit L1 tot L4.** De twee lichtsoorten vullen elkaar aan. Het zonlicht geeft diepte, doordat de vlakken van een muur verschillend verlicht worden. Het omgevingslicht zorgt dat de vlakken die van de zon wegdraaien niet zwart worden. Daarom gebruik ik ze samen.

### 3.3 De richting van de zon

Een `DirectionalLight` heeft geen positie, alleen een richting: het gedraagt zich als een lichtbron die zo ver weg staat dat alle stralen evenwijdig lopen. De oorspronkelijke richting (−1, −2, −3) betekent dat het licht naar links, naar beneden en van de camera weg reist. Het komt dus van rechts, van boven en van achter de camera. Daardoor waren net de vlakken die je vanuit de camera ziet het best verlicht, en was er weinig contrast. Met de oorspronkelijke richting krijgen de vlakken ongeveer dit aandeel van het zonlicht (de cosinus uit het Lambert-model):

| Vlak van een muur | Aandeel zonlicht |
| --- | --- |
| voorkant (naar de camera) | ongeveer 80% |
| bovenkant | ongeveer 53% |
| rechterkant | ongeveer 27% |
| linkerkant, achterkant, onderkant | geen, enkel omgevingslicht |

Om dat zichtbaar te maken, heb ik de zon instelbaar gemaakt met twee hoeken, zoals een echte zon: de richting rond het level (0° is vanaf de camera, 90° van rechts) en de hoogte boven de horizon. De code zet die hoeken om naar een vector van het level naar de zon, en geeft het licht de tegengestelde richting, omdat de `Direction` van een licht aangeeft waarheen het licht reist. De standaardwaarden (18° en 32°) komen overeen met de oorspronkelijke richting.

#### L6: zon van achteren (richting 180°)

![Zon van achteren](docs/experimenten/licht-zon-achter.png)

Nu staat de zon aan de overkant van het level. De voorkanten van de muren, die je vanuit de camera ziet, zijn zwart: ze kijken van het licht weg. De bovenkanten en de vloer blijven verlicht, omdat de zon nog steeds van boven komt.

#### L7: zon recht boven (hoogte 90°)

![Zon recht boven](docs/experimenten/licht-zon-boven.png)

Alle bovenkanten en de vloer zijn even fel, en alle zijkanten even donker. Hun normalen staan loodrecht op de lichtrichting, dus de cosinus is 0 en ze krijgen enkel omgevingslicht.

#### L8: lage zon (hoogte 10°)

![Lage zon](docs/experimenten/licht-zon-laag.png)

De vloer wordt donker, terwijl de voorkanten van de muren fel verlicht zijn. Het licht valt bijna evenwijdig met de vloer, dus de hoek tussen de normaal van de vloer (recht omhoog) en de lichtrichting is groot, en de cosinus klein.

### 3.4 Geen schaduwen

#### L5: geen schaduwen

![Geen schaduwen](docs/experimenten/licht-geen-schaduwen.png)

Ook als ik de camera rond het level draai, werpt geen enkele muur een schaduw op de vloer. WPF 3D berekent geen schaduwen: het kijkt per vlak enkel naar de hoek met het licht, niet of er iets tussen het vlak en het licht staat. Daardoor is het moeilijker om in te schatten hoe hoog een object is of waar het precies op de vloer staat.

### 3.5 Puntlicht en spotlicht

Een lamp volgt de speler. Na elke zet zet het spel de lamp boven het vakje van de speler.

- **Puntlicht** (`PointLight`): straalt in alle richtingen vanuit een punt 1,5 boven de speler, zoals een gloeilamp.
- **Spotlicht** (`SpotLight`): een lichtkegel recht naar beneden vanuit 3 boven de speler, zoals een zaklamp. `OuterConeAngle` is de breedte uit de slider; `InnerConeAngle` is de helft daarvan. Binnen de binnenste kegel geeft de lamp vol licht, daarbuiten neemt het af tot de buitenste kegel, en buiten de kegel is er geen licht.

Beide lampen worden zwakker met de afstand. WPF berekent dat als 1 / (constant + lineair · d + kwadratisch · d²). Ik gebruik een `QuadraticAttenuation` van 0,1 voor het puntlicht en 0,05 voor het spotlicht; de constante staat standaard op 1. `Range` is de afstand waarna de lamp helemaal geen licht meer geeft.

#### L9: puntlicht

![Puntlicht](docs/experimenten/licht-puntlicht.png)

Zonlicht 0, omgevingslicht 30. Rond de speler ontstaat een lichtvlek op de vloer die naar buiten toe geleidelijk donkerder wordt. De muren die dicht bij de speler staan, zijn lichter dan die verder weg. Dat is de verzwakking met de afstand: op ongeveer 3 vakjes is het licht nog maar de helft zo sterk.

#### L10: spotlicht met een smalle en een brede kegel

| Kegel 20° | Kegel 70° |
| --- | --- |
| ![Spotlicht 20°](docs/experimenten/licht-spot-20.png) | ![Spotlicht 70°](docs/experimenten/licht-spot-70.png) |

Met een kegel van 70° ontstaat een duidelijke lichtvlek rond de speler. De rand is niet rond, maar wazig en hoekig. Met een kegel van 20° zie je bijna niets, zelfs de speler zelf blijft donker. De oorzaak is dezelfde als bij L11: WPF berekent licht enkel op de hoekpunten. Een smalle kegel valt grotendeels tussen de hoekpunten van de vloertegels en van de speler in, en dan bereikt geen enkel hoekpunt het volle licht.

#### L11: de lamp op één vloerplaat tegenover vloertegels

| Eén vloerplaat | Een tegel per vakje |
| --- | --- |
| ![Lamp op één plaat](docs/experimenten/lamp-vloer-een-plaat.png) | ![Lamp op tegels](docs/experimenten/lamp-vloer-tegels.png) |

Toen ik de lamp toevoegde, werden de muren rond de speler mooi verlicht, maar op de vloer zag je haast niets (links). De vloer was toen één grote, uitgerekte kubus met maar vier hoekpunten aan de bovenkant, allemaal ver van de lamp.

WPF berekent de belichting enkel op de **hoekpunten** van een mesh en vult de kleur daartussen in. Het licht in het midden van een vlak wordt dus niet berekend. Bij een vlak van 16 bij 9 vakjes met vier hoekpunten verdwijnt een lichtvlek in het midden volledig.

Daarom heb ik de vloer opgesplitst in een tegel per vakje. Elke hoek van een vakje heeft nu een hoekpunt, en de lichtvlek wordt zichtbaar (rechts, in het thema Verhuisdag). De rand van de vlek blijft wel wat hoekig, omdat het licht nog steeds enkel op de hoeken van de tegels berekend wordt. Een level heeft nu 144 vloertegels in plaats van één plaat, maar ze delen allemaal dezelfde mesh, en de vloer wordt maar één keer per wereld opgebouwd.

#### L12: alle lichten samen

![Alle lichten](docs/experimenten/licht-alles.png)

Standaardinstelling met daarbij het puntlicht. Het omgevings- en zonlicht verlichten het hele level, en de lamp maakt de omgeving van de speler extra licht. Zo zie je in één oogopslag waar de speler staat.

### 3.6 Besluit

| Lichtsoort | Effect | Gebruik in het spel |
| --- | --- | --- |
| Omgevingslicht | Overal even sterk, geen diepte | Voorkomt dat afgewende vlakken zwart worden |
| Zonlicht | Helderheid volgens de hoek met het licht, geeft diepte | Hoofdverlichting |
| Puntlicht | Vanuit een punt, verzwakt met de afstand | Benadrukt de omgeving van de speler |
| Spotlicht | Lichtkegel, verzwakt met de afstand | Effectvol, maar met een smalle kegel nauwelijks zichtbaar |

De belangrijkste beperkingen van WPF 3D die ik heb vastgesteld: er zijn geen schaduwen, en licht wordt per hoekpunt berekend, waardoor puntlichten en spotlichten veel hoekpunten nodig hebben om zichtbaar te zijn.

---

## 4. Kleuren en textures

### 4.1 De thema's

Het spel heeft twee thema's, te kiezen in het zijpaneel. Bij een wissel worden enkel de materialen vervangen: de scène wordt opnieuw opgebouwd vanuit de huidige toestand van de wereld, en de spelsessie wordt niet aangeraakt. De speler en de dozen blijven dus waar ze staan, en het level herstart niet.

**Kleuren.** Een thema met effen kleuren, elk een `DiffuseMaterial` met een kleur:

| Object | Kleur |
| --- | --- |
| Muur | grijsblauw `#5A6270` |
| Doos | bruin `#C68642` |
| Speler | blauw `#3B82F6` |
| Vloer | donkergroen `#3A4A3A` |
| Doel | geel `#E5C34A` |

**Verhuisdag.** Een texture-thema waarin je verhuisdozen door een huis duwt: kartonnen dozen (gave en gescheurde), bakstenen muren, een houten vloer, een "EXIT"-tegel als doel, en een smiley als speler. Elk materiaal is een `DiffuseMaterial` met een `ImageBrush` die via een pack-URI naar een afbeelding in `Assets/MovingDay` verwijst. Die afbeeldingen zijn als *Resource* in de toepassing opgenomen.

Om dozen in verschillende varianten te tonen, heeft een thema een lijst doosmaterialen, en krijgt doos nummer N de variant N modulo het aantal varianten. Daarvoor moest het model weten welke doos welke is: de dozen stonden eerst in een `HashSet<Position>`, waarmee het model enkel wist *waar* er dozen staan. Een doos zou dan van texture wisselen telkens hij verschoven wordt. Nu staan ze in een `List<Position>`, waarin de plaats in de lijst het nummer van de doos is (zie hoofdstuk 5).

#### K1: hetzelfde level in beide thema's

| Kleuren | Verhuisdag |
| --- | --- |
| ![Thema Kleuren](docs/experimenten/thema-kleuren.png) | ![Thema Verhuisdag](docs/experimenten/thema-verhuisdag.png) |

Het level, de positie van de speler en de belichting zijn identiek; enkel de materialen zijn anders. Op deze screenshot was de speler nog een kubus. Daarom stond de smiley ook op de bovenkant: een kubus heeft één materiaal, en toont dus op alle zes de vlakken dezelfde afbeelding. Op de bol staat het gezicht vooraan (zie 2.4).

### 4.2 Materialen

WPF heeft drie soorten materialen, die je met een `MaterialGroup` kan combineren:

- **`DiffuseMaterial`**: een mat materiaal dat reageert op licht. Dit is het basismateriaal van alle objecten.
- **`EmissiveMaterial`**: een materiaal dat zelf licht lijkt te geven. Het telt zijn kleur op bij het resultaat, los van de belichting.
- **`SpecularMaterial`**: een glanzend materiaal dat een glanspunt toont waar het licht naar de camera weerkaatst. `SpecularPower` bepaalt hoe scherp die glans is.

#### K2: de vloer uitgerekt tegenover getegeld

| Uitgerekt | Getegeld |
| --- | --- |
| ![Vloer uitgerekt](docs/experimenten/vloer-uitgerekt.png) | ![Vloer getegeld](docs/experimenten/vloer-getegeld.png) |

Toen de vloer nog één plaat was, werd één afbeelding van een houten vloer over het hele level uitgerekt (links). Met `TileMode="Tile"` en een `Viewport` van 1/16 bij 1/9 werd de afbeelding één keer per vakje herhaald (rechts).

Opvallend: de uitgerekte versie ziet er hier realistischer uit. De afbeelding toont een volledige vloer met planken van meerdere meters; per vakje herhaald worden die planken zo klein dat ze een fijn patroon vormen. Of tegelen beter is, hangt dus af van welke oppervlakte de afbeelding voorstelt. Nu de vloer uit een tegel per vakje bestaat (zie L11), toont elke tegel de volledige afbeelding, en is de `Viewport` niet meer nodig.

#### K3: een gloeiend doel met EmissiveMaterial

![Emissive doel](docs/experimenten/materiaal-emissive.png)

Het doel kreeg een `MaterialGroup` van een geel `DiffuseMaterial` en een `EmissiveMaterial`. Vergeleken met L1 is de doelkolom duidelijk feller en lichter geel, terwijl de rest van het level niet verandert. Het emissieve deel wordt niet door de lichten beïnvloed: het wordt gewoon bij de kleur opgeteld. Het doel gloeit daardoor ook in een donkere scène, maar het verlicht zijn omgeving niet: een `EmissiveMaterial` is zelf geen lichtbron.

#### K4: glanzende dozen met SpecularMaterial

| SpecularPower 5 | SpecularPower 20 | SpecularPower 100 |
| --- | --- | --- |
| ![Specular 5](docs/experimenten/materiaal-specular-5.png) | ![Specular 20](docs/experimenten/materiaal-specular-20.png) | ![Specular 100](docs/experimenten/materiaal-specular-100.png) |

In de wereld "Pakhuis", met het puntlicht en zonder zonlicht, kregen de dozen een `MaterialGroup` van een bruin `DiffuseMaterial` en een wit `SpecularMaterial`. Bij `SpecularPower` 5 zijn de bovenkanten van de dozen naast de lamp bijna wit: de glans is breed en sterk. Bij 20 is de glans zwakker, en bij 100 is ze nauwelijks nog te zien. Een hogere `SpecularPower` maakt de glans kleiner en scherper; met een lage waarde verspreidt ze zich over een groter deel van het vlak.

Je ziet geen klein, scherp glanspunt, zoals op een echte glanzende doos, maar een vlak dat in zijn geheel lichter wordt. Ook de glans wordt immers per hoekpunt berekend, en een vlak van een doos heeft maar vier hoeken. Ver van de lamp en met de standaardzon zag ik eerst helemaal geen verschil: het licht weerkaatste dan niet naar de camera. Op een vorm met veel hoekpunten, zoals de bol die de speler nu is, zou de glans wel als echt glanspunt zichtbaar moeten zijn.

### 4.3 Beperking: enkel kleur-textures

De textures van ambientCG en Poly Haven bestaan uit meerdere bestanden: een kleurafbeelding, en daarnaast een normal map, een roughness map en een displacement map. Moderne game-engines gebruiken die extra afbeeldingen voor reliëf en glans. WPF 3D kan er niets mee; ik gebruik enkel de kleurafbeelding (`_Color.jpg`).

---

## 5. Spellogica en unit-testen

### 5.1 Scheiding tussen spellogica en grafische omgeving

Alle spelregels zitten in de library `Schuiven.Game`, die geen enkele verwijzing heeft naar WPF of MongoDB:

- **`Position`** (een `readonly record struct` met rij en kolom) en **`Direction`**.
- **`World`**: het rooster, de muren (een vaste `bool[,]`), de dozen (een `List<Position>`) en de speler. De methode `TryMove` past de bewegingsregels toe en geeft `Moved`, `PushedBox` of `Blocked` terug.
- **`WorldParser`**: zet de tekst van een wereld uit de databank om naar een `World`.
- **`GameSession`**: speelt de werelden in volgorde, met herstarten, naar de volgende wereld gaan en een wereld kiezen.

De ViewModel vraagt het model enkel om een zet, en laat de stukken bewegen als die gelukt is. In de derde-persoonscamera zet de ViewModel eerst de ingedrukte toets om naar een richting in het rooster (zie 2.3). Of een zet mag, beslist enkel het model.

`TryMove` werkt in deze volgorde:

1. Is de wereld al gewonnen, dan wordt de zet geweigerd.
2. Ligt het doelvakje buiten het rooster of is het een muur, dan wordt de zet geweigerd.
3. Is het doelvakje leeg, dan stapt de speler erheen.
4. Staat er een doos, dan moet het vakje daarachter binnen het rooster liggen, en geen muur of andere doos bevatten. Anders wordt de zet geweigerd; zo kan er nooit meer dan één doos tegelijk bewegen.
5. Anders schuift de doos één vakje op, en volgt de speler.

"Niet trekken" vraagt geen eigen code: een doos beweegt enkel als de speler ertegen loopt, nooit als hij ervan wegstapt. De win-conditie is een berekende eigenschap (`Player.Column == Columns - 1`), zodat ze nooit kan afwijken van de positie van de speler.

Na de eerste evaluatie toont het spel het winnen ook in het speelveld zelf, en niet alleen als tekst in de zijbalk. Zodra de speler de meest rechtse kolom bereikt, faadt bovenaan het speelveld een gele banner in, in de kleur van de doelkolom: "Gewonnen!" met de uitleg dat Enter naar de volgende wereld gaat en R de wereld herstart, of "Alle werelden uitgespeeld!" na de laatste wereld. De banner verdwijnt vanzelf bij herstarten of bij een nieuwe wereld. De spellogica is daarvoor niet veranderd: de ViewModel geeft alleen door wat het model al weet (`World.IsWon` en `GameSession.IsFinished`), en de fade-in staat volledig in XAML. De banner laat muisklikken door (`IsHitTestVisible="False"`), zodat de camera ook boven de banner bestuurbaar blijft.

![Winnen in een gewone wereld: de banner met uitleg](docs/experimenten/project1-gewonnen.png)

![Na de laatste wereld in de lijst](docs/experimenten/project1-alles-uitgespeeld.png)

### 5.2 De unit-testen

Het testproject `Schuiven.Game.Tests` verwijst enkel naar `Schuiven.Game`. Dat bewijst dat de spelregels zonder grafische omgeving en zonder databank werken. Elke test volgt het patroon *arrange, act, assert*, en een hulpklasse bouwt een wereld uit een paar regels tekst, zodat elke test de situatie meteen toont. Bijvoorbeeld:

```csharp
[Fact]
public void TryMove_PushTwoBoxesAtOnce_IsBlocked()
{
    var world = TestWorlds.FromRows("PBB..");

    var result = world.TryMove(Direction.Right);

    Assert.Equal(MoveResult.Blocked, result);
    Assert.Equal(new Position(0, 0), world.Player);
    Assert.True(world.HasBox(new Position(0, 1)));
    Assert.True(world.HasBox(new Position(0, 2)));
}
```

Bij elke geweigerde zet controleer ik ook dat er **niets veranderd** is: een zet die `Blocked` teruggeeft maar toch iets verplaatst, zou een verborgen fout zijn.

| Testklasse | Aantal | Wat ze bewijst |
| --- | --- | --- |
| `PositionTests` | 4 | Eén stap in elke richting |
| `WorldParserTests` | 7 | Rijen en kolommen uit width en length, de tekens, een afsluitende `\n`, `\r\n`, ontbrekende rijen, de startpositie uit de map, geen `P` |
| `WorldMovementTests` | 13 | Bewegen, muren, randen, een doos duwen, een doos tegen een muur of buiten het rooster, twee dozen geweigerd, niet trekken, een doos houdt zijn nummer |
| `WinConditionTests` | 5 | Niet gewonnen bij de start, winnen in de meest rechtse kolom op elke rij, geen zetten meer na het winnen |
| `RestartTests` | 2 | Speler en dozen terug op hun startplaats, opnieuw speelbaar na het winnen |
| `GameSessionTests` | 11 | Volgorde van de werelden, volgende wereld enkel na winnen, uitgespeeld, herstarten, een wereld kiezen |

**Resultaat:** alle 42 testen slagen. Dat zijn 32 testmethodes: een `[Theory]` met meerdere `[InlineData]`-regels telt als één methode, maar wordt per regel uitgevoerd.
![Alle 42 unit-testen geslaagd](docs/experimenten/unit-testen.png)

---

## 6. MongoDB

### 6.1 Structuur van de documenten

De werelden staan in de collectie `worlds` van de databank `schuiven`. Een document ziet er zo uit:

```json
{
  "_id": "Eerste doos",
  "order": 2,
  "length": 16,
  "width": 9,
  "map": "P.......#.......\n........#.......\n..."
}
```

- `_id` is de naam van de wereld en `order` het volgnummer dat de speelvolgorde bepaalt.
- `length` is het aantal **kolommen** (16) en `width` het aantal **rijen** (9). Omdat die namen makkelijk te verwarren zijn, zet `WorldParser` ze één keer om naar `Columns` en `Rows`.
- `map` bevat de rijen, gescheiden door `\n`: `P` is de startpositie van de speler, `.` een leeg vakje, `#` een muur en `B` een doos.

Bij het bekijken van een export van de collectie vond ik enkele onregelmatigheden, die de parser opvangt:

| Wereld | Onregelmatigheid | Hoe de parser ermee omgaat |
| --- | --- | --- |
| De meeste werelden | De map eindigt op een `\n` | Het lege stuk na de laatste `\n` wordt genegeerd |
| Twee muren | Maar 8 rijen in plaats van 9 | Ontbrekende vakjes zijn leeg |
| Omweg | `P` staat op rij 1 in plaats van linksboven | De speler start op de `P` uit de map; zonder `P` linksboven |
| Overvol | Veel dozen naast elkaar | Geen probleem voor de parser, wel een goede test: twee dozen tegelijk duwen moet geweigerd worden |

Een onbekend teken wordt een leeg vakje in plaats van een crash. Ook `\r\n` als regeleinde wordt ondersteund.

### 6.2 De connection string

De connection string staat niet in de broncode en niet in git. Ze staat in een bestand `Project1/.env`, dat in `.gitignore` staat. Het pakket DotNetEnv laadt dat bestand bij het opstarten. Er staat wel een bestand `.env.example` in git, met een voorbeeld zonder wachtwoord, zodat duidelijk is welke instelling nodig is.

### 6.3 Gedrag zonder databank

`WorldLoader` probeert eerst de online databank. Lukt dat niet, dan laadt hij de werelden uit een lokaal bestand `Levels/worlds.json`, met drie werelden: Kennismaking (geen dozen), Eerste doos (één doos) en Pakhuis (meerdere dozen).

- **Geen crash.** `WorldLoader` vangt bewust elke `Exception` op. Normaal vermijd je dat, maar hier zijn er veel mogelijke fouten (geen internet, DNS, time-out, authenticatie, ongeldige JSON), en de opgave eist dat het spel nooit crasht door de databank.
- **Snel.** De standaard wachttijd van de MongoDB-driver is 30 seconden. Ik heb die verlaagd naar 5 seconden, zodat een start zonder internet niet lijkt te hangen. Die 5 seconden gelden enkel voor het opzetten van de verbinding, niet voor het ophalen van de werelden zelf. Bij een normale internetverbinding duurt dat opzetten minder dan een seconde, en ook op een trage verbinding zelden meer dan 5. Het is een afweging: een kortere wachttijd laat je sneller spelen zonder internet, een langere geeft een heel trage verbinding meer kans. Omdat “geen internet” veel vaker voorkomt, koos ik voor 5 seconden. Het laden gebeurt asynchroon, dus het venster blijft ondertussen bruikbaar.
- **Opnieuw verbinden.** Valt het spel terug op de lokale werelden, dan verschijnt een knop “Opnieuw verbinden met de databank”. Lukt dat, dan worden de online werelden geladen en begin je bij de eerste. Lukt het niet, dan speel je gewoon verder waar je was. Zo hoef je de toepassing niet te herstarten als het internet terug is, of als de eerste verbinding toch net te traag was.
- **Duidelijke melding.** De speler ziet "De online databank is niet bereikbaar. Je speelt met de lokale werelden."

Ik heb drie situaties getest: met internet, zonder internet, en zonder `.env`-bestand. In alle drie werkt het spel zoals verwacht.

---

## 7. Bronvermelding

### Afbeeldingen (thema Verhuisdag)

| Bestand | Bron | Licentie |
| --- | --- | --- |
| `box.jpg` | [Cardboard002](https://ambientcg.com/view?id=Cardboard002), ambientCG | CC0 |
| `box-torn.jpg` | [Cardboard001](https://ambientcg.com/view?id=Cardboard001), ambientCG | CC0 |
| `wall.jpg` | [Bricks085](https://ambientcg.com/view?id=Bricks085), ambientCG | CC0 |
| `floor.jpg` | [Planks037A](https://ambientcg.com/view?id=Planks037A), ambientCG | CC0 |
| `goal.jpg` | Zelf gemaakt | – |
| `player.jpg` | [Smiley](https://wallpapercave.com/yellow-smile-wallpapers), WallpaperCave | Onbekend |

Van de ambientCG-textures gebruik ik enkel de kleurafbeelding (`_Color.jpg`) in de 1K-versie.

### Bibliotheken

- [HelixToolkit.Wpf](https://github.com/helix-toolkit/helix-toolkit) 3.1.2: camerabesturing (MIT-licentie)
- [MongoDB.Driver](https://www.nuget.org/packages/MongoDB.Driver) 3.12.0: toegang tot de databank
- [DotNetEnv](https://www.nuget.org/packages/DotNetEnv) 3.2.0: het `.env`-bestand laden
- [Microsoft.Extensions.DependencyInjection](https://www.nuget.org/packages/Microsoft.Extensions.DependencyInjection) 11.0.0: de DI-container (sinds de tweede evaluatie)
- [xUnit](https://xunit.net) 2.9.3: unit-testen

---

## 8. Aanpassingen na de eerste evaluatie

| Onderdeel | Wat ik aangepast heb | Waar |
| --- | --- | --- |
| Dependency injection, interfaces | Interfaces `IWorldLoader`, `IWorldRenderer` en `IAnimatedPieces`; samenstellen met een DI-container in plaats van met `new` | 1.2 |
| Win-conditie | Een duidelijke melding in het speelveld bij winnen en na de laatste wereld | 5.1 |