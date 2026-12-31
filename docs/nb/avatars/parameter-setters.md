---
title: "Parametersettere"
description: "Alle måtene avatarens Animator-parametere kan endres på under kjøring (Advanced Settings-menyen, profiler, OSC, utløsere, parameterstrømmer, Animator-drivere, Lua og WASM), hvilke endringer som når andre spillere, og hvilke regler som gjelder."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "7685783d392e"
---

Avatarens Animator-parametere kan endres fra flere steder, blant annet Advanced Settings-menyen, OSC-apper, CCK-komponenter på avataren og skript. Om andre spillere ser en endring, avhenger av hvordan verdien ble satt, og hvilken parameter det gjelder. Se denne siden hvis en verdi endres på din egen skjerm uten at andre ser endringen, eller hvis en parameterendring tilsynelatende ikke har noen virkning.

## Måter å endre parametere på [#who-can-change-a-parameter]

| Mekanisme | Oppsett | Synlig for andre spillere |
| --- | --- | --- |
| Advanced Settings-menyen i Quick Menu eller Main Menu | En oppføring i Advanced Settings-listen på [CVR Avatar](/cck/components/cvr-avatar) | Ja |
| Profiler og standardverdier i menyen | Ingenting. Spilleren lagrer profiler, og standardverdiene hentes fra menyoppføringene du har laget | Ja |
| OSC `/avatar/parameters/<name>` | En OSC-app på PC-en til spilleren som bruker avataren, se [OSC](/avatars/osc/) | Ja |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | Et utløserområde på avataren som pekere kan føres inn i | Ja |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream) med Output satt til Avatar Animator | En strømoppføring på avataren, se [Parameterstrømmer](/avatars/parameter-streams/) | Ja |
| CVR Parameter Stream med Output satt til Sub Animator | En strømoppføring med en annen `Animator` inne i avataren som mål | Nei |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) med avatarens egen `Animator` som mål | En driver der animasjonene dine endrer verdiene i feltene | Ja |
| [Animator Driver](/cck/state-behaviours/animator-driver), tilstandsatferd på avatarens kontroller | Oppgaver ved inngang i og utgang fra en tilstand | Ja, når den kjører på din egen klient |
| Lua `SetParameter` | Et Lua-skript, se [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Ja på den lokale spillerens egen avatar, nei på andres avatarer |
| WASM | Ikke mulig i gjeldende skriptbuild, se [WASM-skript](#wasm-scripts) | |

«Ja» betyr at spillet skriver verdien på klienten til spilleren som bruker avataren, og deretter synkroniserer den med alle andre via Advanced Avatar Settings (AAS). Dette skjer bare hvis parameteren har en synkroniseringsplass. Avkrysningsboksen Advanced Settings på CVR Avatar må være merket av, navnet kan ikke begynne med `#`, parameteren kan ikke være av typen Trigger, og den må få plass innenfor budsjettet på 3200 biter ([Synkronisering og profiler i AAS](/avatars/aas-bookkeeping/)). En parameter uten synkroniseringsplass endres bare på skjermen til spilleren som bruker avataren, uansett hvordan verdien settes.

Parameter Stream og Advanced Avatar Settings Trigger kjører bare på din egen avatarkopi. Spillet fjerner begge komponentene fra kopiene hos andre spillere når det laster dem inn. En strømoppføring med Sub Animator som mål påvirker dermed bare denne `Animator` på din egen skjerm.

Tilstandsatferden Animator Driver kjører også på avatarkopiene hos andre spillere, der den bare endrer den aktuelle kopien, med mindre du krysser av for Local Only. Tabellen under [Synkroniseringsregler](/cck/state-behaviours/animator-driver#sync-rules) dekker alle typer Animator-komponenter. En CVR Animator Driver med avatarens egen `Animator` som mål skriver på samme måte til parameteren på hver spillers avatarkopi når animasjonen på den aktuelle kopien endrer verdien i feltet.

## Felles regler for parameterendringer [#rules-every-path-shares]

Menyen, profiler, OSC, utløseren, parameterstrømmer med Avatar Animator som utgang, tilstandsatferden Animator Driver og Lua bruker alle samme parameterhåndtering i spillet. Det gjør også CVR Animator Driver med avatarens egen `Animator` som mål, men bare på klienten til spilleren som bruker avataren. Følgende regler gjelder.

1. Bruk et navn som stemmer nøyaktig med en parameter i avatarens `Animator`, inkludert store og små bokstaver. Hvis kontrolleren mangler parameteren, forkaster spillet verdien uten melding.
2. De 25 [kjerneparameterne](/avatars/animator-parameters/), som `GestureLeft` og `Grounded`, og alle parametere som styres av en animasjonskurve, er skrivebeskyttet. Spillet ignorerer forsøk på å endre dem.
3. Verdien konverteres til parameterens angitte type. Float beholder verdien, Int avrunder til nærmeste heltall, Bool blir `true` ved `0.5` eller høyere, og Trigger aktiveres ved `0.5` eller høyere og nullstilles ved lavere verdier.
4. Hvis en ny verdi av typen float, int eller bool er lik den forrige verdien spillet skrev, hopper spillet over endringen, se [Gjentatte parameterverdier](#repeated-values-are-skipped).
5. Bare endringer på klienten til spilleren som bruker avataren, kan nå andre spillere, og bare for parametere med synkroniseringsplass. Trigger-parametere synkroniseres aldri.

To komponenter omgår deler av disse reglene. CVR Animator Driver setter et Bool-felt til `true` bare ved verdier over `0.5`. Et Trigger-felt utløser parameteren direkte i `Animator` hver gang verdien endres til noe over `0.5`, uten kontrollene ovenfor. Med Sub Animator som utgang skriver en Parameter Stream direkte til sin `Animator`. Int-verdier mister desimaldelen uten avrunding, Bool blir `true` ved `0.5` eller høyere, Trigger-parametere endres aldri, og komponenten hopper over parametere som styres av animasjonskurver. På avatarkopiene hos andre spillere skriver CVR Animator Driver direkte til deres `Animator`. Float- og Int-felt hopper bare over kurvestyrte parametere, mens Bool- og Trigger-felter ikke hopper over noen. Der kan altså et driverfelt også endre en kjerneparameter som `Grounded` eller en kurvestyrt boolsk verdi.

## Gjentatte parameterverdier [#repeated-values-are-skipped]

Spillet husker den sist skrevne verdien for hver parameter av typen float, int og bool. Hvis samme verdi skrives på nytt, hopper spillet over den uten å sjekke den faktiske verdien i `Animator`. Spillet sender heller ikke verdien til andre spillere eller via OSC. Trigger-parametere er unntatt og utløses ved hver skriving.

Dette får bare betydning når noe endrer `Animator` utenom spillets vanlige parameterhåndtering, for eksempel når et Lua-skript kaller settermetodene i Unitys `Animator` direkte. Hvis du deretter prøver å sette den forrige verdien på nytt via en av mekanismene på denne siden, skjer ingenting før du skriver en annen verdi. Unngå å blande disse to måtene å skrive til samme parameter på. Spillet glemmer verdiene det har lagret, hver gang det setter sammen kontrolleren på nytt. Det skjer når en sete- eller dødsanimasjon settes inn i en [overstyringsplass](/avatars/override-slots-and-layers/), når en skjult avatar fra en annen spiller vises igjen, og når klienten til en spiller som ser avataren, fjerner eller gjenoppretter humanoidriggen på avataren (Dehumanize Remote Avatars). Før 2026.4.0 nådde alle skrivinger frem til `Animator`.

## Verdier i menyene [#what-the-menus-show]

Kontrollene under Advanced Settings i Quick Menu og Main Menu følger endringer fra menyene selv, OSC, utløseren, parameterstrømmer med Avatar Animator som utgang, tilstandsatferden Animator Driver og Lua. CVR Animator Driver endrer parameteren uten å varsle menyene, så en menyoppføring for en parameter som driveren også skriver til, kan vise en gammel verdi.

Siden for avatarinnstillinger i Main Menu har en av/på-bryter for Auto Apply Changes ved siden av knappen Apply Changes (innstillingen `AvatarSettingsAutoApply`, på som standard). Når bryteren er av, vises endringer på denne siden bare på avataren i forhåndsvisningen frem til spilleren trykker på Apply Changes. Først da når endringene den faktiske avataren og andre spillere.

## WASM-skript [#wasm-scripts]

I gjeldende skriptbuild (public-scripting, build 27800895) kan et WASM-skript ikke skrive til avatarparametere. I et avatarskript kaster alle settermetodene i `Animator` (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) et unntak, fordi spillet verken gir avatarskript en eierkontekst eller eget innhold. I spilloggen heter feilen `WasmAccessDeniedException`, men skriptet mottar et unntak av typen `WasmScripting.WasmRemoteException` med feilmeldingen fra spillet, for eksempel `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`. Fang derfor unntaket som `Exception` (se [Unntak i skriptet](/wasm/errors-and-debugging#exceptions-in-your-script)). Verdensskript og propskript kan bare kalle disse settermetodene på Animator-komponenter i sin egen verden eller prop, og kan derfor heller ikke endre parametere på noen spilleres avatarer. Bruk en oppføring under Advanced Settings eller Lua, som også bare kjører på skriptbuilden. Verdensskript og propskript kan lese parameterne, se [Animator-parametere](/avatars/animator-parameters/#scripting-view).

## Testing [#testing]

Slå på Settings > Implementation > OSC > Enable Verbose Logging for å se hvilke endringer som når frem. Spillet logger da alle avatarparametere det sender via OSC. Det sender bare en parameter når en skriving faktisk har endret verdien, så en skriving som hoppes over eller ignoreres, gir ingen logglinje (se [OSC](/avatars/osc/)). Gå inn i samme instans med en annen klient eller be en venn om hjelp for å se hva andre spillere ser. Bruk den opplastede avataren, for en Build & Test-avatar sender ingen parameterverdier og vises som Incompatible hos andre spillere. Kopien av avataren din hos den andre spilleren viser akkurat de synkroniserte verdiene, uten de endringene som bare gjelder lokalt.
