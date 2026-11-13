
# Opvolging Applied Programming
Student: Kaï Deneubourg

> Opmerking: De opmaak ziet er per onderdeel als volgt uit:
> - [/#][ ] onderdeel

## Opgave 1: Schuiven 3D

> Werkwijze:  
> Vóór de 1e evaluatie: **Jij duidt tegen de eerste deadline de onderdelen aan die je gemaakt hebt** met een x tussen de tweede [ ].  
> Na de 1e evaluatie: Wij vullen tussen de eerste [ ] je score in, waarbij de tweede [ ] terug leeg zijn.  
> Vóór de 2e evaluatie: Jij duidt tegen de **tweede deadline** de onderdelen aan die je **aangepast** hebt met een x tussen de tweede [ ].  

### 1.1. Correct gebruik GIT (15%)

- [2/2][ ] regelmatige commits
- [2/2][ ] zinvolle commit messages
- [1/1][ ] willekeurige commit: test build


### 1.2. Architectuur (15%)

Modulair, meerlagenmodel, 'Separation of concerns'

- [0,5/1][x] Dependency injection, interfaces
- [2/2][ ] MVVM design pattern
- [2/2][ ] scheiding der lagen, meerdere projecten
- [0/-2][ ] connection string niet in de broncode en niet in git

### 1.3. User interface, functionaliteit, UX (tot -10%) 

Strafpunten, max. -10

- [][ ] Layout UI: Per grafisch element zonder toelichting of duidelijke tekst: -1  
Geen vage knoppen, zwevende getallen, sneltoetsen die de gebruiker niet weet
- [][ ] Goede UX: Per (soort) runtime error: -2
- [/-2][ ] camera bestuurbaar (met bib): wereld draaien, verplaatsen, in- en uitzoomen tijdens het spelen


### 1.4. Tussentijdse demo: Kubus (10%)

Ten laatste in week 3, eventueel in een aparte branch op git

- [3/3][ ] 3D kubus, getekend in WPF (geen bib)
- [3/3][ ] cameramanipulatie: draaien, zoomen, verplaatsen (eventueel met bib)
- [2/2][ ] textures voor de vlakken van de kubus
- [2/2][ ] belichting


### 1.5. Goede werking - snelheid - bugs (30%)

- [2/2][ ] 3D-weergave van wereld (muren, dozen, rooster) en speler (geen bib voor 3D-vormen en licht)
- [3/3][ ] bewegingsregels correct met pijltjestoetsen (1pt: bewegen, muren blokkeren; 2pt: 1 doos duwen; 3pt: geen 2 dozen tegelijk, niet buiten rooster, niet door muur, niet trekken)
- [0,5/1][ ] win-conditie: meest rechtse kolom bereikt, ongeacht de rij
- [2/2][ ] level herstarten en doorgaan naar volgend level; besturing en vooruitgang door de levels worden weergegeven
- [2/2][ ] werelden uit MongoDB (schuiven/worlds) uitlezen en in volgorde van volgnummer speelbaar maken, incl. lengte en breedte van het rooster
- [1/1][ ] databank onbereikbaar: geen crash, duidelijke melding, spel blijft bruikbaar met lokale werelden uit een bestand
- [2/2][ ] unit-testen voor het model: bewegingsregels, duwen van dozen, geweigerde zetten en win-conditie
- [1/1][ ] belichting aanpasbaar vanuit de GUI zonder herstarten van de applicatie
- [2/2][ ] minstens 2 thema's (eenvoudige kleuren / textures), wisselbaar zonder herladen van de applicatie en zonder herstarten van het level
- [2/2][ ] extra's (bijvoorbeeld: animaties van bewegingen, undo, zettenteller, knap/grappig extra thema, extra 3D-modellen, ....)


### 1.6. Experimentatie en rapportering (30%)

- [2/2][ ] Algemene beschrijving en vormen van experimentatie die hieronder niet vermeld worden
- [2/2][ ] 3D in WPF: hoe bouw je de wereld en speler op (meshes, driehoeken, normalen, texture-coördinaten)? Welke camera en welke bibliotheek voor de camerabesturing heb je gekozen en waarom?
- [3/3][ ] Licht: welke soorten licht heb je uitgeprobeerd (ambient, directional, point, spot)? Welke instellingen heb je aangepast en wat is het effect? Toon dit aan met voorbeelden (screenshots).
- [3/3][ ] Kleuren en textures: beschrijf je thema's en de gebruikte materialen (diffuse, specular, emissive). Welke experimenten heb je gedaan met kleuren en textures en wat is het resultaat? Toon dit aan met voorbeelden (screenshots).
- [2/2][ ] Spellogica: hoe heb je spellogica en grafische omgeving gescheiden? Welke gevallen dekken je unit-testen en wat is het resultaat?
- [1/1][ ] MongoDB: structuur van de documenten, hoe beheer je de connection string en hoe gedraagt je toepassing zich wanneer de databank onbereikbaar is?
- [1/1][ ] Bronvermelding
- [1/1][ ] Professionele stijl

## Opgave 2: Genereren van werelden

> Werkwijze:  
> Vóór de 2e evaluatie: **Jij duidt tegen de tweede deadline de onderdelen aan die je gemaakt hebt** met een x tussen de tweede [ ].  
> Na de 2e evaluatie: Wij vullen tussen de eerste [ ] je score in, waarbij de tweede [ ] terug leeg zijn.  
> Heb je een tekort en werk je verder naar EP3: Jij duidt tegen de **EP3 deadline** de onderdelen aan die je **aangepast** hebt met een x tussen de tweede [ ].  

### 2.1. Correct gebruik GIT (15%)

- [/2][x] regelmatige commits
- [/2][x] zinvolle commit messages
- [/1][x] willekeurige commit: test build


### 2.2. Architectuur (15%)

Modulair, meerlagenmodel, 'Separation of concerns'

- [/1][x] Dependency injection, interfaces
- [/1][x] MVVM design pattern
- [/1][x] scheiding der lagen: solvers en generators in een eigen project, niet in de GUI en niet bij de spellogica
- [/1][x] uitwisselbaarheid: een nieuwe solver of generator toevoegen vereist geen (grote) aanpassingen aan het dashboard
- [/1][x] model van opdracht 1 hergebruikt (niet gekopieerd), minimale aanpassingen
- [/-2][x] connection string niet in de broncode en niet in git

### 2.3. User interface, functionaliteit, UX (tot -10%) 

Strafpunten, max. -10

- [][ ] Layout UI: Per grafisch element zonder toelichting of duidelijke tekst: -1  
Geen vage knoppen, zwevende getallen, instellingen waarvan de gebruiker niet weet wat ze doen, sneltoetsen die de gebruiker niet kan raden
- [][ ] Goede UX: Per (soort) runtime error: -2
- [/-2][x] dashboard reageert niet terwijl een of meerdere solvers of generators aan het werk zijn, je applicatie kan niet op elk moment direct worden gesloten


### 2.4. Tussentijdse demo: Solver (10%)

Ten laatste in het labo van week 6, eventueel in een aparte branch op git.  
De evaluatie van dit onderdeel gebeurt tijdens het labo en is finaal. 

- [2/2][ ] wereld inladen, bijvoorbeeld uit de MongoDB-databank van opdracht 1
- [3/3][ ] minstens één zoekalgoritme dat de wereld oplost
- [2/2][ ] visualisatie van de gevonden oplossing (stap voor stap of als animatie)
- [1/1][ ] de nodige rekentijd wordt weergegeven
- [2/2][ ] duidelijke melding wanneer geen oplossing gevonden wordt binnen de gekozen grens


### 2.5. Goede werking - snelheid - bugs (30%)

- [/3][x] solver: minstens één zoekalgoritme uit de les (of variant) geeft een oplossing terug als een reeks van zetten met minstens de rekentijd; instelbare grens (max. rekentijd or max. aantal toestanden) zonder blokkeren of crashen
- [/2][x] generator: local search-algoritme uit de les met eigen voorstelling, buurfunctie en acceptatieregel; gegenereerde werelden zijn altijd oplosbaar
- [/1][x] evaluatiefunctie voor "moeilijkheid" bestaande uit meer dan één meetwaarde
- [/1][x] belangrijke parameters van de generator zijn instelbaar (bv. aantal herstarts, starttemperatuur, afkoelschema) via de GUI
- [/2][x] dashboard: één of meerdere parallelle generators starten en op elk moment netjes stoppen, met verschillende algoritmes of instellingen via de GUI te kiezen
- [/2][x] vooruitgang van elke generator opvolgen (huidige en beste score, aantal iteraties, verstreken tijd; eventueel als grafiek)
- [/2][x] overzicht van gevonden werelden met score, gebruikte generator en instellingen, lengte van de oplossing (eventueel extra eigenschappen uit de evaluatiefunctie)
- [/1][x] gevonden wereld selecteren, bekijken en de oplossing ervan visualiseren
- [/1][x] gevonden werelden bewaren (bv. in een bestand) en later opnieuw laden of spelen
- [/2][x] extra's (bijvoorbeeld: meer solvers/generators dan minimaal gevraagd, grafieken van de vooruitgang, resultaten vergelijken naast elkaar, gegenereerde werelden spelen in de 3D-toepassing van opdracht 1, ....)


### 2.6. Experimentatie en rapportering (30%)

- [/2][x] Algemene beschrijving en vormen van experimentatie die hieronder niet vermeld worden
- [/1][x] Model en toestandsvoorstelling: hoe heb je het model van opdracht 1 hergebruikt? Pas je het model aan of gebruik je een omzetfunctie? Hoe maak je een toestand compact, snel vergelijkbaar en hashbaar?
- [/3][x] Solvers: vergelijking van minstens twee zoekalgoritmes of varianten (bv. heuristieken voor A*, met/zonder knippen van gekende toestanden). Rekentijd, aantal bekeken toestanden, geheugengebruik en lengte van de oplossing voor de werelden uit de databank, in tabelvorm en besproken.
- [/3][x] Generators: vergelijking van minstens twee local search-algoritmes of één algoritme met significant verschillende instellingen. Hoe snel wordt een goede wereld gevonden? Hoe vaak blijft het vastzitten in een lokaal optimum? Welk effect hebben de parameters? Welke buurfuncties heb je uitgeprobeerd? Onderbouwd met metingen (tabellen, grafieken).
- [/3][x] Evaluatiefunctie: hoe meet je "moeilijkheid", welke alternatieven heb je uitgeprobeerd en waarom koos je voor je uiteindelijke versie? Toon enkele gegenereerde werelden en bespreek of ze echt moeilijk zijn (screenshots).
- [/1][x] Bronvermelding
- [/1][x] Professionele stijl
