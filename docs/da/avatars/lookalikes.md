---
title: "Lookalikes"
description: "Det, andre spillere ser, når din avatar er skjult: den Lookalike, ChilloutVRs servere laver af hver uploadet avatar, reservefiguren, status på navneskiltet, dine Lookalike-indstillinger, spillernes valgmuligheder og fremgangsmåden ved test."
tags: [avatars, runtime, content-filter]
source: "ABI_RC.Systems.Lookalikes.LookalikeSystem (Assembly-CSharp.dll)"
sourceHash: "f67e0101e231"
---

En Lookalike er en ressourcebesparende kopi af en uploadet avatar, som ChilloutVRs servere genererer. Andre spilleres klienter viser den, når selve din avatar ikke vises, f.eks. mens avataren hentes, når den er skjult på grund af afstand, når spillernes filtre blokerer den, eller når der ikke findes en version til deres platform. Funktionen kræver ingen opsætning i Unity, men du bestemmer, om andre spillere får din Lookalike. Det er derfor relevant at kende begrænsningerne for, hvad den kan vise.

## Opbygning af en Lookalike [#what-a-lookalike-is]

CCK 4.0.3-Preview.2 har ingen komponent eller indstilling til Lookalikes. Serverne genererer din Lookalike ud fra den uploadede avatar. Når du tager avataren på, henter hver klient, der må vise din Lookalike, den på samme måde som andet indhold, så den er klar, når selve avataren ikke vises. Klienten henter din Lookalike, selv om avataren overskrider spillerens størrelsesgrænser, fordi grænserne kun gælder selve avataren.

En Lookalike har op til tre detaljeniveauer. Hvert niveau består af ét mesh med én komprimeret tekstur på højst 8192 x 8192 pixels. For en humanoid avatar er meshet bundet til en kopi af avatarens skelet. For en generisk avatar er det en statisk model. Filen indeholder også en synsposition og en stemmeposition.

Spillet tegner en Lookalike med sin egen shader, aldrig med avatarens materialer. Lysene og light probes i verdenen belyser den. Refleksionsprober bruges ikke. På PC får det højeste detaljeniveau fuld lys- og skyggeberegning og kan både kaste og modtage realtidsskygger. De to simplere niveauer og alle niveauer på Android bruger belysning pr. toppunkt uden skygger. Andre spilleres Lookalikes tegnes i laget `PlayerNetwork` (10), ligesom deres avatarer, så spejle og kameraer, der viser andre spillere, også viser Lookalikes.

## Visning for andre spillere [#when-other-players-see-it]

For hver anden spiller, hvis avatar er skjult, vælger klienten en af tre figurer: spillerens Lookalike, reservefiguren eller den generiske erstatningsmodel. Reservefiguren er indbygget i spillet. Den får spillerens primære og sekundære spillerfarver og bevæger sig på samme måde som en Lookalike.

| Situation på den anden spillers klient | Visning hos spilleren |
| --- | --- |
| Din avatar står i kø, hentes eller klargøres, eller klientens kopi venter på din egen klient | Din Lookalike |
| Avatar Distance Disabling skjuler din avatar (Disable Avatars at Distance eller Max Shown Avatar Limit), også efter at Unload Hidden Avatars After har fjernet den fra hukommelsen | Din Lookalike, mens du er i spillerens synsfelt, eller Cull Avatars by View er slået fra |
| Cull Avatars by View skjuler dig, fordi du er uden for spillerens synsfelt | Ingenting |
| Spillerens indstilling Show Avatars for, grænsen for hentningsstørrelse eller dekomprimeret størrelse eller filteret for indholdsmærket Flashing Effects, Screen Effects eller Jumpscare blokerer avataren | Din Lookalike |
| Der findes ingen brugbar version til spillerens platform (f.eks. en avatar kun til PC, set fra Android), spillet understøtter ikke uploaden, eller serverne behandler den stadig | Din Lookalike |
| Spilleren har valgt Force Lookalike for dig eller din avatar | Din Lookalike |
| Der findes ingen tilgængelig Lookalike: serveren har ikke sendt nogen til avataren (f.eks. fordi du har slået den fra), eller klienten kunne ikke hente eller læse filen | Reservefiguren |
| Spillerens indstilling Show Lookalikes for omfatter ikke dig | Reservefiguren |
| Spilleren har valgt Force Hide for din avatar | Reservefiguren |
| Spilleren blokerer avataren på grund af voksenindhold eller indholdsmærket Explicit, Suggestive, Violence, Gore eller Horror, og du har ikke angivet, at den genererede Lookalike er fri for avatarens indholdsmærker | Reservefiguren |
| Avataren er fjernet, eller serverbehandlingen er sat på pause | Reservefiguren |
| Du bruger en Build & Test-avatar eller afprøver din egen Lookalike | Reservefiguren (kun en Lookalike, hvis serveren sender en) |
| Klienten kunne ikke indlæse sin kopi, serverbehandlingen mislykkedes, eller din egen klient meldte, at den ikke kunne indlæse avataren | Reservefiguren som et rødt hologram |

Mens din avatar stadig indlæses, vises reservefiguren som et hologram, hvis der ikke vises en Lookalike i stedet (fordi andre spilleres indstillinger udelukker dig, der ikke findes en Lookalike til avataren, eller den stadig indlæses).

Hvis du bruger en generisk avatar eller en avatar, som din egen klient ikke kunne konfigurere IK for, erstatter andre spilleres klienter en humanoid Lookalike eller reservefiguren med spillets generiske erstatningsmodel, skaleret til din højde (se [Skalering og frasortering](/avatars/scaling-and-culling)). En Lookalike, der er genereret ud fra en generisk avatar, bruges som den er, og det røde fejlhologram erstattes aldrig.

Hvis din Lookalike først bliver tilgængelig, mens du allerede bruger avataren, skifter andre spilleres klienter til den, så snart serveren sender den. Mens deres indstillinger for frasortering skjuler dig, udskyder klienterne også hentningen af din avatar, så du fortsat vises som en Lookalike, indtil du igen er inden for rækkevidde.

## Bevægelse [#how-it-moves]

For hvert billede opdaterer spillet en Lookalikes stilling ud fra dine IK-netværksdata. Knoglerne i dens humanoide rig, også fingrene, følger den kropsstilling, som den anden spillers klient modtager fra dig. Hofterne følger også din stilling fra netværket, bortset fra et kort øjeblik, umiddelbart efter at din klient har givet dig en ny krop, hvor de bevarer deres hvileposition. Knogler uden for det humanoide rig (hår, haler, ører, skørter og tilbehør) bliver i hvilestillingen.

En Lookalike har ingen blendshapes og viser derfor hverken ansigtsudtryk, visemer, blink eller øjenbevægelser. Avatarens egne funktioner kører ikke på den. Det gælder skiftetilstande, materialeanimationer, partikler, lys, lyd, Dynamic Bones, Magica Cloth, begrænsninger og scripts.

Fingrene kopierer avatarens fingerstillinger fra IK-netværksdata. Gestusanimationer og individuel fingersporing påvirker derfor også fingrene på en Lookalike, men kun mens den anden spillers klient modtager dine fingerdata. Det kræver, at du er inden for spillerens synsfelt og tæt nok på. Når en spiller vises som en Lookalike på grund af frasortering efter afstand eller rang, anmoder den anden spillers klient kun om kropsdata, så fingrene ikke længere følger bevægelserne. Se [Håndgestusser](/avatars/hand-gestures) for gestusværdier og input.

Størrelsen følger din aktuelle øjenhøjde, så universel skalering også gælder for en Lookalike. En Lookalike fra en generisk avatar er en statisk model, der skaleres til din højde. Mens din Lookalike vises, sidder dit navneskilt over dens hoved, og din stemme- og synsposition følger hovedet.

## Detaljeniveauer [#detail-levels]

Det viste detaljeniveau afhænger af, hvor høj en Lookalike fremstår på den anden spillers skærm. Spillet sammenligner figurens fulde højde med skærmens højde set fra det nærmeste kamera, der indgår i frasorteringen (se [Kameraer, der indgår i frasorteringen](/avatars/scaling-and-culling#cameras-that-count)).

| | PC | Android |
| --- | --- | --- |
| Højeste detaljeniveau | Fra ca. 6 % af skærmhøjden | Fra ca. 18 % |
| Mellemste detaljeniveau | Fra ca. 2 % | Fra ca. 6 % |
| Laveste detaljeniveau | Derunder | Derunder |
| Samtidige Lookalikes på højeste detaljeniveau | Ingen grænse | 20 |
| Fuld lys- og skyggeberegning og realtidsskygger | Højeste detaljeniveau | Ingen |
| Tidsbudget til opbygning af Lookalikes pr. billede | 2 ms | 1 ms |

Spillet indlæser først de to simplere niveauer og indlæser kun det mest detaljerede, mens en Lookalike fylder nok på skærmen til at kræve det. Spillet frigiver det igen ca. 10 sekunder efter, at det sidst var nødvendigt. Det kan tage et øjeblik, før en Lookalike bliver skarpere, når en spiller nærmer sig den, og i en instans med mange spillere kan der gå flere billeder, før nye Lookalikes vises.

## Indholdsmærker og filtre [#content-tags-and-filters]

En anden spillers klient bruger kun din Lookalike, hvis samtlige grunde til, at den skjuler din avatar, er blandt følgende: avataren indlæses stadig eller er skjult af Avatar Distance Disabling, spillerens indstilling Show Avatars for, grænsen for hentningsstørrelse eller dekomprimeret størrelse, filtrering af indholdsmærket Flashing Effects, Screen Effects eller Jumpscare, en inkompatibel eller endnu ikke færdigbehandlet upload, en Build & Test-avatar eller forhåndsvisning af en Lookalike, eller Force Lookalike. Desuden skal Show Lookalikes for omfatte dig, medmindre spilleren har valgt Force Lookalike for dig.

Voksenindhold (en avatar med mærket `Explicit` eller `Gore`, når den anden spiller har slået voksenindhold fra) og filtrene for indholdsmærkerne `Explicit`, `Suggestive`, `Violence`, `Gore` og `Horror` skjuler også din Lookalike, medmindre du har angivet, at den aktuelt genererede Lookalike er fri for avatarens indholdsmærker. Med den indstilling slået til kan Lookalike også vises ved disse årsager til blokering. En spiller, der har valgt at skjule dig med Force Hide, eller hvis klient ikke kunne indlæse avataren, ser altid reservefiguren.

Ifølge den officielle dokumentation for Lookalikes skjuler alle blokerede indholdsmærker også Lookalike. I det aktuelle klientbuild gælder det Explicit, Suggestive, Violence, Gore og Horror, men en spiller, der blokerer Flashing Effects, Screen Effects eller Jumpscare, ser stadig din Lookalike. Den fulde rækkefølge af filterkontrollerne er beskrevet under [Indholdsfiltrering](/cck/content-filtering#mature-content-and-content-tags).

## Spillernes valgmuligheder [#what-players-choose]

| Valg | Placering | Funktion |
| --- | --- | --- |
| Show Lookalikes for | Settings, Content Filters (gemmes som `ContentFilterLookalikes`) | Nobody, Friends eller Everyone (standard). Friends betyder, at spilleren, der bruger avataren, er din ven. Spillere, som valget udelukker, vises som reservefiguren i alle de tilfælde, hvor deres Lookalike ellers ville blive vist. Ændringer af indstillingen eller vennelisten gælder straks for alle i instansen. |
| Avatar Visibility | Quick Menu, på en spillers side | Force Hide, Force Lookalike, Use Content Filter (standard) eller Force Show. |
| Valg for en avatar under Self Moderation | Avatarens indstilling for Self Moderation | Samme valgmulighed for Lookalike, som her gælder alle spillere, der bruger avataren. Valget for en spiller har forrang for valget for en avatar. |
| Avatar Distance Disabling | Settings, Content Filters | Viser avatarer, som funktionen skjuler, som Lookalikes. Med nye indstillinger er funktionen slået til ved 25 m og gælder også venner (se [Skalering og frasortering](/avatars/scaling-and-culling#why-an-avatar-gets-culled)). |
| Highlight Players As Capsule | En spillerindstilling (`GeneralPlayerHighlightCapsule`, slået fra som standard, altid slået til på Android) | Når du peger på en spiller, fremhæves en kapsel i stedet for avataren. Når en spiller vises som en Lookalike eller reservefiguren, fremhæves kapslen altid. |

Force Lookalike viser altid spillerens Lookalike med statuslinjen Lookalike, selv når Show Lookalikes for udelukker spilleren, og din klient henter aldrig selve avataren. Voksenindhold er den eneste undtagelse. Hvis avataren har mærket `Explicit` eller `Gore`, og du har slået voksenindhold fra, står der Mature på statuslinjen. Du ser kun spillerens Lookalike, hvis ejeren har angivet, at den genererede Lookalike er fri for avatarens indholdsmærker, og din indstilling Show Lookalikes for omfatter spilleren. Ellers vises reservefiguren. Force Hide viser reservefiguren med statuslinjen Self Moderation, og Force Show tilføjer statuslinjen Shown, når avataren er indlæst.

## Status på navneskiltet [#the-nameplate-status]

Årsagen til, at en spillers avatar er skjult, og fremdriften i indlæsningen vises på en kort statuslinje på navneskiltet. Linjen vises kun sammen med selve navneskiltet, hvilket kræver, at spilleren er inden for synsfeltet og højst 25 m væk. Hvis en spillers indlæste avatar kun er skjult på grund af afstand, vises ingen statuslinje, medmindre du har valgt Force Show for spilleren (Shown), eller den Lookalike, der vises i stedet, stadig indlæses (Loading). Her er de nøjagtige tekster fra spillet:

| Status | Betingelse |
| --- | --- |
| Queued | Hentningen af avataren står i kø eller venter på, at spilleren igen er inden for rækkevidde. |
| Downloading N% | Avataren hentes. |
| Loading | Avataren er hentet og klargøres, eller den Lookalike, der vises i stedet, indlæses stadig. |
| Waiting for wearer | Kopien er klar og venter på, at klienten hos spilleren, der bruger avataren, har indlæst den og sendt dens kropsstilling og avatarindstillinger (se [Synkronisering og profiler i AAS](/avatars/aas-bookkeeping#how-values-reach-other-players)). |
| Processing | ChilloutVRs servere behandler stadig avataren. |
| Processing paused | Serverbehandlingen er sat på pause på grund af vedligeholdelse. |
| Failed to load | Indholdspakken kunne ikke indlæses, klargøringen mislykkedes (f.eks. fordi et Lua- eller WASM-script ikke blev færdigt med opsætningen inden for 30 sekunder), serverbehandlingen mislykkedes, eller klienten hos spilleren, der bruger avataren, meldte, at avataren ikke kunne indlæses. |
| Removed | Avataren er ikke længere tilgængelig. |
| Incompatible | Der findes ingen brugbar version til den anden spiller (forkert platform, versionen understøttes ikke, eller der findes ingen gyldig nøgle), eller spilleren bruger en Build & Test-avatar eller afprøver sin Lookalike. |
| Download size, Decompressed size | Avataren overskrider spillerens grænse for hentningsstørrelse eller dekomprimeret størrelse. |
| Mature | Avataren har mærket `Explicit` eller `Gore`, og den anden spiller har slået voksenindhold fra. |
| Lookalike | Den anden spiller har valgt Force Lookalike. |
| Self Moderation | Den anden spiller har valgt Force Hide for spilleren eller avataren. |
| Visibility | Den anden spillers indstilling Show Avatars for skjuler avataren. |
| Explicit, Suggestive, Flashing Effects, Screen Effects, Violence, Gore, Horror, Jumpscare | Et indholdsmærke, den anden spiller filtrerer fra. |
| Shown | Den anden spiller har valgt Force Show, og avataren er indlæst. |
| Not logged in | Dit eget navneskilt i loginrummet. |

Når flere årsager gør sig gældende, viser statuslinjen den første i rækkefølgen Self Moderation, Visibility og derefter indholdsmærkerne i ovenstående rækkefølge. Spillet tilføjer ` +`, f.eks. `Visibility +`.

## Dine Lookalike-indstillinger [#your-lookalike-settings]

Detaljesiden for hver af dine egne uploadede avatarer har et Lookalike-panel. Panelet findes ikke på andres avatarer. Det viser din Lookalike i hvilestillingen på det højeste detaljeniveau, spillet kunne indlæse inden for ca. 5 sekunder. Du kan dreje den ved at trække i den. Panelet har to indstillinger, som gemmes på ChilloutVRs servere for den pågældende avatar. Tabellen gengiver de navne, den officielle dokumentation bruger:

| Indstilling | Funktion |
| --- | --- |
| Show my Lookalike to others | Styrer, om andre spillere overhovedet modtager din Lookalike. Når indstillingen er slået fra, modtager de ingen Lookalike og ser reservefiguren i alle de tilfælde, hvor din Lookalike ellers ville blive vist. |
| My Lookalike has none of my avatar's tags | Gør din Lookalike synlig for spillere, der ellers ville se reservefiguren på grund af avatarens voksenindhold eller indholdsmærket Explicit, Suggestive, Violence, Gore eller Horror. Indstillingen er knyttet til én genereret udgave. |

Når indstillingerne gemmes, vises en af følgende meddelelser:

| Meddelelse | Betydning |
| --- | --- |
| Lookalike settings saved. Switch avatars or rejoin to update other players. | Indstillingerne er gemt. Spillere, der allerede er i instansen, modtager først ændringen, når du skifter avatar eller tilslutter dig instansen igen. |
| This lookalike was replaced. Check the new preview before confirming. | En nyere genereret udgave har erstattet den, du så på. Panelet viser nu den nye udgave. |
| Could not save lookalike settings. | Indstillingerne kunne ikke gemmes. |
| Unable to load your lookalike settings. Try again. | Panelet kunne ikke hente dine indstillinger. |

Selve spillet kan ikke anmode om at få genereret en ny udgave. Den officielle side om [Lookalikes](https://docs.chilloutvr.net/cck/avatar/lookalikes/) forklarer, hvordan serverne genererer Lookalikes, hvordan du anmoder om en ny udgave på Community Hub, og hvilke materialer der giver dårlige resultater ved genereringen.

## Brug af din egen Lookalike [#wearing-your-lookalike]

Med Wear Lookalike i panelet tager du avatarens Lookalike på, udelukkende på din egen klient, så du kan se den i et spejl og bevæge dig med den. Det kræver, at du bruger en uploadet avatar, som er færdig med at indlæse. Spillet henter dine indstillinger igen, venter op til 5 sekunder på det højeste detaljeniveau og erstatter derefter avataren med dens Lookalike på et humanoidt rig, der styres af din IK (en Lookalike af en generisk avatar bruges som en statisk model). Spillet viser meddelelsen "Wearing lookalike locally".

| Meddelelse | Betydning |
| --- | --- |
| Load your regular avatar before previewing a lookalike. | Du bruger ingen uploadet avatar, avataren indlæses stadig, du bruger en Build & Test-avatar, eller du er allerede i gang med en forhåndsvisning. |
| No owner preview is available for this avatar on this platform. | Spillet kunne ikke hente dine Lookalike-indstillinger, eller der findes ingen Lookalike af avataren til din platform. |
| The lookalike changed. Review the new bake first. | Den genererede Lookalike er ændret, siden du åbnede panelet. Panelet viser nu den nye udgave. |
| Could not load the owner preview. | Der opstod en fejl ved start af forhåndsvisningen. |
| Failed to wear the lookalike. | Filen kunne ikke indlæses, eller rigget kunne ikke opbygges. I sidste tilfælde indlæses din avatar igen. |

Mens du afprøver din Lookalike, ser andre spillere dig som ved en lokal test. De ser reservefiguren i dine spillerfarver med statuslinjen Incompatible og modtager ingen af dine avatarindstillinger. Reload Avatar afslutter forhåndsvisningen ved at indlæse den avatar, du brugte før. Et avatarskift afslutter den også.

## Din egen avatar under indlæsning [#your-own-avatar-while-it-loads]

Mens din egen avatar hentes og indlæses, bruger du reservefiguren i dine spillerfarver som et hologram på et humanoidt rig styret af din IK. Din valgte højde bevares ved skiftet. Statuslinjen på dit eget navneskilt viser Queued, Downloading N% og Loading. Hvis din avatar ikke kan indlæses eller er blokeret på din egen klient, bruger du reservefiguren som et rødt hologram, uanset årsagen, med undtagelse af loginrummet. I loginrummet bruger du den almindelige reservefigur med statuslinjen Not logged in. Din egen avatar kontrolleres aldrig mod dine egne størrelsesgrænser.

På desktop bevarer kameraet sin forskydning fra den tidligere synsposition, mens du bruger figuren under indlæsningen. Når den nye avatar er indlæst, glider kameraet over til dens synsposition.

## Begrænsninger ved genereringen [#what-a-bake-can-show]

En Lookalikes udseende kommer udelukkende fra den genererede udgave, med én tekstur pr. detaljeniveau, som tegnes med spillets shader. Elementer, der kræver dine shadere under kørsel, blendshapes eller animationer, kan ikke vises på den. Det samme gælder partikler og alt, hvad et script tegner. Generiske avatarer får også Lookalikes, og disse er statiske.

Indstillingen for indholdsmærker gemmes for hver genereret udgave og gælder derfor den udgave, du så i panelet. Hvis en Lookalike mangler, er utilgængelig eller er beskadiget, vises reservefiguren i stedet. En anden spiller kan stadig se avatarens Lookalike, når den er tilgængelig, selv om der ikke findes en version af selve avataren til spillerens platform.

## Pointere, fremhævning og scripts [#pointers-highlighting-and-scripts]

Når din klient viser en spiller som en Lookalike eller reservefiguren, har figuren ingen af avatarens collidere, pointere eller kontakter, og spillet tilføjer ingen til erstatningsfiguren. Kun spillerkapslen er tilbage, så spillerens hænder og hoved ikke kan aktivere triggere eller kontakter på din klient, før avataren vises. Den reservefigur, du selv bruger, mens din avatar indlæses, har et humanoidt rig og får spillets automatisk genererede kontakter.

Scripts har ingen avatar at tilgå for en spiller, hvis avatar ikke er indlæst på den pågældende klient. WASM-metoden `Player.GetWornAvatar()` returnerer `null`, mens avataren indlæses, venter på spilleren, der bruger den, er blokeret eller filtreret, er tvunget til at blive vist som en Lookalike, eller er fjernet fra hukommelsen efter at have været skjult for længe. For en spiller, der kun vises som en Lookalike på grund af afstand eller rang, returnerer metoden stadig avataren med et inaktivt rodobjekt, indtil avataren fjernes fra hukommelsen (se [Animator-parametre](/avatars/animator-parameters#scripting-view)). Luas hændelser for indlæsning og fjernelse af avatarer udløses kun for egentlige avatarer, aldrig for en Lookalike eller reservefiguren. En anden spillers synsposition og stemmeposition (WASM-metoderne `Player.GetViewPoint()` og `GetVoicePoint()`) følger figurens hoved, mens spillerens Lookalike vises.

## Loglinjer [#log-lines]

Disse linjer i `Player.log` (se [Spillets log](/logs/)) forklarer, hvorfor en Lookalike ikke blev vist eller ikke kunne tages på:

| Loglinje | Betydning |
| --- | --- |
| `Lookalike for avatar <id> could not be read: <reason>` | Den hentede fil kunne ikke dekrypteres eller læses (hvis hentningen af en Lookalike mislykkes, logges i stedet `Unable to finish download job for lookalike/<id>`). Mulige årsager omfatter `Not a lookalike file`, `Lookalike file is cut short`, `Lookalike file is damaged`, `Lookalike file has a broken header`, `Lookalike file has a broken level <n>` og `Lookalike file ended early`. Hvis det sker ved første indlæsning af Lookalike, viser klienten, hvor fejlen logges, reservefiguren. Hvis det senere sker for det højeste detaljeniveau, bevarer figuren de simplere niveauer. |
| `Lookalike for avatar <id> could not be created: <reason>` | Filen blev læst, men et detaljeniveau kunne ikke opbygges. Samme regel gælder. |
| `Lookalike <key> cannot be worn: its file could not be loaded` (eller `its rig could not be built`) | Wear Lookalike mislykkedes. |
| `Lookalike of avatar <id> cannot be worn: <reason>` | Rigget til Wear Lookalike kunne ikke opbygges, f.eks. `its file has no usable humanoid`. |
| `Could not display lookalike: <reason>` | Forhåndsvisningen i Lookalike-panelet mislykkedes. |
| `Avatar announced for <name>: reason ..., avatar <id>, number <n>, failed job <id>` | Serveren meldte en avatar, hvis behandling mislykkedes. Angiv jobbets id, når du indberetter fejlen. |

## Test [#testing]

1. Åbn detaljesiden for din uploadede avatar, åbn Lookalike-panelet, og drej modellen i forhåndsvisningen for at kontrollere den genererede udgave.
2. Tryk på Wear Lookalike, og se på dig selv i et spejl, mens du bevæger dig, for at kontrollere, hvordan din Lookalike bøjer i leddene.
3. Indlæs din avatar igen, og tilslut dig derefter en instans med en anden klient eller en ven. Vælg Force Lookalike for din Avatar Visibility i den anden klients Quick Menu, og kontrollér, at den viser din Lookalike med statuslinjen Lookalike. Lav håndgestusser tæt på den anden spiller. Fingrene på din Lookalike følger avatarens, mens ansigtet forbliver ubevægeligt.
4. Kontrollér visningen fra en konto, der blokerer avatarens indholdsmærker, hvis den har nogen, både før og efter du ændrer indstillingen for indholdsmærker. Husk, at andre spillere først modtager den gemte ændring, når du skifter avatar eller tilslutter dig instansen igen.
5. Sæt Avatar Visibility tilbage til Use Content Filter.

## Relaterede sider [#related]

[Skalering og frasortering](/avatars/scaling-and-culling) gennemgår frasortering efter afstand og generiske avatarer, [Indholdsfiltrering](/cck/content-filtering) beskriver filtrene og rækkefølgen af filterkontrollerne, og [Test- og ydelsesværktøjer](/cck/testing-and-performance#local-test-avatars-and-other-players) forklarer, hvad andre spillere ser, mens du tester.
