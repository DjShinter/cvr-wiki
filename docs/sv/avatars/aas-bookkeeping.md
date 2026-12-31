---
title: "Synkronisering och profiler i AAS"
description: "Avatarparametrar som synkroniseras via Advanced Avatar Settings, fördelningen av 3200 bitar, hur ofta värden skickas och loggrader vid synkfel."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "9c2cdfe2d684"
---

Advanced Avatar Settings (AAS) överför egna Animator-parametrar till andra spelare. Egna parametrar synkroniseras bara när kryssrutan Advanced Settings på [CVR Avatar](/cck/components/cvr-avatar) är markerad (rutan i rubriken till det utfällbara avsnittet Advanced Settings). De delar på 3200 bitar. Varje synkroniserat flyttal eller heltal tar 32 bitar och varje grupp om högst åtta booleska värden tar 8 bitar. Parametrar som inte får plats förblir lokala. Menyposter för färg och styrspak kräver suffix i parameternamnen (`-r`, `-g`, `-b` och `-x`, `-y`, `-z`), och bara parametrar som hör till en menypost sparas i profiler.

## Villkor för synkronisering [#which-parameters-sync]

När avataren läses in går spelet igenom parametrarna i avatarens `Animator` en gång, i kontrollerns ordning. För att en parameter ska synkroniseras måste alla villkor vara uppfyllda. Kryssrutan Advanced Settings på CVR Avatar ska vara markerad, namnet får inte börja med `#`, parametern får varken vara av typen Trigger, vara en [kärnparameter](/avatars/animator-parameters/) eller styras av en animationskurva, och den måste fortfarande få plats i budgeten.

Menyn Advanced Settings påverkar inte vilka parametrar som synkroniseras. Alla parametrar i kontrollern som uppfyller villkoren räknas, även oanvända parametrar som ligger kvar. Om kryssrutan Advanced Settings är avmarkerad synkroniseras inga egna parametrar alls.

## Bitbudget [#bit-budget]

| Parametertyp | Bitåtgång |
| --- | --- |
| Float | 32 bitar |
| Int | 32 bitar (hela heltalsintervallet synkroniseras) |
| Bool | 8 bitar för det första booleska värdet i varje grupp om åtta, `0` för vart och ett av de följande sju |
| Trigger | 0 (alltid lokal) |

Spelet kontrollerar en parameter i taget i kontrollerns ordning. En parameter som skulle få summan att överstiga 3200 hoppas över och förblir lokal. Efterföljande parametrar som tar färre bitar kan fortfarande få plats, till exempel ett booleskt värde i en redan påbörjad grupp. Lämna marginal i budgeten eftersom spelet inte varnar när en parameter hoppas över.

CCK visar bitåtgången i det utfällbara avsnittet Advanced Settings på CVR Avatar som `(current, generated) of 3200 Synced Bits used`. Det första talet gäller den befintliga kontrollern i Animation Overrides. Det andra anger bitåtgången för den kontroller som CCK skulle generera från menyposterna. CCK räknar även med parametrar som styrs av animationskurvor, medan spelet utelämnar dem. CCK:s värde kan därför vara något högre än den faktiska bitåtgången i spelet.

## Överföring av värden till andra spelare [#how-values-reach-other-players]

Andra spelares klienter tillämpar bärarens värden bara om deras kopia av avataren har samma synkroniserade parametrar, med samma namn och typer i samma ordning. Det är fallet när alla har läst in samma uppladdning. En kopia som avviker, oftast för att klienten fortfarande har en äldre version, ignorerar värdena och behåller sina standardvärden. Klienten skriver då den andra loggraden under [Synkroniseringsfel](#when-sync-fails).

Bärarens klient skickar de ändrade synkroniserade värdena ungefär vart fjärde serversteg (tio gånger per sekund med standardfrekvensen 40 steg per sekund, som servern kan ändra). Ett värde som ändras och återgår mellan två sändningar kanske därför aldrig når andra spelare. En klient som precis börjat ta emot värden från bäraren eller som missat en uppdatering får först en fullständig uppsättning värden och ignorerar ändringar fram till dess.

Om en annan spelares klient har läst in avataren innan bärarens egen klient är klar hålls kopian dold tills bärarens klient har läst in avataren eller tills den första posen och värdena har kommit fram. Komponenter och skript på avataren kör ändå `Awake` och `OnEnable` innan bärarens värden tillämpas, så där gäller kontrollerns standardvärden. Före 2026.4.0 aktiverade mottagaren avataren och dolde den sedan igen under väntan.

Under tiden visas bärarens [Lookalike](/avatars/lookalikes) eller reservfigur med texten Waiting for wearer under namnskylten. En väntande kopia hindrar inte längre andra avatarer från att läsas in på den klienten. Om bärarens klient rapporterar att inläsningen misslyckades, exempelvis för att ett skript inte blir klart med sin konfiguration eller för att bärarens egna filter blockerar avataren, avbryter andra klienter inläsningen. De visar reservfiguren som ett rött hologram med texten Failed to load under bärarens namnskylt. När bärarens klient senare rapporterar att avataren har lästs in gör de ett nytt inläsningsförsök. Under nedladdningen rapporterar bärarens klient förloppet minst var tjugonde sekund så länge nedladdningen går framåt. En långsam nedladdning ser därför inte längre ut som en misslyckad inläsning för andra spelare.

## Menyposter i Advanced Settings och parameternamn [#advanced-settings-entries-and-parameter-names]

Spelet läser varje post i Advanced Settings och registrerar utifrån postens parameternamn vilka Animator-parametrar den styr.

| Typ av menypost | Animator-parametrar |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Övriga typer (Toggle, Dropdown, Slider, Input Single) | `<name>` |

En färgväljare med namnet `HairColor` behöver därmed flyttalsparametrarna `HairColor-r`, `HairColor-g` och `HairColor-b` i kontrollern. En ensam parameter med namnet `HairColor` får inget värde från färgväljaren. Kopplingen till en menypost är en förutsättning för att parametern ska kunna sparas i en profil.

## Profiler [#profiles]

En profil sparar alla parametrar som hör till en menypost och som varken är kärnparametrar eller styrs av en animationskurva, med det värde de har när spelaren sparar. En parameter som bara styrs via utlösare, Animator-drivare, parameterströmmar eller OSC synkroniseras om den ryms inom budgeten, men sparas aldrig i en profil.

När avataren läses in tillämpar spelet först menyposternas standardvärden och läser sedan in den profil som spelaren senast valde för avataren, om det finns en sådan. Vid inläsning av en profil, via menyn eller OSC-kommandot `/avatar/profile/change`, skrivs varje sparat värde på samma sätt som via menyn. Därmed synkroniseras värdet som vid en menyändring. Standardvärden och profiler tillämpas på det här sättet bara på spelarens egen avatar. Andra spelares kopior får värdena genom synkroniseringen.

Spelet lagrar varje avatars profiler i en fil, `<avatar id>.advavtr`, i mappen `AvatarsAdvancedSettingsProfiles` under spelets datamapp (mappen där `Player.log` finns, se [Spelloggar](/logs/)). Ta bort filen för att återställa avatarens standardvärden och radera alla sparade profiler. En sparad profil håller bara reda på parameternamnen, så efter ett namnbyte tillämpar äldre profiler inte längre värdet på parametern.

## Synkroniseringsfel [#when-sync-fails]

Följande rader i spelloggen visar att ett fel har uppstått.

| Loggrad | Betydelse |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | Bärarens klient kunde inte skapa synklayouten. Ingen av avatarens egna parametrar synkroniseras. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | Mottagarens kopia av avataren har en annan uppsättning synkroniserade parametrar, oftast för att klienterna har läst in olika versioner av avataren. Kopian behåller sina standardvärden. |

Testa synkroniseringen genom att ändra en menypost på en klient och betrakta avataren från en annan klient i samma instans. Parametrar som ändras på den egna skärmen men inte på den andra klienten är lokala. Kontrollera prefixet `#`, parametertypen, budgeten och kryssrutan Advanced Settings på CVR Avatar. Testa med den uppladdade avataren. När en Build & Test-avatar används visas spelaren som Incompatible för andra spelare (de ser reservfiguren) och spelet skickar inga parametervärden (se [Test av lokala builds](/cck/testing-and-performance#testing-local-builds)).
