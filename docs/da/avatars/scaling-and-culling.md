---
title: "Skalering og frasortering"
description: "Universel avatarskalering i det aktuelle klientbuild (højdegrænser, anvendelse af skalering, generiske avatarer, ældre skaleringsanimationer, indstillinger og OSC) samt frasortering af andre spilleres avatarer, visning af Lookalikes, fjernelse fra hukommelsen og begrænsning af netværksdata."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "9139927e76e3"
---

Alle avatarer kan skaleres i spillet, uanset om indholdsskaberen har lavet en skaleringsmenu. En anden spillers klient kan skjule din avatar, vise dens Lookalike eller begrænse mængden af netværksdata, når spilleren ikke har brug for dem. Funktionerne har betydning for din avatars rodskalering, Animator og ansigtsbevægelser hos andre spillere.

## Universel skalering [#universal-scaling]

Med universel skalering kan spilleren vælge højden på enhver avatar. Højden angives som avatarens øjenhøjde i meter. Når avataren uploades og indlæses, bruger spillet Y-koordinaten i feltet View Position på [CVR Avatar](/cck/components/cvr-avatar) som avatarens naturlige øjenhøjde. Al skalering beregnes i forhold til denne højde.

### Højdegrænser [#range]

Højdegrænserne afhænger af, hvor anmodningen kommer fra.

| Kilde | Interval | Anvendelse |
|--------|-------|---------|
| Spilleren | Fra `0.2` m til `5` m | Skyderen Avatar Height i Main Menu (den starter ved `0.25` m), dens nulstillingsknap, skaleringsgestussen og knappen Copy Height på en spillers side |
| OSC | Fra `0.01` m til `10000` m | `/avatar/eyeheight`, se [OSC](/avatars/osc/) |

Verdener kan ikke begrænse skaleringen i det aktuelle klientbuild. Spillet understøtter et højdeinterval for verdenen og en indstilling, der slår manuel skalering fra, og OSC angiver værdierne som `/avatar/eyeheightmin`, `/avatar/eyeheightmax` og `/avatar/eyeheightscalingallowed`. Ingen funktion i CCK, Lua eller WASM kan dog ændre dem, så de har altid værdierne `0.2`, `5` og `true`. Scripts kan læse højden, men kan ikke ændre den. I Lua bruges `Avatar` med metoden `GetHeight`, og i WASM bruges `GetInitialHeight()` og `GetCurrentHeight()` på en `CVR.Player`, f.eks. `LocalPlayer.PlayerObject.GetCurrentHeight()` (se [CVR-bindinger](/wasm/api/cvr-bindings)).

Skaleringsgestussen i VR består i at knytte begge hænder og føre dem sammen eller fra hinanden. Når Invert Scale Gesture er slået fra, bliver du højere ved at føre hænderne sammen og mindre ved at føre dem fra hinanden. Værktøjstippet i menuen beskriver indstillingen omvendt. Når Avatar Scale Gesture står på Grip + Trigger, skal du også holde begge aftrækkere inde. Mens du udfører gestussen, viser spillet højden mellem dine hænder og springer til avatarens naturlige højde, når du passerer den.

### Anvendelse af skalering [#how-the-scale-is-applied]

På din egen klient indstiller spillet rodskaleringen for hvert billede. Det ganger Y-værdien af rodskaleringen fra uploaden med den valgte højde divideret med den naturlige øjenhøjde og bruger resultatet på alle tre akser. Kun Y-værdien indgår i beregningen, så en avatar med forskellig rodskalering langs akserne får ens skalering på alle akser, mens universel skalering er aktiv. Når skaleringen ændres, tilpasser spillet din figurs collider (aldrig under `0.05`), dit spilleområde, det bærbare kamera, menuerne og controllerstrålerne.

Andre spillere modtager din højde som en øjenhøjde. Deres klienter skalerer deres kopi af din avatar på samme måde ud fra kopiens øjenhøjde og rodskalering og tilpasser din spillerkapsel til en højde på mindst `0.5` m og en radius på `height / 6` (mindst `0.05` m).

Det gælder også generiske avatarer. Andre spilleres klienter beregner rodskaleringen af en generisk avatar ud fra din øjenhøjde og højden i avatarens View Position, hvis sidstnævnte er større end nul. Posering med netværkssynkroniseret IK kræver stadig en humanoid avatar. Hvis spillet ikke kan konfigurere IK for din avatar på din egen klient (i praksis en avatar, hvis `Animator` ikke har tilknyttet et humanoidt Avatar-asset), sender klienten den som en generisk avatar til andre spillere. Deres kopi får ingen netværkssynkroniseret IK. I de situationer, hvor klienterne ellers ville tegne en humanoid Lookalike eller reservefiguren, viser de i stedet spillets generiske erstatningsmodel (se [Lookalikes](/avatars/lookalikes)).

Spillerens indstillinger for skalering findes under Settings > Interactions > Avatar Scaling:

| Indstilling (nøgle) | Standard | Betydning |
|---------------|---------|---------|
| Detect Legacy Scaling (`ControlScalingDetectLegacy`) | Til | Lader avatarens egen skaleringsanimation overtage styringen, se nedenfor. |
| Persistent Height (`AvatarScalingPersistHeight`) | Fra | Bevarer den valgte højde ved avatarskift og genstart af spillet. Når indstillingen er slået fra, starter hver avatar ved sin egen øjenhøjde. |
| Invert Scale Gesture (`GestureAvatarScaleInvert`) | Fra | Vender gestussens retning, så du bliver højere ved at føre hænderne fra hinanden. |
| Smooth Scaling (`AvatarScalingSmooth`) | Fra | Ændrer højden gradvist til den nye værdi. |
| Avatar Scale Gesture (`GestureAvatarScale`) | Grip + Trigger | Disabled, Grip eller Grip + Trigger. |

Spillet gemmer den senest valgte højde som `AvatarHeight` (`0`, hvis der ikke er gemt en højde).

### Ældre skaleringsanimationer [#legacy-scaling-animations]

Ældre avatarer kan skalere sig selv ved at animere rodskaleringen med en kontakt eller skyder i menuen. Spillet registrerer dette for at undgå, at universel skalering modarbejder animationen. Når Detect Legacy Scaling er slået til, og rodskaleringen ændres til en værdi, som spillet ikke selv har skrevet, mere end ét sekund efter den seneste ændring via universel skalering, skifter spillet til ældre skalering. Det lader animationen styre rodskaleringen og tilpasser den gemte højde derefter. Da de andre spillere modtager denne højde, ser de også den animerede størrelse.

Næste gang du bruger skyderen, gestussen eller OSC, overtager universel skalering igen og overskriver animationen. Når Detect Legacy Scaling er slået fra, beholder spillet styringen, og animationer af rodskaleringen har ingen virkning. Spillet registrerer heller ikke ældre skalering i det første sekund efter indlæsning af avataren, så det overskriver rodskaleringen fra en eventuel standardtilstand.

### OSC-adresser [#osc-endpoints]

OSC giver adgang til skaleringen, og de skrivebeskyttede værdier vises også i OSCQuery. Resten af OSC-grænsefladen beskrives på siden [OSC](/avatars/osc/).

| Adresse | Retning | Type | Betydning |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | Ind og ud | float | Aktuel øjenhøjde i meter. Send en float-værdi for at indstille højden. Spillet sender værdien, hver gang højden ændres, og efter avatarskift. |
| `/avatar/eyeheightmin` | Ud | float | Den mindste højde, spilleren kan vælge. |
| `/avatar/eyeheightmax` | Ud | float | Den største højde, spilleren kan vælge. |
| `/avatar/eyeheightscalingallowed` | Ud | bool | Om manuel skalering er tilladt. Altid `true` i det aktuelle klientbuild, se [Højdegrænser](#range). |

### Opsætning af avatarskalering [#what-to-do-as-a-creator]

1. Placér View Position på [CVR Avatar](/cck/components/cvr-avatar) ved øjnene. Feltet bestemmer den øjenhøjde, som al skalering beregnes ud fra. En for høj synsposition gør derfor avataren for lille ved enhver valgt højde. Det har også betydning for generiske avatarer, da andre spilleres klienter kun skalerer en generisk avatar, hvis højden i View Position er større end nul.
2. Fjern kontakter og skydere, der ændrer størrelsen ved at animere rodskaleringen. Universel skalering virker for alle spillere, og spillere med Detect Legacy Scaling slået fra ser aldrig animationen.
3. Animér et underobjekt, hvis en størrelseseffekt kun skal påvirke en del af avataren. Spillet overskriver kun rodobjektets skalering. Gør det samme med position og rotation. Spillet gendanner rodobjektets lokale position og rotation, efter at `Animator` har kørt, både på din egen og på andre spilleres klienter (se [Erstatningsklip og lag](/avatars/override-slots-and-layers)). En animation kan derfor kun flytte et underobjekt som f.eks. skelettet.

Afprøv skaleringen ved at flytte skyderen Avatar Height, mens du ser dig selv i et spejl. Kontrollér derefter fra en anden klient, at andre spillere ser samme størrelse.

## Frasortering af andre spilleres avatarer [#remote-avatar-culling]

Hver klient afgør for hver anden spiller, om den skal tegne spillerens avatar, og hvor mange netværksdata den skal anmode om.

### Kameraer i synsfeltsberegningen [#cameras-that-count]

Spillet vurderer hver anden spiller ud fra dit eget synsfelt samt det bærbare kamera og dets banetilstand, når de er aktive. Spillere, de filmer, tæller derfor som synlige, selv om du ser i en anden retning. Ingen andre kameraer tæller med, heller ikke spejle eller kameraer i verdener eller props. Når Cull Avatars by View er slået til, skjules en spiller uden for dit synsfelt (se nedenfor) også i et spejl eller på skærmen fra et kamera i verdenen.

En spiller er i synsfeltet, hvis spillerens rodposition er inden for `3` m af et af disse kameraer, eller hvis retningen til rodpositionen afviger mindre end ca. 101 grader fra kameraets fremadretning (et skalarprodukt på mindst `-0.2`). Beregningen bruger en bred kegle og tager derfor ikke udgangspunkt i kameraets synsfrustum. Alle afstande nedenfor måles til det nærmeste kamera, der tæller med.

### Hvorfor bliver en avatar frasorteret? [#why-an-avatar-gets-culled]

For hver af årsagerne nedenfor findes en indstilling under Settings > Content Filters > Avatar Distance Disabling på den klient, der viser avataren. Når alle tre indstillinger er slået fra, skjuler frasorteringen ingen avatarer. Afstandsfilteret er dog slået til som standard. Med en ny eller nulstillet indstillingsfil er Disable Avatars at Distance slået til med en afstand på `25` m, og Filter Friends er slået til. Spillet gemmer alle indstillinger, også standardværdierne, så spillere, der allerede havde en indstillingsfil før 2026.6.0, beholder deres gemte værdier. Spillere, der aldrig har ændret disse indstillinger, beholder de gamle standardværdier, hvor afstandsfilteret er slået fra med en afstand på `10` m, og venner er undtaget. Tabellen viser standardværdierne i det aktuelle klientbuild.

| Årsag | Indstilling (nøgle) | Standard | Regel |
|--------|---------------|---------|------|
| Afstand | Disable Avatars at Distance (`ContentFilterBlockAvatarsAtDistance`), med afstanden i Avatars Disable Distance (`ContentFilterBlockAvatarsAtDistanceDistance`, fra `5` til `50` m) | Til, `25` m | Spillet skjuler avataren uden for afstandsgrænsen og viser den igen `0.5` m inden for grænsen. |
| Synsfelt | Cull Avatars by View (`ContentFilterBlockAvatarsOutsideView`) | Fra | Spillet skjuler avataren uden for synsfeltet. |
| Rang | Use Max Avatar Limit (`ContentFilterBlockAvatarsUseMaximumLimit`), med antallet i Max Shown Avatar Limit (`ContentFilterBlockAvatarsMaximumLimit`, fra `5` til `50`) | Fra, `10` | Spillet viser de nærmeste avatarer op til antalsgrænsen. Avatarer, der allerede vises, får en afstandsfordel på `1.5` m, så de ikke skiftevis vises og skjules ved grænsen. |

Filter Friends (`ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends`) er slået til som standard, så venner frasorteres efter afstand og rang på lige fod med andre spillere. Hvis en spiller slår indstillingen fra, undtages venner fra afstands- og rangfilteret. Undtagne venner optager ingen pladser i rangfilteret. Den tidligere indstilling, der viste en pladsholderavatar på afstand, findes ikke længere. Spillet tegner nu avatarens Lookalike i stedet for den skjulte avatar.

Spillet frasorterer navneskilte separat. Det viser en spillers navneskilt, mens spilleren er i synsfeltet og inden for `25` m.

### Frasorteringens forløb [#what-happens-when-an-avatar-is-culled]

Mens avataren er skjult af afstands- eller rangfilteret, tegner klienten, som skal vise avataren, spillerens [Lookalike](/avatars/lookalikes) eller reservefiguren i dens sted, med positur fra netværkssynkroniseret IK, så længe spilleren er i synsfeltet, eller Cull Avatars by View er slået fra. Klienten tegner ingenting for en spiller, der skjules af Cull Avatars by View.

1. I det billede, hvor spillet frasorterer avataren, sætter det kerneparameteren `IsAnimatorEnabled` til `false`. Animator evaluerer endnu én gang med denne værdi. Brug parameteren til at føre avataren til en tilstand, som den godt må fryse i (se [Animator-parametre](/avatars/animator-parameters)).
2. I næste billede deaktiverer spillet avatarens rod-GameObject, og Lookaliken vises i dens sted. Animator bevarer sin tilstand, mens komponenten er deaktiveret.
3. Mens avataren er skjult, holder klienten op med at anvende kerneparametre fra spillerens bevægelsesdata og modtage spillerens værdier fra [Advanced Avatar Settings](/avatars/aas-bookkeeping).
4. Når avataren skal vises igen, sker det i slutningen af det pågældende billede, efter at billedets netværkssynkroniserede positur er skrevet til avataren. Samtidig forsvinder Lookaliken. Spillet aktiverer rodobjektet igen, sætter `IsAnimatorEnabled` tilbage til `true`, anvender de nyeste værdier fra Advanced Avatar Settings, skriver alle kerneværdier igen og tvinger `CancelEmote` til at være slået til i ét billede.

Når rodobjektet er inaktivt, stopper alt på avataren, herunder Animator, Dynamic Bones og Magica Cloth (se [Dynamik](/avatars/dynamics)), Unitys begrænsninger (constraints), partikler, lydkilder, lys, Lua-scripts, opdateringer af Custom Render Texture og alt andet, der kræver et aktivt GameObject. Uden for avataren fortsætter spillerens stemme, spillerkapslens collider (som stadig tilpasses spillerens højde), navneskiltet, rodpositionen, Lookaliken, der vises i avatarens sted, og netværksdataene (se [Prioritering af IK-netværksdata](#network-ik-interest)).

Hvis afstands- eller rangfilteret skjuler en avatar i længere tid end angivet af Unload Hidden Avatars After (Settings > Experimental > Remote Avatar Optimizations, `ExperimentalDormantAvatarSeconds`, standard `60`, `0` beholder avatarerne indlæst), fjerner spillet avataren helt fra hukommelsen. Spillet henter og bygger den igen, når den kommer inden for grænsen. Synsfeltsfilteret fjerner aldrig avataren fra hukommelsen. Lookaliken vises fortsat, mens avataren er fjernet fra hukommelsen. Når spilleren kommer inden for grænsen igen, viser navneskiltet statusserne Queued, Downloading N% og Loading, indtil avataren vises igen. En avatar, der indlæses igen, starter forfra, og dens komponenter konfigureres på ny. Når en spiller er skjult af et af de tre filtre, venter spillet med at hente spillerens avatar. En spiller, der kommer ind i instansen langt væk, vises derfor som en Lookalike, indtil spilleren kommer inden for grænsen.

En synlig avatar tilhørende en anden spiller fortsætter sine animationer, selv når ingen af dens renderere er på skærmen. Spillet sætter `Animator` på hver avatar, både din egen og kopierne af andre spilleres avatarer, til Always Animate, så tilstandsmaskinen fortsat kører, og knoglerne fortsat opdateres. Kun spillets egen frasortering efter afstand, synsfelt og rang stopper animationerne ved at deaktivere hele avataren.

Når Dehumanize Remote Avatars er slået til (samme afsnit i indstillingerne, slået fra som standard), fjerner klienten det humanoide rig fra andre spilleres avatarer med højst 256 lag og 1024 parametre, mens den styrer dem med netværkssynkroniseret IK. Når spillerne afspiller en emote, sætter klienten rigget tilbage og bevarer tilstanden i Animator. Menuen advarer om, at afspilningen af emotes kan hakke og nulstille igangværende overgange.

## Prioritering af IK-netværksdata [#network-ik-interest]

Uafhængigt af frasorteringen modtager hver spillers klient færre sporingsdata fra en anden spiller, jo længere denne er fra de kameraer, der tæller med. Klienten modtager endnu færre data, mens avataren er skjult eller uden for synsfeltet. Serveren fastlægger de præcise afstandstrin.

Klienten anmoder kun om ansigts-, øjen- og fingerdata for spillere i synsfeltet. Når prioriteten falder, bortfalder først ansigts- og øjensporing og derefter fingerdata. Ved de laveste niveauer sender serveren stort set kun roddataene og begrænser frekvensen af kropsopdateringer. For en skjult spiller, der vises som en Lookalike, modtager klienten fortsat kropsopdateringer med den normale frekvens for spillerens afstand, men ingen ansigts-, øjen- eller fingerdata. Den reducerede prioritet for skjulte avatarer gælder kun spillere, som klienten slet ikke tegner (uden for dit synsfelt, når Cull Avatars by View er slået til).

Når prioriteringen af en anden spillers avatar ikke længere omfatter ansigtsdata, slår spillet avatarens læbesynkronisering og øjenbevægelser fra. Visemer, blink, øjenbevægelser og værdier fra [ansigtssporing via OSC](/avatars/osc-face-tracking) opdateres først på kopien, når spilleren igen er tæt på og i synsfeltet. Tag højde for det, når du laver effekter, der afhænger af parametre fra ansigtssporing. Bevægelserne i effekterne kan ikke ses, hvis spilleren med avataren er langt væk eller bag den spiller, der ser avataren.

## Relaterede sider [#related]

[Animator-parametre](/avatars/animator-parameters) gennemgår `IsAnimatorEnabled` og de øvrige kerneparametre, [Lookalikes](/avatars/lookalikes) beskriver det, andre spilleres klienter tegner i stedet for en skjult avatar, og [OSC](/avatars/osc) beskriver resten af OSC-grænsefladen. Feltet View Position findes på komponenten [CVR Avatar](/cck/components/cvr-avatar).
