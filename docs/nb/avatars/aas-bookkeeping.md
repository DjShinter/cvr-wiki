---
title: "Synkronisering og profiler i AAS"
description: "Hvilke Animator-parametere Advanced Avatar Settings synkroniserer, bitbudsjettet på 3200 biter, hvor ofte verdiene sendes, parameternavn for menyvalg, lagring i profiler og loggmeldinger ved synkroniseringsfeil."
tags: [avatars, animator, aas, sync]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager (Assembly-CSharp.dll)"
sourceHash: "a160c41863ae"
---

Med Advanced Avatar Settings (AAS) når de egendefinerte Animator-parameterne dine andre spillere. Spillet synkroniserer dem bare hvis avkrysningsboksen Advanced Settings på [CVR Avatar](/cck/components/cvr-avatar) er merket av (boksen i overskriften til den utvidbare delen Advanced Settings). Parameterne deler et budsjett på 3200 biter: hvert synkroniserte flyttall eller heltall tar 32 biter, og hver gruppe på opptil åtte boolske verdier tar 8 biter. Parametere som ikke får plass, forblir lokale. Menyvalg for farger og styrespaker krever suffiks i parameternavnene (`-r`, `-g`, `-b` og `-x`, `-y`, `-z`). Spillet lagrer bare parametere knyttet til menyvalg i profiler.

## Vilkår for synkronisering [#which-parameters-sync]

Når avataren lastes inn, går spillet gjennom parameterne i avatarens `Animator` én gang, i samme rekkefølge som de står i kontrolleren. En parameter synkroniseres bare hvis alle vilkårene er oppfylt: avkrysningsboksen Advanced Settings på CVR Avatar er merket av, navnet begynner ikke med `#`, parameteren er av en annen type enn Trigger, den er verken en [kjerneparameter](/avatars/animator-parameters/) eller styrt av en animasjonskurve, og den får fortsatt plass i bitbudsjettet.

Det har ingen betydning for synkroniseringen om parameteren inngår i menyen Advanced Settings. Alle parametere i kontrolleren som oppfyller vilkårene, teller med, også gamle parametere du ikke lenger bruker. Hvis avkrysningsboksen Advanced Settings er slått av, synkroniserer spillet ingen egendefinerte parametere på avataren.

## Bitbudsjett [#bit-budget]

| Parametertype | Plass i budsjettet |
| --- | --- |
| Float | 32 biter |
| Int | 32 biter (hele heltallsområdet synkroniseres) |
| Bool | 8 biter for den første boolske verdien i hver gruppe på åtte, `0` for de neste sju |
| Trigger | 0 (alltid lokal) |

Spillet kontrollerer parameterne én om gangen i kontrollerens rekkefølge. Hvis en parameter ville ført til at summen oversteg 3200, hopper spillet over den slik at den forblir lokal. Senere parametere som krever færre biter, kan likevel få plass, for eksempel en boolsk verdi som inngår i en gruppe som allerede er påbegynt. Spillet varsler ikke når en parameter utelates, så behold litt ledig plass i budsjettet.

CCK viser forbruket i delen Advanced Settings på CVR Avatar som `(current, generated) of 3200 Synced Bits used`. Det første tallet gjelder den gjeldende kontrolleren i Animation Overrides, mens det andre viser hvor mye kontrolleren som CCK kan generere fra menyvalgene dine, vil bruke. CCK teller også parametere som styres av animasjonskurver, selv om spillet utelater dem. Tallet i CCK kan derfor være litt høyere enn det faktiske forbruket i spillet.

## Overføring av verdier til andre spillere [#how-values-reach-other-players]

Andre spilleres klienter bruker verdiene dine bare hvis deres kopi av avataren har de samme synkroniserte parameterne, med samme navn og typer i samme rekkefølge. Dette er tilfellet når alle har lastet inn samme opplasting. Hvis en kopi avviker, som regel fordi en klient fortsatt har en eldre versjon, ignorerer den verdiene dine, beholder standardverdiene og skriver den andre logglinjen under [Synkroniseringsfeil](#when-sync-fails).

Klienten din sender endrede synkroniserte verdier omtrent hvert fjerde serversteg (ti ganger i sekundet med standardfrekvensen på 40, som serveren kan endre). Hvis en verdi endres og går tilbake til forrige verdi mellom to sendinger, kan det hende at ingen andre mottar endringen. En klient som nettopp har begynt å motta verdier fra deg, eller har gått glipp av en oppdatering, får først et komplett sett med verdier og ignorerer endringer frem til den har mottatt det.

Hvis en annen spillers klient blir ferdig med å laste inn avataren din før din egen klient, holder den kopien skjult til klienten din har lastet inn avataren eller den første posituren og verdiene dine har kommet frem. Komponenter og skript på avataren kjører fortsatt `Awake` og `OnEnable` før verdiene tas i bruk. Der ser de derfor kontrollerens standardverdier. Før 2026.4.0 aktiverte mottakerklienten avataren og skjulte den igjen mens den ventet.

I mellomtiden ser den andre spilleren din [Lookalike](/avatars/lookalikes) eller reservefiguren, med teksten Waiting for wearer under navneskiltet ditt. En ventende avatarkopi hindrer ikke lenger innlasting av andre avatarer på klienten. Hvis klienten din melder at innlastingen mislyktes, for eksempel fordi et skript på avataren ikke blir ferdig med oppsettet eller fordi dine egne filtre blokkerer avataren lokalt, avbryter andre spilleres klienter innlastingen av sin kopi. De viser at innlastingen mislyktes ved å vise reservefiguren som et rødt hologram med teksten Failed to load under navneskiltet ditt. Hvis klienten din senere melder at avataren er lastet inn, laster de den inn på nytt. Under nedlastingen rapporterer klienten fremdriften minst hvert 20. sekund så lenge den øker. En treg nedlasting ser dermed ikke lenger ut som en innlastingsfeil for andre spillere.

## Menyvalg og parameternavn i Advanced Settings [#advanced-settings-entries-and-parameter-names]

Spillet leser alle oppføringene i Advanced Settings og finner ut hvilke Animator-parametere de styrer, ut fra parameternavnet for hver oppføring.

| Type menyvalg | Animator-parametere |
| --- | --- |
| Color | `<name>-r`, `<name>-g`, `<name>-b` |
| Joystick 3D, Input Vector 3 | `<name>-x`, `<name>-y`, `<name>-z` |
| Joystick 2D, Input Vector 2 | `<name>-x`, `<name>-y` |
| Øvrige typer (Toggle, Dropdown, Slider, Input Single) | `<name>` |

En fargevelger med navnet `HairColor` trenger derfor flyttallsparameterne `HairColor-r`, `HairColor-g` og `HairColor-b` i kontrolleren. En enkelt parameter med navnet `HairColor` mottar ingen verdier fra fargevelgeren. Det er koblingen mellom parameternavnet og menyvalget som gjør at parameteren kan lagres i profiler.

## Profiler [#profiles]

Når spilleren lagrer en profil, lagrer spillet de gjeldende verdiene for alle parametere som tilhører et menyvalg, med unntak av kjerneparametere og parametere styrt av animasjonskurver. En parameter som bare styres av utløsere, drivere, parameterstrømmer eller OSC, synkroniseres fortsatt hvis den får plass i budsjettet, men lagres aldri i profiler.

Når avataren lastes inn, setter spillet først standardverdiene for menyvalgene og laster deretter inn profilen spilleren sist valgte for avataren, hvis det finnes en slik profil. Ved innlasting av en profil fra menyen eller via OSC-kommandoen `/avatar/profile/change` skriver spillet de lagrede verdiene på samme måte som ved endringer i menyen, slik at de synkroniseres. Spillet bruker bare standardverdiene og profilene på denne måten på din egen avatar. Kopiene hos andre spillere mottar verdiene gjennom synkroniseringen.

Spillet lagrer profilene for hver avatar i én fil, `<avatar id>.advavtr`, i mappen `AvatarsAdvancedSettingsProfiles` under spillets datamappe (mappen som inneholder `Player.log`, se [Spillogger](/logs/)). Slett filen for å gjenopprette avatarens standardinnstillinger uten lagrede profiler. En lagret profil identifiserer parameterne bare ved navn. Hvis du gir en parameter nytt navn, setter ikke gamle profiler lenger verdien for den.

## Synkroniseringsfeil [#when-sync-fails]

Disse linjene i spilloggen angir at noe har gått galt:

| Logglinje | Betydning |
| --- | --- |
| `Could not lay out the synced parameters of <avatar>, none of them will sync: <reason>` | Klienten til spilleren som bruker avataren, klarte ikke å opprette synkroniseringsoppsettet. Ingen egendefinerte parametere på avataren synkroniseres. |
| `Ignoring <player>'s avatar settings, their copy of the avatar has different parameters from ours` | Mottakerklientens kopi av avataren har et annet sett med synkroniserte parametere, som regel fordi de to klientene har lastet inn ulike versjoner av avataren. Kopien beholder standardverdiene. |

Test synkroniseringen ved å endre et menyvalg på én klient og se på avataren fra en annen klient i samme instans. Parametere som endres på din egen skjerm uten at endringen vises på den andre klienten, er lokale. Kontroller prefikset `#`, parametertypen, bitbudsjettet og avkrysningsboksen Advanced Settings på CVR Avatar. Bruk den opplastede avataren til testen. Når du bruker en Build & Test-avatar, vises du som Incompatible for andre spillere (de ser reservefiguren), og spillet sender ingen av parameterverdiene dine (se [Testing av lokale builds](/cck/testing-and-performance#testing-local-builds)).
