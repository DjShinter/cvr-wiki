---
title: "Lookalikes"
description: "Vad andra spelare ser när avataren inte visas: en Lookalike från varje uppladdad avatar, reservfigur, avatarägarens Lookalike-inställningar och testning."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "43b9e84eaffb"
---

En Lookalike är en förenklad kopia av en uppladdad avatar som ChilloutVR:s servrar skapar. Andra spelares klienter visar kopian i avatarens ställe när själva avataren inte visas, till exempel under nedladdning, när den döljs på grund av avstånd, när innehållsfiltren blockerar den eller när en version för spelarens plattform saknas. Funktionen kräver ingen konfiguration i Unity. Avatarens ägare bestämmer om kopian ska vara tillgänglig för andra spelare, och behöver därför känna till vad den kan visa och vilka begränsningar den har.

## Lookalikes uppbyggnad [#what-a-lookalike-is]

CCK 4.0.3-Preview.2 har inga komponenter eller inställningar för Lookalikes. Servrarna skapar kopian från den uppladdade avataren. När en spelare tar på sig en avatar hämtar varje klient som kan komma att visa dess Lookalike kopian precis som annat innehåll, så att den finns till hands när själva avataren inte visas. Klienten hämtar kopian även om avataren överskrider dess storleksgränser, eftersom gränserna bara gäller avataren.

En Lookalike har upp till tre detaljnivåer. Varje nivå består av en mesh med en komprimerad textur på högst 8192 gånger 8192 pixlar. För en humanoid avatar är meshen skinnad till en kopia av avatarens skelett. För en generisk avatar används en statisk modell. Filen innehåller även en vypunkt och en röstposition.

Spelet renderar en Lookalike med sin egen shader, oberoende av avatarens material. Kopian belyses av världens ljuskällor och ljusprober. Reflektionsprober används inte. På PC får den högsta detaljnivån fullständig shading och både kastar och tar emot skuggor i realtid. De två enklare nivåerna, liksom alla nivåer på Android, använder belysning per vertex utan skuggor. Andra spelares Lookalikes renderas på lagret `PlayerNetwork` (10), precis som deras avatarer, så speglar och kameror som visar andra spelare visar även Lookalikes.

## Visning för andra spelare [#when-other-players-see-it]

För varje annan spelare vars avatar inte visas väljer den betraktande spelarens klient en av tre modeller: spelarens Lookalike, reservfiguren eller den generiska ersättningsmodellen. Reservfiguren är spelets inbyggda ersättningsfigur. Den färgas med spelarens primära och sekundära spelarfärg och rör sig på samma sätt som en Lookalike.

| Situation hos den betraktande klienten | Vad den andra spelaren ser |
| --- | --- |
| Avataren står i kö, hämtas eller förbereds, eller den lokala kopian väntar på bärarens klient | Avatarens Lookalike |
| Avatar Distance Disabling döljer avataren (Disable Avatars at Distance eller Max Shown Avatar Limit), även efter att Unload Hidden Avatars After har tagit den ur minnet | Avatarens Lookalike, så länge bäraren är i synfältet eller Cull Avatars by View är avstängt |
| Cull Avatars by View döljer bäraren eftersom spelaren är utanför synfältet | Ingenting |
| Inställningen Show Avatars for, gränsen för nedladdningsstorlek eller dekomprimerad storlek, eller taggfiltret Flashing Effects, Screen Effects eller Jumpscare blockerar avataren | Avatarens Lookalike |
| Användbar version saknas (till exempel en avatar enbart för PC som visas på Android), den uppladdade avataren är inkompatibel med klienten eller servrarna bearbetar den fortfarande | Avatarens Lookalike |
| Betraktaren har valt Force Lookalike för spelaren eller avataren | Avatarens Lookalike |
| Ingen Lookalike finns tillgänglig, eftersom ingen skickades för avataren (till exempel för att ägaren stängt av den) eller filen inte gick att hämta eller läsa | Reservfiguren |
| Betraktarens inställning Show Lookalikes for omfattar inte bäraren | Reservfiguren |
| Betraktaren har valt Force Hide för avataren | Reservfiguren |
| Betraktaren blockerar avataren på grund av vuxeninnehåll eller taggen Explicit, Suggestive, Violence, Gore eller Horror, och ägaren har inte markerat att den bakade kopian saknar avatarens samtliga taggar | Reservfiguren |
| Avataren har tagits bort eller bearbetningen på servern har pausats | Reservfiguren |
| Spelaren bär en Build & Test-avatar eller förhandsvisar sin egen Lookalike | Reservfiguren (en Lookalike bara om servern skickar en) |
| Inläsningen av den lokala kopian misslyckades, bearbetningen på servern misslyckades eller bärarens egen klient rapporterade att avataren inte gick att läsa in | Reservfiguren som rött hologram |

Medan avataren läses in och ingen Lookalike visas i dess ställe (betraktarens inställningar utesluter bäraren, en Lookalike saknas för avataren eller kopian håller fortfarande på att läsas in) visas reservfiguren som ett hologram.

Om spelaren bär en generisk avatar, eller en avatar som spelarens egen klient inte kunde konfigurera IK för, ersätter de betraktande klienterna en humanoid Lookalike eller reservfiguren med spelets generiska ersättningsmodell, skalad till spelarens längd (se [Skalning och synlighetsbegränsning](/avatars/scaling-and-culling)). En Lookalike från en generisk avatar används som den är och det röda hologrammet som markerar fel ersätts aldrig.

Om en Lookalike blir tillgänglig först när spelaren redan bär avataren byter andra klienter till kopian så snart servern skickar den. Medan deras inställningar för synlighetsbegränsning döljer spelaren skjuter klienterna även upp nedladdningen av avataren. Spelaren visas därför som Lookalike tills avståndet åter är tillräckligt kort.

## Rörelser [#how-it-moves]

Varje bildruta uppdateras ställningen på en Lookalike utifrån bärarens IK-data från nätverket. Benen i humanoidriggen, inklusive fingrarna, följer den ställning som den betraktande klienten tar emot. Även höfterna följer ställningen från nätverket, förutom under ett kort ögonblick alldeles efter att bärarens egen klient har bytt kropp, då de behåller sitt viloläge. Ben utanför humanoidriggen (hår, svansar, öron, kjolar och tillbehör) stannar i viloläget.

En Lookalike saknar blendshapes och återger därför inga ansiktsuttryck, visem, blinkningar eller ögonrörelser. Avatarens funktioner körs inte på kopian, varken växlingslägen, materialanimationer, partiklar, ljuskällor, ljud, Dynamic Bones, Magica Cloth, constraints eller skript.

Fingrarna kopierar avatarens fingerställning från IK-data som överförs över nätverket. Gestanimationer och fingerspårning syns därför på kopian så länge betraktarens klient tar emot fingerdata. Det kräver att bäraren är i synfältet och tillräckligt nära. När en spelare döljs på grund av avstånd eller rang och visas som Lookalike begär den betraktande klienten bara kroppsdata, så fingrarna slutar följa avatarens rörelser. Se [Handgester](/avatars/hand-gestures) för gesttolkningen.

Storleken följer bärarens aktuella ögonhöjd, så universell avatarskalning gäller även för kopian. En Lookalike från en generisk avatar är en statisk modell som skalas till spelarens längd. När en Lookalike visas sitter spelarens namnskylt ovanför modellens huvud, och spelarens röst och vypunkt följer huvudet.

## Detaljnivåer [#detail-levels]

Vilken nivå betraktaren ser beror på hur hög hela modellen framstår i förhållande till bildens höjd, sett från den närmaste kameran som ingår i synlighetsbegränsningen (se [Kameror som räknas](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Högsta detaljnivån | Från cirka 6 % av bildens höjd | Från cirka 18 % |
| Mellannivån | Från cirka 2 % | Från cirka 6 % |
| Enklaste nivån | Under den gränsen | Under den gränsen |
| Samtidiga Lookalikes på högsta detaljnivån | Ingen gräns | 20 |
| Fullständig shading och skuggor i realtid | Högsta detaljnivån | Ingen nivå |
| Tidsbudget för att bygga Lookalikes per bildruta | 2 ms | 1 ms |

Spelet läser först in de två enklare nivåerna och läser bara in den högsta detaljnivån när en Lookalike är tillräckligt stor i bilden. Den tas ur minnet igen cirka 10 sekunder efter att den senast behövdes. Det kan dröja ett ögonblick innan en Lookalike blir skarpare när någon närmar sig den, och i en välbesökt instans kan det ta några bildrutor innan nya Lookalikes visas.

## Innehållstaggar och filter [#content-tags-and-filters]

En betraktande klient använder spelarens Lookalike bara om samtliga skäl till att avataren inte visas hör till följande: avataren läses fortfarande in eller döljs av Avatar Distance Disabling, inställningen Show Avatars for, gränsen för nedladdningsstorlek eller dekomprimerad storlek, taggfiltret Flashing Effects, Screen Effects eller Jumpscare, inkompatibel uppladdning eller pågående bearbetning, en Build & Test-avatar eller förhandsvisning av Lookalike, eller Force Lookalike. Dessutom måste betraktarens inställning Show Lookalikes for omfatta bäraren, om inte Force Lookalike har valts för spelaren.

Vuxeninnehåll (en avatar med taggen `Explicit` eller `Gore` när betraktaren har stängt av vuxeninnehåll) och taggfiltren `Explicit`, `Suggestive`, `Violence`, `Gore` och `Horror` döljer även kopian, om inte ägaren har markerat att den aktuella bakade kopian saknar avatarens samtliga taggar. Med det alternativet aktiverat tillåts Lookalikes även i dessa fall. Betraktare som valt Force Hide för spelaren eller vars kopia av avataren inte gick att läsa in får alltid reservfiguren.

På den officiella sidan om Lookalikes står det att alla blockerade innehållstaggar även döljer kopian. I den aktuella spelbuilden gäller detta Explicit, Suggestive, Violence, Gore och Horror, medan betraktare som blockerar Flashing Effects, Screen Effects eller Jumpscare fortfarande ser kopian. Den fullständiga ordningen för filterkontrollerna beskrivs på sidan [Innehållsfiltrering](/cck/content-filtering#mature-content-and-content-tags).

## Spelarnas inställningar [#what-players-choose]

| Val | Plats | Funktion |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (sparas som `ContentFilterLookalikes`) | Nobody, Friends eller Everyone (standard). Friends innebär att spelaren som bär avataren finns i betraktarens vänlista. Spelare som inte omfattas visas med reservfiguren där deras Lookalike annars skulle visas. Ändringar av inställningen eller vänlistan gäller omedelbart alla i instansen. |
| Avatar Visibility | Quick Menu, på en spelares sida | Force Hide, Force Lookalike, Use Content Filter (standard) eller Force Show. |
| Individuell moderering för en avatar | Avatarens inställning för individuell moderering | Samma möjlighet att välja Lookalike, som då gäller alla som bär avataren. Valet för en spelare har företräde framför valet för avataren. |
| Avatar Distance Disabling | Settings, Content Filters | Avatarer som döljs av inställningen visas som Lookalikes. Med nya inställningar är den aktiverad vid 25 m, även för vänner (se [Skalning och synlighetsbegränsning](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | En spelarinställning (`GeneralPlayerHighlightCapsule`, avstängd som standard, alltid aktiverad på Android) | En kapsel markeras när spelaren pekar på någon, i stället för avataren. Kapseln används alltid när spelaren visas som Lookalike eller reservfigur. |

Force Lookalike visar alltid spelarens Lookalike med statusen Lookalike, även om spelaren inte omfattas av Show Lookalikes for, och avataren hämtas aldrig på betraktarens klient. Undantaget är vuxeninnehåll. Om avataren har taggen `Explicit` eller `Gore` och betraktaren har stängt av vuxeninnehåll visas statusen Mature. Kopian visas då bara om ägaren har markerat att den bakade kopian saknar avatarens samtliga taggar och betraktarens inställning Show Lookalikes for omfattar bäraren. Annars visas reservfiguren. Force Hide visar reservfiguren med statusen Self Moderation och Force Show lägger till statusen Shown när avataren har lästs in.

## Status på namnskylten [#the-nameplate-status]

En kort statusrad på spelarens namnskylt anger varför spelarens avatar inte visas eller hur långt inläsningen har kommit. Raden visas bara när själva namnskylten visas, vilket kräver att spelaren är i synfältet och inom 25 m. När en inläst avatar döljs på grund av avstånd visas ingen status, såvida inte betraktaren valt Force Show (Shown) eller den Lookalike som visas i avatarens ställe fortfarande läses in (Loading). Följande texter återges ordagrant från spelet.

| Status | Villkor |
| --- | --- |
| Queued | Nedladdningen av avataren står i kö eller väntar tills spelaren åter är tillräckligt nära. |
| Downloading N% | Avataren hämtas. |
| Loading | Avataren har hämtats och förbereds, eller den Lookalike som visas i dess ställe läses fortfarande in. |
| Waiting for wearer | Kopian är klar och väntar tills bärarens egen klient har läst in avataren och skickat dess ställning och avatarinställningar (se [Synkronisering och profiler i AAS](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | ChilloutVR:s servrar bearbetar fortfarande avataren. |
| Processing paused | Bearbetningen på servern har pausats för underhåll. |
| Failed to load | Paketet gick inte att läsa in, förberedelserna misslyckades (till exempel om ett Lua- eller WASM-skript inte hann slutföra konfigurationen inom 30 sekunder), serverbearbetningen misslyckades eller bärarens egen klient rapporterade att avataren inte gick att läsa in. |
| Removed | Avataren är inte längre tillgänglig. |
| Incompatible | Användbar version saknas för betraktaren (fel plattform, version utan stöd eller ingen giltig nyckel), eller spelaren bär en Build & Test-avatar eller förhandsvisar sin Lookalike. |
| Download size, Decompressed size | Avataren överskrider betraktarens gräns för nedladdningsstorlek eller dekomprimerad storlek. |
| Mature | Avataren har taggen `Explicit` eller `Gore` och betraktaren har stängt av vuxeninnehåll. |
| Lookalike | Betraktaren har valt Force Lookalike. |
| Self Moderation | Betraktaren har valt Force Hide för spelaren eller avataren. |
| Visibility | Betraktarens inställning Show Avatars for döljer avataren. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | En tagg som betraktaren filtrerar bort. |
| Shown | Betraktaren har valt Force Show och avataren har lästs in. |
| Not logged in | Den egna namnskylten i inloggningsrummet. |

När flera skäl gäller samtidigt anges det första i ordningen Self Moderation, Visibility och därefter taggarna i ordningen ovan. Spelet lägger till ` +`, till exempel `Visibility +`.

## Avatarägarens Lookalike-inställningar [#your-lookalike-settings]

Detaljsidan för en egen uppladdad avatar innehåller en Lookalike-panel. På andra spelares avatarer saknas panelen. Den visar kopian i viloläge på den högsta detaljnivå som spelet hann läsa in under cirka 5 sekunder. Modellen kan vridas genom att dra i den. Panelen har två kryssrutor vars värden sparas för avataren på ChilloutVR:s servrar. Tabellen återger namnen i den officiella dokumentationen.

| Inställning | Funktion |
| --- | --- |
| Show my Lookalike to others | Avgör om andra spelare över huvud taget får avatarens Lookalike. Om inställningen är avstängd får de ingen kopia och ser reservfiguren där kopian annars skulle visas. |
| My Lookalike has none of my avatar's tags | Gör kopian synlig för spelare som annars skulle få reservfiguren på grund av avatarens vuxeninnehåll eller taggen Explicit, Suggestive, Violence, Gore eller Horror. Inställningen gäller en enskild bakad kopia. |

Vid sparning visas något av dessa meddelanden.

| Meddelande | Betydelse |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Inställningarna sparades. Spelare som redan är i samma instans får ändringen först när bäraren byter avatar eller återansluter. |
| This lookalike was replaced. Check the new preview before confirming. | En nyare bakad kopia har ersatt den som förhandsvisades. Panelen visar nu den nya kopian. |
| Could not save lookalike settings. | Inställningarna gick inte att spara. |
| Unable to load your lookalike settings. Try again. | Panelen kunde inte hämta inställningarna. |

Spelet kan inte självt begära en ny bakning. Hur servrarna bakar Lookalikes, hur en ny bakning begärs via Community Hub och vilka material som är svåra att baka beskrivs på den officiella sidan [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/).

## Användning av den egna Lookalike-modellen [#wearing-your-lookalike]

Med Wear Lookalike i panelen tar spelaren på sig den aktuella avatarens Lookalike, enbart på den egna klienten, för att kunna röra sig och granska kopian i en spegel. Det kräver att spelaren redan bär en färdiginläst, uppladdad avatar. Spelet hämtar inställningarna på nytt, väntar upp till 5 sekunder på högsta detaljnivån och ersätter sedan avataren med kopian på en humanoidrigg som styrs av spelarens IK (en Lookalike från en generisk avatar används som statisk modell). Därefter visas meddelandet "Wearing lookalike locally".

| Meddelande | Betydelse |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | Spelaren bär ingen uppladdad avatar, avataren läses fortfarande in, spelaren bär en Build & Test-avatar eller en förhandsvisning pågår redan. |
| No owner preview is available for this avatar on this platform. | Spelet kunde inte hämta Lookalike-inställningarna, eller en kopia av avataren saknas för spelarens plattform. |
| The lookalike changed. Review the new bake first. | Kopian har bakats om sedan panelen öppnades. Panelen visar nu den nya kopian. |
| Could not load the owner preview. | Ett fel uppstod när förhandsvisningen startades. |
| Failed to wear the lookalike. | Filen gick inte att läsa in eller riggen gick inte att bygga. I det senare fallet läses avataren in igen. |

Under förhandsvisningen ser andra spelare bäraren som vid ett lokalt test, med reservfiguren i spelarens färger och statusen Incompatible. De får inga av spelarens avatarinställningar. Reload Avatar avslutar förhandsvisningen genom att läsa in den avatar som spelaren bar tidigare. Även ett avatarbyte avslutar förhandsvisningen.

## Den egna avataren under inläsning [#your-own-avatar-while-it-loads]

Medan den egna avataren hämtas och läses in bär spelaren reservfiguren i sina spelarfärger, renderad som ett hologram, på en humanoidrigg som styrs av spelarens IK. Den valda längden behålls vid bytet. På den egna namnskylten visas statusen Queued, Downloading N% och Loading. Om avataren inte går att läsa in eller blockeras på den egna klienten visas reservfiguren som ett rött hologram, oavsett orsak utom i inloggningsrummet. Där används den vanliga reservfiguren med statusen Not logged in. Den egna avataren kontrolleras aldrig mot de egna storleksgränserna.

I skrivbordsläge behåller vyn sin förskjutning från den tidigare vypunkten medan spelaren bär reservfiguren under inläsningen. Vyn övergår sedan mjukt till den nya avatarens vypunkt när avataren har lästs in.

## Den bakade kopians begränsningar [#what-a-bake-can-show]

Utseendet på en Lookalike kommer helt från den bakade kopian, med en textur per nivå som renderas med spelets shader. Sådant som kräver avatarens egna shaders vid körtid, blendshapes eller animationer kan inte visas. Detsamma gäller partiklar och allt som ritas av skript. Även generiska avatarer får Lookalikes, som då är statiska.

Tagginställningen sparas per bakad kopia och gäller alltså den kopia som visades i panelen. Om en Lookalike saknas, är otillgänglig eller är skadad visas reservfiguren. Även en avatar som saknar en version för betraktarens plattform visas som Lookalike när en kopia finns tillgänglig.

## Pekare, markering och skript [#pointers-highlighting-and-scripts]

En spelare som visas som Lookalike eller reservfigur på en annan spelares klient saknar avatarens colliders, pekare och kontakter där. Spelet lägger inte till några sådana på ersättningsmodellen. Bara spelarkapseln finns kvar, så händerna och huvudet kan inte aktivera triggers eller kontakter på den betraktande klienten förrän avataren visas. Reservfiguren som spelaren själv bär medan den egna avataren läses in har en humanoidrigg och får spelets automatiskt skapade kontakter.

Skript har ingen avatar för en spelare vars avatar inte har lästs in på klienten. I WASM returnerar `Player.GetWornAvatar()` värdet `null` medan avataren läses in, väntar på bäraren, är blockerad eller filtrerad, tvingas visas som Lookalike eller har tagits ur minnet efter att ha varit dold för länge. För en spelare som visas som Lookalike enbart på grund av avstånd eller rang returnerar metoden fortfarande spelarens avatar med inaktivt rotobjekt, tills avataren tas ur minnet (se [Animator-parametrar](/avatars/animator-parameters#scripting-view)). Lua-händelserna för inläst och borttagen avatar utlöses bara för riktiga avatarer, aldrig för en Lookalike eller reservfiguren. En annan spelares vypunkt och röstposition (WASM `Player.GetViewPoint()` och `GetVoicePoint()`) följer kopians huvud medan den visas.

## Loggrader [#log-lines]

Följande rader i `Player.log` (se [Spelloggar](/logs/)) förklarar varför en Lookalike inte visades eller inte gick att ta på.

| Loggrad | Betydelse |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | Den hämtade filen gick inte att dekryptera eller läsa (om nedladdningen misslyckades loggas i stället `Unable to finish download job for lookalike/<id>`). Möjliga orsaker är bland annat `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` och `Lookalike file ended early`. Om felet uppstår när kopian läses in första gången visar klienten som skrev loggraden reservfiguren. Om felet uppstår senare vid inläsning av högsta detaljnivån används de enklare nivåerna fortfarande. |
| `Lookalike for avatar <id> could not be created: <reason>` | Filen gick att läsa, men en detaljnivå kunde inte skapas. Samma regel gäller. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (eller `its rig could not be built`) | Wear Lookalike misslyckades. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Riggen för Wear Lookalike gick inte att bygga, till exempel `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | Förhandsvisningen i Lookalike-panelen misslyckades. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | Servern aviserade en avatar vars bearbetning hade misslyckats. Ange jobbets ID vid felrapportering. |

## Testning [#testing]

1. Öppna detaljsidan för den egna uppladdade avataren, öppna dess Lookalike-panel och vrid modellen i förhandsvisningen för att granska den bakade kopian.
2. Tryck på Wear Lookalike och granska modellen i en spegel under rörelse för att se hur den deformeras.
3. Läs in avataren på nytt och anslut sedan till en instans med en andra klient eller en vän. Välj Force Lookalike under Avatar Visibility för spelaren som testas, i den andra klientens Quick Menu, och kontrollera att kopian visas med statusen Lookalike. Gör handgester nära den andra spelaren. Fingrarna på kopian ska följa avatarens fingrar medan ansiktet inte rör sig.
4. Testa en avatar med innehållstaggar från ett konto som blockerar taggarna, både före och efter att tagginställningen ändrats. Tänk på att andra spelare får den sparade ändringen först när bäraren byter avatar eller återansluter.
5. Återställ Avatar Visibility till Use Content Filter.

## Vidare läsning [#related]

[Skalning och synlighetsbegränsning](/avatars/scaling-and-culling) beskriver avståndsbaserad synlighetsbegränsning och generiska avatarer, [Innehållsfiltrering](/cck/content-filtering) beskriver filtren och ordningen för filterkontrollerna, och [Verktyg för testning och prestanda](/cck/testing-and-performance#local-test-avatars-and-other-players) beskriver vad andra spelare ser under testning.
