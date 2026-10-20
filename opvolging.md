
# Opvolging Applied Programming
Student: Kaï Deneubourg

> Opmerking: De opmaak ziet er per onderdeel als volgt uit:
> - [/#][ ] onderdeel

> Werkwijze:  
> Vóór de 1e evaluatie: **Jij duidt tegen de eerste deadline de onderdelen aan die je gemaakt hebt** met een x tussen de tweede [ ].  
> Na de 1e evaluatie: Wij vullen tussen de eerste [ ] je score in, waarbij de tweede [ ] terug leeg zijn.  
> Vóór de 2e evaluatie: Jij duidt tegen de **tweede deadline** de onderdelen aan die je **aangepast** hebt met een x tussen de tweede [ ].  

## Opgave 1: Schuiven 3D

### 1.1. Correct gebruik GIT (15%)

- [2/2][x] regelmatige commits
- [2/2][x] zinvolle commit messages
- [/1][x] willekeurige commit: test build


### 1.2. Architectuur (15%)

Modulair, meerlagenmodel, 'Separation of concerns'

- [/1][x] Dependency injection, interfaces
- [/2][x] MVVM design pattern
- [/2][x] scheiding der lagen, meerdere projecten
- [/-2][x] connection string niet in de broncode en niet in git

### 1.3. User interface, functionaliteit, UX (tot -10%) 

Strafpunten, max. -10

- [][ ] Layout UI: Per grafisch element zonder toelichting of duidelijke tekst: -1  
Geen vage knoppen, zwevende getallen, sneltoetsen die de gebruiker niet weet
- [][ ] Goede UX: Per (soort) runtime error: -2
- [/-2][x] camera bestuurbaar (met bib): wereld draaien, verplaatsen, in- en uitzoomen tijdens het spelen


### 1.4. Tussentijdse demo: Kubus (10%)

Ten laatste in week 3, eventueel in een aparte branch op git

- [3/3][ ] 3D kubus, getekend in WPF (geen bib)
- [3/3][ ] cameramanipulatie: draaien, zoomen, verplaatsen (eventueel met bib)
- [2/2][ ] textures voor de vlakken van de kubus
- [2/2][ ] belichting


### 1.5. Goede werking - snelheid - bugs (30%)

- [/2][x] 3D-weergave van wereld (muren, dozen, rooster) en speler (geen bib voor 3D-vormen en licht)
- [/3][x] bewegingsregels correct met pijltjestoetsen (1pt: bewegen, muren blokkeren; 2pt: 1 doos duwen; 3pt: geen 2 dozen tegelijk, niet buiten rooster, niet door muur, niet trekken)
- [/1][x] win-conditie: meest rechtse kolom bereikt, ongeacht de rij
- [/2][x] level herstarten en doorgaan naar volgend level; besturing en vooruitgang door de levels worden weergegeven
- [/2][x] werelden uit MongoDB (schuiven/worlds) uitlezen en in volgorde van volgnummer speelbaar maken, incl. lengte en breedte van het rooster
- [/1][x] databank onbereikbaar: geen crash, duidelijke melding, spel blijft bruikbaar met lokale werelden uit een bestand
- [/2][x] unit-testen voor het model: bewegingsregels, duwen van dozen, geweigerde zetten en win-conditie
- [/1][x] belichting aanpasbaar vanuit de GUI zonder herstarten van de applicatie
- [/2][x] minstens 2 thema's (eenvoudige kleuren / textures), wisselbaar zonder herladen van de applicatie en zonder herstarten van het level
- [/2][x] extra's (bijvoorbeeld: animaties van bewegingen, undo, zettenteller, knap/grappig extra thema, extra 3D-modellen, ....)


### 1.6. Experimentatie en rapportering (30%)

- [/2][x] Algemene beschrijving en vormen van experimentatie die hieronder niet vermeld worden
- [/2][x] 3D in WPF: hoe bouw je de wereld en speler op (meshes, driehoeken, normalen, texture-coördinaten)? Welke camera en welke bibliotheek voor de camerabesturing heb je gekozen en waarom?
- [/3][x] Licht: welke soorten licht heb je uitgeprobeerd (ambient, directional, point, spot)? Welke instellingen heb je aangepast en wat is het effect? Toon dit aan met voorbeelden (screenshots).
- [/3][x] Kleuren en textures: beschrijf je thema's en de gebruikte materialen (diffuse, specular, emissive). Welke experimenten heb je gedaan met kleuren en textures en wat is het resultaat? Toon dit aan met voorbeelden (screenshots).
- [/2][x] Spellogica: hoe heb je spellogica en grafische omgeving gescheiden? Welke gevallen dekken je unit-testen en wat is het resultaat?
- [/1][x] MongoDB: structuur van de documenten, hoe beheer je de connection string en hoe gedraagt je toepassing zich wanneer de databank onbereikbaar is?
- [/1][x] Bronvermelding
- [/1][x] Professionele stijl