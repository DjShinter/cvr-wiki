---
title: "Synkronisering og profiler i AAS"
description: "Synkronisering af avatarens Animator-parametre via Advanced Avatar Settings, budgettet på 3200 bit, sendefrekvens, parameternavne i menuen, lagring i profiler og logbeskeder ved synkroniseringsfejl."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

Advanced Avatar Settings (AAS) sørger for, at avatarens egne Animator-parametre når frem til andre spillere. De synkroniseres kun, når afkrydsningsfeltet Advanced Settings på [CVR Avatar](/cck/components/cvr-avatar) er markeret (feltet i overskriften på den udfoldelige sektion Advanced Settings). Parametrene deler et budget på 3200 bit, hvor hver synkroniseret float- eller int-parameter optager 32 bit, og hver gruppe på op til otte bool-parametre optager 8 bit. Parametre, der ikke er plads til, forbliver lokale. Menupunkter til farvevalg og joysticks kræver endelser på parameternavnene (`-r`, `-g`, `-b` og `-x`, `-y`, `-z`). Kun parametre, der hører til et menupunkt, gemmes i profiler.

## Krav til synkronisering [#which-parameters-sync]

Når avataren indlæses, gennemgår spillet parametrene på avatarens `Animator` én gang i controllerens rækkefølge. En parameter synkroniseres kun, hvis alle følgende betingelser er opfyldt. Afkrydsningsfeltet Advanced Settings på CVR Avatar skal være markeret, navnet må ikke begynde med `#`, parameteren må ikke være af typen Trigger, og den må hverken være en [kerneparameter](/avatars/animator-parameters/) eller være styret af en animationskurve. Der skal desuden stadig være plads til den i budgettet.

Menuen Advanced Settings har ingen betydning for, om en parameter synkroniseres. Alle parametre på controlleren, der opfylder kravene, tæller med, så selv gamle parametre, som du ikke længere bruger, optager plads i budgettet. Hvis afkrydsningsfeltet Advanced Settings ikke er markeret, synkroniseres ingen af avatarens egne parametre.

## Bitbudget [#bit-budget]

| Parametertype | Forbrug |
| --- | --- |
| Float | 32 bit |
| Int | 32 bit (hele heltalsintervallet synkroniseres) |
| Bool | 8 bit for den første bool-parameter i hver gruppe på otte, `0` for de næste syv |
| Trigger | 0 (altid lokal) |

Spillet kontrollerer én parameter ad gangen i controllerens rækkefølge. Hvis en parameter ville bringe forbruget over 3200 bit, springer spillet den over, og den forbliver lokal. Efterfølgende parametre, der kræver færre bit, kan stadig komme med, f.eks. en bool-parameter i en allerede påbegyndt gruppe. Spillet giver ingen advarsel, når en parameter springes over, så sørg for lidt ekstra plads i budgettet.

CCK viser forbruget i sektionen Advanced Settings på CVR Avatar som `(current, generated) of 3200 Synced Bits used`. Det første tal angiver forbruget for den nuværende controller i Animation Overrides, mens det andet angiver forbruget for den controller, CCK ville generere ud fra dine menupunkter. CCK tæller også parametre styret af animationskurver med, selv om spillet udelader dem. Det viste forbrug kan derfor være lidt højere end det faktiske forbrug i spillet.

## Overførsel af værdier til andre spillere [#how-values-reach-other-players]

Andre spilleres klienter anvender kun dine værdier, hvis deres kopi af din avatar har de samme synkroniserede parametre med samme navne og typer i samme rækkefølge. Det er tilfældet, når alle har indlæst den samme upload. En kopi, der afviger, typisk fordi en klient stadig har en ældre version, ignorerer værdierne, beholder sine standardværdier og skriver den anden logbesked under [Synkroniseringsfejl](#when-sync-fails).

Din klient sender de ændrede synkroniserede værdier omtrent hvert fjerde servertrin (ti gange i sekundet ved standardfrekvensen på 40 servertrin i sekundet, som serveren kan ændre). En værdi, der ændres og vender tilbage til sin tidligere værdi mellem to afsendelser, når derfor muligvis aldrig frem til andre. En klient, der lige er begyndt at modtage værdier fra dig eller er gået glip af en opdatering, modtager først et komplet sæt værdier og ignorerer ændringer, indtil det er modtaget.

Hvis en anden spillers klient bliver færdig med at indlæse din avatar før din egen klient, holder den sin kopi skjult, indtil din klient har indlæst avataren, eller din første positur og dine første værdier er nået frem. Komponenter og scripts på avataren kører stadig `Awake` og `OnEnable`, før dine værdier anvendes, så de har på det tidspunkt adgang til controllerens standardværdier. Før 2026.4.0 aktiverede modtageren avataren og skjulte den igen i ventetiden.

I mellemtiden ser den anden spiller din [Lookalike](/avatars/lookalikes) eller reservefiguren med teksten Waiting for wearer under dit navneskilt. En avatar, der venter på denne måde, forsinker ikke længere indlæsningen af andre avatarer på modtagerens klient. Hvis din egen klient melder, at indlæsningen af avataren mislykkedes, f.eks. fordi et script ikke bliver færdigt med opsætningen, eller fordi dine egne filtre blokerer avataren, afbryder andre spilleres klienter indlæsningen og viser i stedet reservefiguren som et rødt hologram med teksten Failed to load under dit navneskilt. Når din klient senere melder, at avataren er indlæst, indlæser de den igen. Under download af avataren melder din klient om fremdriften mindst hvert 20. sekund, så længe den stiger. En langsom download fremstår derfor ikke længere som en fejl for andre spillere.

## Menupunkter og parameternavne i Advanced Settings [#advanced-settings-entries-and-parameter-names]

Spillet gennemgår alle menupunkter i Advanced Settings og registrerer ud fra hvert menupunkts parameternavn, hvilke Animator-parametre det styrer.

| Type af menupunkt | Animator-parametre |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Alle øvrige (Toggle, Dropdown, Slider, Input Single) | `<name>` |

En farvevælger med navnet `HairColor` kræver altså float-parametrene `HairColor-r`, `HairColor-g` og `HairColor-b` på controlleren. En enkelt parameter med navnet `HairColor` modtager ingen værdi fra farvevælgeren. En parameter kan gemmes i profiler, når et menupunkt henviser til den.

## Profiler [#profiles]

En profil gemmer alle parametre, der hører til et menupunkt, og som hverken er kerneparametre eller styres af en animationskurve, med den værdi, de har, når spilleren gemmer profilen. Hvis du kun styrer en parameter via triggere, Animator-drivere, parameterstrømme eller OSC, synkroniseres den stadig, hvis den kan rummes i budgettet, men den gemmes aldrig.

Når din avatar indlæses, anvender spillet først menupunkternes standardværdier og indlæser derefter den profil, spilleren senest valgte for avataren, hvis der findes en. Når en profil indlæses fra menuen eller via OSC `/avatar/profile/change`, skriver spillet de gemte værdier på samme måde som ved ændringer i menuen, så de synkroniseres på samme måde. Spillet anvender kun standardværdier og profiler på din egen avatar på denne måde. Andre spilleres kopier modtager værdierne via synkronisering.

Spillet gemmer hver avatars profiler i én fil, `<avatar id>.advavtr`, i mappen `AvatarsAdvancedSettingsProfiles` i spillets datamappe (den mappe, der indeholder `Player.log`, se [Spillets log](/logs/)). Slet filen for at gendanne avatarens standardværdier uden gemte profiler. En profil husker kun parameternavnene, så hvis du omdøber en parameter, kan gamle profiler ikke længere indstille dens værdi.

## Synkroniseringsfejl [#when-sync-fails]

Følgende linjer i spillets log betyder, at noget er gået galt.

| Logbesked | Betydning |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | Klienten hos spilleren, der bruger avataren, kunne ikke oprette synkroniseringslayoutet. Ingen af avatarens egne parametre synkroniseres. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | Modtagerens kopi af avataren har et andet sæt synkroniserede parametre, som regel fordi de to klienter har indlæst forskellige versioner af avataren. Kopien beholder sine standardværdier. |

Test synkroniseringen ved at ændre et menupunkt på én klient og betragte avataren fra en anden klient i samme instans. Parametre, der ændrer sig på din egen skærm, men ikke på den anden klients, er lokale. Kontrollér præfikset `#`, typen, budgettet og afkrydsningsfeltet Advanced Settings på CVR Avatar. Brug den uploadede avatar til testen. Mens du bruger en Build & Test-avatar, står der Incompatible hos andre spillere (de ser reservefiguren), og spillet sender ingen af dine parameterværdier (se [Test af lokale builds](/cck/testing-and-performance#testing-local-builds)).
