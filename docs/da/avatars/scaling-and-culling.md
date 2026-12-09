---
title: "Skalering og frasortering"
description: "Universel skalering af avatarer i det aktuelle spilbuild, herunder højdegrænser, anvendelse af skalering, ældre skaleringsanimationer og OSC-adresser samt frasortering og begrænsning af netværksdata for andre spilleres avatarer."
tags: [avatars, runtime, scaling, culling, network, osc]
source: "ABI_RC.Systems.AvatarScaling.UniversalScaling (Assembly-CSharp.dll)"
sourceHash: "fc184f350df4"
---

Spillet kan ændre størrelsen på alle avatarer, også dem uden en skaleringsmenu. En klient kan skjule andre spilleres avatarer eller modtage færre netværksdata, når den ikke behøver at vise dem. Begge funktioner har betydning for din avatars skalering, Animator og ansigt hos andre spillere.

## Universel skalering [#universal-scaling]

Med universel skalering kan spilleren vælge en højde for enhver avatar. Ved indlæsning bruger spillet Y-koordinaten i View Position på [CVR Avatar](/cck/components/cvr-avatar) som avatarens naturlige øjenhøjde i meter. Al skalering beregnes ud fra denne højde. Implementeringen ligger i `ABI_RC.Systems.AvatarScaling.UniversalScaling` og `ABI_RC.Core.Player.PlayerSetup` i `Assembly-CSharp.dll`.

### Højdegrænser [#range]

Kilden til anmodningen afgør intervallet.

| Kilde | Interval | Anvendelse |
|--------|-------|---------|
| Spiller | Fra `0.2` m til `5` m eller det smallere interval, som en verdensregel angiver | Skyderen Avatar Scale, skaleringsgestussen, nulstilling af højden og knappen Copy Height på en spillers side |
| Ekstern | Fra `0.01` m til `10000` m eller verdens interval, hvis den angiver et | OSC `/avatar/eyeheight` og mods |
| Verden | Fra `0.01` m til `10000` m | Verdensregler |

En verdensregel kan slå manuel skalering fra eller indsnævre spillerens interval. Spillet begrænser begge grænseværdier til intervallet fra `0.2` til `5` m og fjerner reglerne, når spilleren forlader verdenen. Hvis verdenen har angivet din højde, gendanner spillet den højde, du selv valgte. I det aktuelle spilbuild kan kun mods angive reglerne. CCK, Lua og WASM har ingen adgang til dem. Når manuel skalering er slået fra, ignorerer spillet anmodninger fra spilleren og fra OSC. Scripts kan læse højden med Lua-metoden `GetHeight` på `Avatar` eller WASM-metoderne `GetInitialHeight` og `GetCurrentHeight`, men kan ikke ændre den. Se [CVR-bindinger](/wasm/api/cvr-bindings).

### Anvendelse af skalering [#how-the-scale-is-applied]

På din egen klient skriver spillet til avatarrodens `localScale` for hvert billede.

```csharp
float s = InitialScale.y * (height / initialEyeHeight);
AvatarTransform.localScale = new Vector3(s, s, s);
```

`InitialScale` er rodobjektets skalering ved upload. Spillet bruger kun Y-værdien, så en rod med forskellig skalering langs akserne får ens skalering på alle akser, mens universel skalering er aktiv. Når skaleringen ændres, tilpasser spillet spillerens collider (aldrig under `0.05`), spilleområdet, det bærbare kamera, menuerne og controllerstrålerne.

Din klient sender højden som øjenhøjde i roddataene over netværket. Andre klienter bruger øjenhøjden og rodskaleringen på deres kopi af avataren på samme måde. De tilpasser også spillerkapslen til en højde på mindst `0.5` m og en radius på `height / 6` (mindst `0.05` m). Skaleringen på andre klienter følger det netværkssynkroniserede IK-rig og virker derfor kun på Humanoid-avatarer.

| Indstillingsnøgle | Standard | Betydning |
|-------------|---------|---------|
| `AvatarHeight` | `0` (ingen gemt højde) | Senest valgte højde i meter. |
| `AvatarScalingPersistHeight` | `false` | Bevarer højden ved avatarskift. Når indstillingen er slået fra, starter hver avatar ved sin egen øjenhøjde. |
| `AvatarScalingSmooth` | `false` | Ændrer højden gradvist til den nye værdi. |
| `GestureAvatarScale` | `2` | Skaleringsgestus i VR, hvor `0` slår gestussen fra, `1` bruger grebsknappen, og `2` bruger grebs- og udløserknappen. |
| `GestureAvatarScaleInvert` | `false` | Bytter om på de håndbevægelser, der gør avataren større og mindre. |
| `ControlScalingDetectLegacy` | `true` | Registrerer skaleringsanimationer som beskrevet nedenfor. |

### Ældre skaleringsanimationer [#legacy-scaling-animations]

Ældre avatarer kan skalere sig selv ved at animere rodens `localScale` via en kontakt eller skyder i menuen. Når registrering af ældre skalering er slået til, holder spillet øje med ændringer i rodens skalering, som det ikke selv har skrevet. Sker en sådan ændring mere end ét sekund efter den seneste universelle skalering, skifter spillet til tilstanden for ældre skalering. Det lader animationen styre roden og tilpasser den gemte højde (`initialEyeHeight * animatedScale.y / InitialScale.y`). Spillet sender denne højde over netværket, så andre spillere også ser den animerede størrelse.

Næste gang du bruger skyderen, gestussen eller OSC, overtager universel skalering igen og overskriver animationen. Hvis registrering af ældre skalering er slået fra, har animationer af rodskaleringen ingen virkning. Spillet registrerer heller ikke ældre skalering i det første sekund efter indlæsning, så det overskriver værdien fra en standardtilstand, der skalerer roden.

### OSC-adresser [#osc-endpoints]

OSC-avatarmodulet stiller skaleringen til rådighed, og OSCQuery viser også de skrivebeskyttede værdier. [Ansigtssporing via OSC](/avatars/osc-face-tracking) beskriver resten af OSC-grænsefladen.

| Adresse | Retning | Type | Betydning |
|---------|-----------|------|---------|
| `/avatar/eyeheight` | Ind og ud | float | Aktuel øjenhøjde i meter. En float-værdi angiver højden som en ekstern anmodning. Spillet sender værdien, når højden ændres, og efter avatarskift. |
| `/avatar/eyeheightmin` | Ud | float | Den mindste højde, spilleren kan vælge. |
| `/avatar/eyeheightmax` | Ud | float | Den største højde, spilleren kan vælge. |
| `/avatar/eyeheightscalingallowed` | Ud | bool | `false`, når en verdensregel slår skalering fra. Spillet ignorerer da skrivning til `/avatar/eyeheight`. |

### Opsætning af avatarskalering [#what-to-do-as-a-creator]

1. Placér View Position på [CVR Avatar](/cck/components/cvr-avatar) ved øjnene. Positionen bestemmer den øjenhøjde, som al skalering tager udgangspunkt i. En for høj synsposition gør derfor avataren for lille ved enhver valgt højde.
2. Fjern kontakter og skydere, der animerer rodskaleringen. Universel skalering virker for alle spillere, mens spillere med registrering af ældre skalering slået fra aldrig ser animationen.
3. Animér et underordnet objekt, hvis størrelseseffekten kun skal påvirke en del af avataren. Spillet overskriver kun rodens skalering.

## Frasortering af andre spilleres avatarer [#remote-avatar-culling]

Hver klient afgør, om den skal tegne en anden spillers avatar, og hvor mange netværksdata den skal anmode om. Implementeringen ligger i `ABI_RC.Systems.NetworkIK.NetworkPlayerSystem` med dets `CullingJob`, begge i `Assembly-CSharp.dll`.

### Kameraer i synsfeltsberegningen [#cameras-that-count]

Spillet vurderer hver anden spiller i forhold til dit eget synspunkt (den aktive lydlytter) og op til otte prioriterede kameraer. Det bærbare kamera og banekameraet registrerer sig som prioriterede, så avatarer i deres synsfelt tæller som synlige, selv når du ser i en anden retning. Kun aktive, aktiverede kameraer tæller med. Spejle indgår ikke.

En spiller er i synsfeltet, hvis rodpositionen er inden for `3` m af ét af kameraerne, eller hvis retningen til roden afviger mindre end ca. 101 grader fra kameraets fremadretning (et skalarprodukt på mindst `-0.2`). Spillet bruger en bred kegle frem for kameraets afskårne synspyramide. Afstandene nedenfor måles til det nærmeste kamera, der tæller med.

### Hvorfor bliver en avatar frasorteret? [#why-an-avatar-gets-culled]

Spillet skjuler kun avatarer via dette filter, hvis spilleren har slået en af de tre indstillinger under indholdsfilteret til.

| Årsag | Indstillingsnøgle | Standard | Regel |
|--------|-------------|---------|------|
| `Distance` | `ContentFilterBlockAvatarsAtDistance`, afstand i `ContentFilterBlockAvatarsAtDistanceDistance` | Fra, `10` m | Spillet skjuler avataren uden for grænsen og viser den igen `0.5` m inden for grænsen. |
| `View` | `ContentFilterBlockAvatarsOutsideView` | Fra | Spillet skjuler avataren uden for synsfeltet. |
| `Rank` | `ContentFilterBlockAvatarsUseMaximumLimit`, antal i `ContentFilterBlockAvatarsMaximumLimit` | Fra, `10` | Spillet viser de nærmeste avatarer op til antalsgrænsen. Avatarer, som allerede vises, får en fordel på `1.5` m, så de ikke blinker ved grænsen. |

Spillet undtager venner fra afstands- og rangfiltrering, medmindre spilleren slår `ContentFilterBlockAvatarsAtDistanceDistanceFilterFriends` til. Undtagne venner optager ingen pladser i rangfilteret.

Spillet frasorterer navneskilte separat og viser kun et navneskilt, mens spilleren er i synsfeltet og inden for `25` m.

### Frasorteringens forløb [#what-happens-when-an-avatar-is-culled]

1. I det billede, hvor spillet frasorterer avataren, sætter det kerneparameteren `IsAnimatorEnabled` til `false`, og Animator evaluerer værdien én gang. Brug parameteren til at vælge den tilstand, avataren skal fryse i. Se [Animator-parametre](/avatars/animator-parameters).
2. Spillet deaktiverer avatarens rod-GameObject i næste billede. Animator bevarer sin tilstand, mens den er slået fra.
3. Mens avataren er skjult, holder klienten op med at anvende kerneparametrene fra bevægelsespakken og afmelder spillerens [Advanced Avatar Settings](/avatars/aas-bookkeeping)-strøm.
4. Når avataren vises igen, aktiverer spillet rodobjektet, sætter `IsAnimatorEnabled` til `true`, anvender de gemte AAS-værdier, skriver alle kerneværdier igen og tvinger `CancelEmote` til i ét billede.

Når roden er inaktiv, stopper Animator, Dynamic Bones og Magica Cloth (se [Dynamik](/avatars/dynamics)), Unity-constraints, partikler, lydkilder, lys, Lua-scripts, opdateringer af Custom Render Texture og alt andet, der kræver et aktivt GameObject. Uden for avataren fortsætter spillerens stemme, spillerkapslens collider (stadig skaleret efter højden fra netværket), navneskiltet, rodpositionen og en reduceret strøm af netværksdata.

Hvis afstands- eller rangfilteret skjuler en avatar længere end `ExperimentalDormantAvatarSeconds` (standard `60`), fjerner spillet avataren helt fra hukommelsen og downloader og bygger den igen, når den kommer inden for grænsen. Synsfeltsfilteret fjerner aldrig avataren fra hukommelsen.

Synlige avatarer på andre klienter følger stadig Unitys egen frasortering. Spillet sætter Animator til Cull Update Transforms, så tilstandsmaskinen kører uden for skærmen, mens Animator undlader at opdatere knoglerne, når ingen af avatarens renderere er synlige.

## Prioritering af IK-netværksdata [#network-ik-interest]

Klienten oplyser også serveren om, hvor højt den prioriterer data fra hver anden spiller, uafhængigt af selve frasorteringen. Klienten beregner værdien ud fra afstanden til nærmeste relevante kamera, om den tegner avataren, og om avataren er i synsfeltet. En hysterese på `0.5` m forhindrer hyppige skift ved grænserne. Klienten sender ændringer højst én gang pr. `0.15` s, og serveren reducerer størrelsen og frekvensen af spillerens IK-netværkspakker på tilsvarende måde som ved regulering af stemmedata.

Klienten anmoder kun om ansigts-, øjen- og fingerdata for spillere i synsfeltet. Når prioriteten falder, bortfalder først ansigts- og øjensporing og derefter fingerdata. Ved de laveste niveauer indeholder pakken stort set kun roden, og spillet begrænser opdateringsfrekvensen for kroppens muskeldata. Skjulte avatarer får deres eget reducerede niveau. De præcise afstandstrin hører til serverprotokollen og er ikke tilgængelige i `Assembly-CSharp.dll`.

Når klienten ikke længere anmoder om ansigtsdata for en anden spillers avatar, slår spillet komponenterne til læbesynkronisering og øjenbevægelser fra. Visemer, blink, øjenbevægelser og værdier fra [ansigtssporing via OSC](/avatars/osc-face-tracking) opdateres først på kopien, når spilleren igen er tæt nok på og i synsfeltet. Tag højde for det ved effekter, der bruger parametre fra ansigtssporing. Spillere længere væk eller bag seeren viser ikke effekternes bevægelser.

## Relaterede sider [#related]

[Animator-parametre](/avatars/animator-parameters) gennemgår `IsAnimatorEnabled` og de øvrige kerneparametre, og [Ansigtssporing via OSC](/avatars/osc-face-tracking) beskriver resten af OSC-grænsefladen. Angiv View Position på [CVR Avatar](/cck/components/cvr-avatar).
