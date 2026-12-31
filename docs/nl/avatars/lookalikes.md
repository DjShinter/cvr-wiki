---
title: "Lookalikes"
description: "Wat anderen zien als een avatar verborgen is: de Lookalike van elke geüploade avatar, de vervangende figuur, Lookalike-instellingen en tests."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

Een Lookalike is een vereenvoudigde kopie van een geüploade avatar die de servers van ChilloutVR maken. Andere spelers krijgen die kopie te zien als hun client de avatar zelf niet weergeeft. Dat gebeurt tijdens het downloaden, als de avatar vanwege afstand verborgen is, als contentfilters de avatar blokkeren of als er geen versie voor hun platform bestaat. In Unity is hiervoor geen configuratie nodig. De eigenaar bepaalt of andere spelers de Lookalike ontvangen en kan rekening houden met wat deze wel en niet kan weergeven.

## Eigenschappen van een Lookalike [#what-a-lookalike-is]

CCK 4.0.3-Preview.2 heeft geen component of instelling voor Lookalikes. De servers maken de Lookalike op basis van de geüploade avatar. Zodra een speler een avatar aantrekt, downloaden de clients van andere spelers die de Lookalike mogen tonen deze net als andere content. Zo is de kopie beschikbaar zodra de avatar zelf niet wordt weergegeven. Een client downloadt de Lookalike ook als de avatar de ingestelde groottelimieten overschrijdt, omdat die limieten alleen voor de avatar gelden.

Een Lookalike heeft maximaal drie detailniveaus. Elk niveau bestaat uit één mesh met één gecomprimeerde textuur van maximaal 8192 bij 8192 pixels. Bij een Humanoid-avatar is de mesh gekoppeld aan een kopie van het skelet, terwijl een Generic-avatar een statisch model krijgt. Het bestand bevat ook een kijkpunt en een stempunt.

Het spel rendert een Lookalike uitsluitend met zijn eigen shader en gebruikt daarbij geen materialen van de avatar. De verlichting komt van de lichtbronnen en lichtprobes in de wereld. Reflectieprobes worden niet gebruikt. Op pc krijgt het meest gedetailleerde niveau volledige shading en kan het realtime schaduwen werpen en ontvangen. De twee eenvoudigere niveaus en alle niveaus op Android gebruiken verlichting per hoekpunt zonder schaduwen. Lookalikes van andere spelers staan net als hun avatars op de laag `PlayerNetwork` (10), waardoor ze ook zichtbaar zijn in spiegels en camera's die andere spelers in beeld brengen.

## Zichtbaarheid voor andere spelers [#when-other-players-see-it]

Voor elke andere speler van wie de avatar verborgen is, kiest de client een van drie lichamen: de Lookalike van die speler, de vervangende figuur of het generieke vervangende model. De vervangende figuur is het ingebouwde vervangende model van het spel. Deze krijgt de primaire en secundaire spelerskleur en beweegt op dezelfde manier als een Lookalike.

| Situatie op de client van de andere speler | Weergave |
| --- | --- |
| De avatar staat in de wachtrij, wordt gedownload of voorbereid, of de kopie wacht op de client van de speler die de avatar draagt | Lookalike van de avatar |
| Avatar Distance Disabling verbergt de avatar (Disable Avatars at Distance of Max Shown Avatar Limit), ook nadat Unload Hidden Avatars After de avatar uit het geheugen heeft verwijderd | Lookalike van de avatar, zolang de speler in beeld is of Cull Avatars by View uitstaat |
| Cull Avatars by View verbergt de speler omdat die buiten beeld is | Niets |
| De instelling Show Avatars for, de limiet voor de downloadgrootte of uitgepakte grootte, of het filter voor de tag Flashing Effects, Screen Effects of Jumpscare blokkeert de avatar | Lookalike van de avatar |
| Er is geen bruikbare versie voor de andere speler (bijvoorbeeld bij een avatar die alleen op pc werkt en op Android wordt bekeken), de client ondersteunt de upload niet of de servers verwerken deze nog | Lookalike van de avatar |
| De andere speler heeft Force Lookalike gekozen voor de speler of de avatar | Lookalike van de avatar |
| Er is geen Lookalike beschikbaar. Er is geen Lookalike voor de avatar verzonden (bijvoorbeeld omdat de eigenaar deze heeft uitgeschakeld) of het bestand kon niet worden gedownload of gelezen | Vervangende figuur |
| De instelling Show Lookalikes for van de andere speler sluit de drager uit | Vervangende figuur |
| De kijker heeft de avatar via Force Hide verborgen | Vervangende figuur |
| De andere speler blokkeert de avatar vanwege content voor volwassenen of de tag Explicit, Suggestive, Violence, Gore of Horror, en de eigenaar heeft niet aangegeven dat de bake geen van de tags van de avatar heeft | Vervangende figuur |
| De avatar is verwijderd of de verwerking op de servers is gepauzeerd | Vervangende figuur |
| De speler draagt een Build & Test-avatar of bekijkt een voorbeeld van de eigen Lookalike | Vervangende figuur (alleen een Lookalike als de server er een verzendt) |
| De kopie van de avatar kon niet worden geladen, de verwerking op de server is mislukt of de client van de speler die de avatar draagt heeft gemeld dat het laden is mislukt | Vervangende figuur als rood hologram |

Zolang de avatar nog laadt en er geen Lookalike voor wordt weergegeven (de andere speler heeft de drager uitgesloten, er is geen Lookalike voor de avatar of de Lookalike zelf laadt nog), verschijnt de vervangende figuur als hologram.

Als een speler een Generic-avatar draagt of de eigen client geen IK voor de avatar kon instellen, vervangen de clients van andere spelers een Humanoid-Lookalike of de vervangende figuur door het generieke vervangende model van het spel, geschaald naar de lengte van de speler (zie [Schaling en culling](/avatars/scaling-and-culling)). Lookalikes van Generic-avatars blijven zoals ze zijn. Het rode hologram bij een laadfout wordt nooit vervangen.

Als een Lookalike pas beschikbaar komt terwijl een speler de avatar al draagt, schakelen andere clients over zodra de server de kopie verzendt. Zolang hun cullinginstellingen de speler verbergen, stellen die clients ook het downloaden van de avatar uit. De speler blijft als Lookalike zichtbaar totdat deze weer binnen bereik komt.

## Beweging [#how-it-moves]

Elk frame stuurt de netwerk-IK de pose van een Lookalike aan. De humanoïde bones, inclusief de vingers, volgen de pose die de client van de andere speler ontvangt. Ook de heupen volgen de via het netwerk ontvangen pose, behalve kort nadat de eigen client van de speler een nieuw lichaam heeft ingesteld. Op dat moment blijven de heupen in hun rustpositie. Bones buiten de humanoïde rig (haar, staarten, oren, rokken en accessoires) blijven in hun rustpose.

Een Lookalike heeft geen blendshapes en toont daardoor geen gezichtsuitdrukkingen, visemen, knipperende ogen of oogbewegingen. Geen enkel onderdeel van de avatar zelf draait op de Lookalike: geen schakelaars, materiaalanimaties, deeltjes, lichtbronnen, audio, Dynamic Bones, Magica Cloth, constraints of scripts.

De vingers nemen de vingerpose van de avatar over via netwerk-IK. Het resultaat van gebaaranimaties en vingertracking is dus zichtbaar, maar alleen zolang de client van de andere speler vingergegevens ontvangt. Daarvoor moet de speler binnen diens gezichtsveld en dichtbij genoeg zijn. Bij een speler die vanwege afstand of rangorde verborgen is en als Lookalike wordt weergegeven, vraagt de client alleen lichaamsgegevens op, waardoor de vingers niet meer meebewegen. Zie [Handgebaren](/avatars/hand-gestures) voor de werking van de gebaren.

De grootte volgt de huidige ooghoogte van de speler, zodat universele schaling ook op de Lookalike van toepassing is. Een Lookalike van een Generic-avatar is een statisch model dat naar de lengte van de speler wordt geschaald. Zolang de Lookalike zichtbaar is, staat het naamplaatje van de speler boven het hoofd en volgen het stem- en kijkpunt het hoofd.

## Detailniveaus [#detail-levels]

Het weergegeven detailniveau hangt af van de hoogte van de Lookalike op het scherm ten opzichte van de volledige schermhoogte. De hoogte wordt bepaald vanuit de dichtstbijzijnde camera die meetelt voor culling (zie [Camera's die meetellen](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Meest gedetailleerde niveau | Vanaf ongeveer 6% van de schermhoogte | Vanaf ongeveer 18% |
| Middelste niveau | Vanaf ongeveer 2% | Vanaf ongeveer 6% |
| Eenvoudigste niveau | Daaronder | Daaronder |
| Gelijktijdige Lookalikes op het meest gedetailleerde niveau | Onbeperkt | 20 |
| Volledige shading en realtime schaduwen | Meest gedetailleerde niveau | Geen |
| Tijdsbudget voor het opbouwen van Lookalikes per frame | 2 ms | 1 ms |

Het spel laadt eerst de twee eenvoudigere niveaus. Het laadt het meest gedetailleerde niveau pas wanneer de Lookalike daarvoor groot genoeg in beeld is en verwijdert dat niveau ongeveer 10 seconden nadat het voor het laatst nodig was. Het kan even duren voordat een Lookalike scherper wordt als een speler dichterbij komt. In een drukke instantie kan het enkele frames duren voordat nieuwe Lookalikes verschijnen.

## Contenttags en filters [#content-tags-and-filters]

De client van een andere speler gebruikt de Lookalike alleen als alle redenen om de avatar niet te tonen binnen de volgende gevallen vallen: de avatar laadt nog of is verborgen door Avatar Distance Disabling, de instelling Show Avatars for, de limiet voor de downloadgrootte of uitgepakte grootte, het filter voor de tag Flashing Effects, Screen Effects of Jumpscare, een incompatibele upload of een upload die nog wordt verwerkt, een Build & Test-avatar of Lookalike-voorbeeld, of Force Lookalike. Daarnaast moet de instelling Show Lookalikes for de speler toelaten, tenzij de andere speler Force Lookalike heeft gekozen.

Content voor volwassenen (een avatar met de tag `Explicit` of `Gore` bij een andere speler die content voor volwassenen heeft uitgeschakeld) en de filters voor de tags `Explicit`, `Suggestive`, `Violence`, `Gore` en `Horror` verbergen ook de Lookalike, tenzij de eigenaar heeft aangegeven dat de huidige bake geen van de tags van de avatar heeft. Met die instelling aan kan de Lookalike ook in deze gevallen worden getoond. Een kijker die Force Hide heeft gekozen voor de speler of bij wie de avatar niet kon worden geladen, krijgt altijd de vervangende figuur.

Volgens de officiële pagina over Lookalikes verbergt elke geblokkeerde contenttag ook de Lookalike. In de huidige build van het spel geldt dat voor Explicit, Suggestive, Violence, Gore en Horror. Een andere speler die Flashing Effects, Screen Effects of Jumpscare blokkeert, ziet de Lookalike echter wel. De volledige volgorde van de filtercontroles staat in [Contentfilters](/cck/content-filtering#mature-content-and-content-tags).

## Keuzes van spelers [#what-players-choose]

| Keuze | Locatie | Werking |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (opgeslagen als `ContentFilterLookalikes`) | Nobody, Friends of Everyone (standaard). Friends geldt als de speler die de avatar draagt op de vriendenlijst van de kijkende speler staat. Wie door deze instelling wordt uitgesloten, verschijnt als vervangende figuur op momenten waarop anders een Lookalike zichtbaar zou zijn. Wijzigingen in de instelling of de vriendenlijst gelden meteen voor iedereen in de instantie. |
| Avatar Visibility | Quick Menu, op de pagina van een speler | Force Hide, Force Lookalike, Use Content Filter (standaard) of Force Show. |
| Zelfmoderatiekeuze voor een avatar | De instelling voor zelfmoderatie van de avatar | Biedt dezelfde Lookalike-keuze, die dan geldt voor iedereen die de avatar draagt. Een keuze voor de speler heeft voorrang op een keuze voor de avatar. |
| Avatar Distance Disabling | Settings, Content Filters | Avatars die deze functie verbergt, verschijnen als Lookalike. Bij nieuwe instellingen staat deze functie aan op 25 m, ook voor vrienden (zie [Schaling en culling](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | Een spelersinstelling (`GeneralPlayerHighlightCapsule`, standaard uit, op Android altijd aan) | Bij het aanwijzen van een speler licht een capsule op in plaats van de avatar. Bij een speler die als Lookalike of vervangende figuur zichtbaar is, licht altijd de capsule op. |

Force Lookalike toont altijd de Lookalike van die speler met de status Lookalike, ook als Show Lookalikes for de drager uitsluit. De client downloadt de avatar zelf nooit. Content voor volwassenen vormt de enige uitzondering. Als de avatar de tag `Explicit` of `Gore` heeft en de andere speler content voor volwassenen heeft uitgeschakeld, luidt de status Mature. De Lookalike verschijnt dan alleen als de eigenaar heeft aangegeven dat de bake geen van de tags van de avatar heeft en Show Lookalikes for van de andere speler de drager toelaat. Anders verschijnt de vervangende figuur. Force Hide toont de vervangende figuur met de status Self Moderation en Force Show voegt de status Shown toe zodra de avatar geladen is.

## Status op het naamplaatje [#the-nameplate-status]

De reden waarom de avatar van een speler niet wordt weergegeven en de voortgang van het laden verschijnen in een korte statusregel op het naamplaatje. De regel is alleen zichtbaar als het naamplaatje zelf zichtbaar is, waarvoor de speler in beeld en binnen 25 m moet zijn. Bij een geladen avatar die vanwege afstand verborgen is, ontbreekt de status, tenzij voor de speler Force Show is gekozen (Shown) of de Lookalike die ervoor in de plaats komt nog laadt (Loading). Het spel toont precies de volgende teksten:

| Status | Betekenis |
| --- | --- |
| Queued | De avatardownload staat in de wachtrij of wacht totdat de speler weer binnen bereik komt. |
| Downloading N% | De avatar wordt gedownload. |
| Loading | De avatar is gedownload en wordt voorbereid, of de Lookalike die ervoor in de plaats komt laadt nog. |
| Waiting for wearer | De kopie is gereed en wacht totdat de eigen client van de speler die de avatar draagt deze heeft geladen en de pose en avatarinstellingen heeft verzonden (zie [Synchronisatie en opslag met AAS](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | De servers van ChilloutVR verwerken de avatar nog. |
| Processing paused | De serververwerking is gepauzeerd vanwege onderhoud. |
| Failed to load | De bundle kon niet worden geladen, de voorbereiding is mislukt (bijvoorbeeld omdat een Lua- of WASM-script de initialisatie niet binnen 30 seconden voltooide), de verwerking op de server is mislukt of de eigen client van de speler heeft gemeld dat de avatar niet kon worden geladen. |
| Removed | De avatar is niet meer beschikbaar. |
| Incompatible | Er is geen bruikbare versie voor de andere speler (verkeerd platform, niet-ondersteunde versie, geen geldige sleutel), of de speler draagt een Build & Test-avatar of bekijkt een voorbeeld van de eigen Lookalike. |
| Download size, Decompressed size | De avatar overschrijdt de limiet voor de downloadgrootte of uitgepakte grootte van de andere speler. |
| Mature | De avatar heeft de tag `Explicit` of `Gore` en de andere speler heeft content voor volwassenen uitgeschakeld. |
| Lookalike | De andere speler heeft Force Lookalike gekozen. |
| Self Moderation | De kijker heeft Force Hide gekozen voor de speler of de avatar. |
| Visibility | De instelling Show Avatars for van de andere speler verbergt de avatar. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | Een tag die de andere speler filtert. |
| Shown | De andere speler heeft Force Show gekozen en de avatar is geladen. |
| Not logged in | Het eigen naamplaatje in de inlogruimte. |

Als meerdere redenen van toepassing zijn, toont de status de eerste reden in de volgorde Self Moderation, Visibility en vervolgens de tags in bovenstaande volgorde. Het spel voegt ` +` toe, bijvoorbeeld `Visibility +`.

## Lookalike-instellingen van de eigenaar [#your-lookalike-settings]

De detailpagina van een eigen geüploade avatar bevat een Lookalike-paneel. Bij avatars van anderen ontbreekt dat paneel. Het paneel toont de Lookalike in rustpose op het meest gedetailleerde niveau dat het spel binnen ongeveer 5 seconden kon laden. Het model is te draaien door te slepen. Het paneel bevat twee schakelaars waarvan de instellingen voor die avatar op de servers van ChilloutVR worden opgeslagen. De onderstaande labels komen uit de officiële documentatie.

| Schakelaar | Werking |
| --- | --- |
| Show my Lookalike to others | Bepaalt of andere spelers de Lookalike ontvangen. Als deze instelling uitstaat, verschijnt de vervangende figuur op momenten waarop anders de Lookalike zou verschijnen. |
| My Lookalike has none of my avatar's tags | Maakt de Lookalike zichtbaar voor spelers die anders vanwege content voor volwassenen of de tag Explicit, Suggestive, Violence, Gore of Horror van de avatar de vervangende figuur zouden zien. De instelling geldt voor één bake. |

Bij het opslaan verschijnt een van de volgende meldingen:

| Melding | Betekenis |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | De instellingen zijn opgeslagen. Spelers die al in dezelfde instantie zijn, krijgen de wijziging pas nadat de eigenaar van avatar wisselt of opnieuw deelneemt. |
| This lookalike was replaced. Check the new preview before confirming. | Een nieuwere bake heeft de bekeken versie vervangen. Het paneel toont nu de nieuwe bake. |
| Could not save lookalike settings. | Het opslaan is mislukt. |
| Unable to load your lookalike settings. Try again. | Het paneel kon de instellingen niet ophalen. |

Vanuit het spel zelf is geen nieuwe bake aan te vragen. De officiële pagina [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/) beschrijft hoe de servers Lookalikes bakken, hoe een nieuwe bake via de Community Hub kan worden aangevraagd en welke materialen zich minder goed laten bakken.

## Een eigen Lookalike dragen [#wearing-your-lookalike]

Met Wear Lookalike in het paneel kan een speler de Lookalike van de avatar aantrekken, uitsluitend op de eigen client. Zo kan de speler de Lookalike in een spiegel bekijken en ermee bewegen. Hiervoor moet de speler een geüploade avatar dragen die volledig geladen is. Het spel haalt de instellingen opnieuw op, wacht maximaal 5 seconden op het meest gedetailleerde niveau en vervangt vervolgens de avatar door de Lookalike op een humanoïde rig die door de IK van de speler wordt aangestuurd (de Lookalike van een Generic-avatar wordt als statisch model gedragen). Daarna verschijnt de melding "Wearing lookalike locally".

| Melding | Betekenis |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | De speler draagt geen geüploade avatar, de avatar laadt nog, de speler draagt een Build & Test-avatar of bekijkt al een voorbeeld. |
| No owner preview is available for this avatar on this platform. | Het spel kon de Lookalike-instellingen niet ophalen of er bestaat geen Lookalike van deze avatar voor het platform van de speler. |
| The lookalike changed. Review the new bake first. | De bake is gewijzigd sinds het openen van het paneel. Het paneel toont nu de nieuwe bake. |
| Could not load the owner preview. | Bij het starten van de voorbeeldweergave is een fout opgetreden. |
| Failed to wear the lookalike. | Het bestand kon niet worden geladen of de rig kon niet worden opgebouwd. In het tweede geval laadt het spel de oorspronkelijke avatar opnieuw. |

Tijdens de voorbeeldweergave zien andere spelers de speler als lokale testavatar, met de vervangende figuur in de spelerskleuren en de status Incompatible. Ze ontvangen geen avatarinstellingen van de speler. Reload Avatar beëindigt de voorbeeldweergave door de eerder gedragen avatar opnieuw te laden. Wisselen van avatar beëindigt deze ook.

## De eigen avatar tijdens het laden [#your-own-avatar-while-it-loads]

Terwijl de eigen avatar wordt gedownload en geladen, draagt de speler de vervangende figuur als hologram in de eigen spelerskleuren, op een humanoïde rig die door de eigen IK wordt aangestuurd. De ingestelde lengte blijft bij de wissel behouden. Op het eigen naamplaatje verschijnen de statussen Queued, Downloading N% en Loading. Als de eigen avatar om welke reden dan ook niet kan worden geladen of op de eigen client is geblokkeerd, draagt de speler de vervangende figuur als rood hologram. De inlogruimte is de uitzondering. Daar verschijnt de gewone vervangende figuur met de status Not logged in. Het spel toetst de eigen avatar nooit aan de eigen groottelimieten.

In desktopmodus behoudt de weergave de afstand en richting ten opzichte van het oude kijkpunt zolang de speler de laadfiguur draagt. Zodra de nieuwe avatar geladen is, verplaatst de weergave zich geleidelijk naar het nieuwe kijkpunt.

## Weergavemogelijkheden van een bake [#what-a-bake-can-show]

Het uiterlijk van een Lookalike komt uitsluitend uit de bake, met één textuur per detailniveau die het spel met zijn eigen shader rendert. Alles waarvoor de shaders, blendshapes of animaties van de avatar tijdens het spelen nodig zijn, ontbreekt. Hetzelfde geldt voor deeltjes en alles wat een script tekent. Ook Generic-avatars krijgen een Lookalike, in de vorm van een statisch model.

De instelling voor tags wordt per bake opgeslagen en geldt dus voor de bake die in het paneel zichtbaar was. Bij een ontbrekende, onbeschikbare of beschadigde Lookalike verschijnt de vervangende figuur. Als er voor het platform van een andere speler geen versie van de avatar beschikbaar is, kan die speler desondanks de Lookalike zien als er een beschikbaar is.

## Pointers, markering en scripts [#pointers-highlighting-and-scripts]

Een speler die op een client als Lookalike of vervangende figuur zichtbaar is, heeft daar geen colliders, pointers of contacten van de avatar. Het spel voegt deze ook niet toe aan het vervangende model. Alleen de spelerscapsule blijft over. De handen en het hoofd van die speler kunnen op de client dus geen triggers of contacten activeren totdat de avatar zelf zichtbaar is. De vervangende figuur die de speler zelf draagt tijdens het laden van de eigen avatar heeft een humanoïde rig en krijgt wel de contacten die het spel aanmaakt.

Scripts krijgen geen avatar te zien voor een speler van wie de avatar op die client niet geladen is. In WASM geeft `Player.GetWornAvatar()` de waarde `null` terug zolang de avatar nog laadt, op de speler wacht, geblokkeerd of gefilterd is, geforceerd als Lookalike wordt weergegeven of na langdurige onzichtbaarheid uit het geheugen is verwijderd. Voor een speler die alleen vanwege afstand of rangorde verborgen is en als Lookalike verschijnt, geeft de functie nog steeds de avatar terug, met een inactief hoofdobject, totdat de avatar uit het geheugen is verwijderd (zie [Animator-parameters](/avatars/animator-parameters#scripting-view)). Lua activeert de gebeurtenissen voor het laden en verwijderen van een avatar uitsluitend voor echte avatars, nooit voor een Lookalike of de vervangende figuur. Het kijkpunt en stempunt van een andere speler (in WASM `Player.GetViewPoint()` en `GetVoicePoint()`) volgen het hoofd van de Lookalike zolang deze zichtbaar is.

## Logregels [#log-lines]

De volgende regels in `Player.log` (zie [Logbestanden van het spel](/logs/)) verklaren waarom een Lookalike niet verscheen of niet kon worden gedragen.

| Logregel | Betekenis |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | Het gedownloade bestand kon niet worden ontsleuteld of gelezen (bij een mislukte download staat er in plaats daarvan `Unable to finish download job for lookalike/<id>` in het logbestand). Mogelijke redenen zijn `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` en `Lookalike file ended early`. Als dit bij het eerste laden van de Lookalike gebeurt, toont de client die de melding geeft de vervangende figuur. Gebeurt het later bij het meest gedetailleerde niveau, dan blijft de Lookalike op de eenvoudigere niveaus beschikbaar. |
| `Lookalike for avatar <id> could not be created: <reason>` | Het bestand is gelezen, maar een detailniveau kon niet worden opgebouwd. Dezelfde regel geldt. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (of `its rig could not be built`) | Wear Lookalike is mislukt. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | De rig voor Wear Lookalike kon niet worden opgebouwd, bijvoorbeeld bij `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | De voorbeeldweergave in het Lookalike-paneel is mislukt. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | De server heeft een avatar aangekondigd waarvan de verwerking is mislukt. Vermeld bij een melding van het probleem het ID van de taak. |

## Testprocedure [#testing]

1. Open de detailpagina van de geüploade avatar en vervolgens het Lookalike-paneel. Draai het voorbeeld om de bake te controleren.
2. Druk op Wear Lookalike, beweeg en bekijk de Lookalike in een spiegel om te zien hoe het model vervormt.
3. Herlaad de avatar en neem vervolgens met een tweede client of een vriend deel aan een instantie. Stel op die andere client in het Quick Menu de optie Avatar Visibility voor de speler van de geteste avatar in op Force Lookalike en controleer of de Lookalike met de status Lookalike verschijnt. Maak handgebaren dichtbij de andere speler. De vingers van de Lookalike volgen die van de avatar, maar het gezicht beweegt niet.
4. Controleer bij een avatar met contenttags de weergave via een account dat deze tags blokkeert, zowel voor als na het wijzigen van de instelling voor tags. Andere spelers krijgen de opgeslagen wijziging pas nadat de speler van avatar wisselt of opnieuw deelneemt aan de instantie.
5. Zet Avatar Visibility terug op Use Content Filter.

## Verwante onderwerpen [#related]

[Schaling en culling](/avatars/scaling-and-culling) behandelt het verbergen van avatars op afstand en Generic-avatars, [Contentfilters](/cck/content-filtering) de filters en de volgorde van hun controles, en [Hulpmiddelen voor testen en prestaties](/cck/testing-and-performance#local-test-avatars-and-other-players) wat andere spelers tijdens het testen zien.
