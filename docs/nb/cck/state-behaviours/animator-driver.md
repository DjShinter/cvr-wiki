---
title: "Animator Driver (tilstandsatferd)"
description: "Tilstandsatferd som setter, kopierer, trekker eller beregner Animator-parametere ved inngang til eller utgang fra en Animator-tilstand."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Animator Driver kjører én liste med parameteroppgaver når Animator går inn i tilstanden, og en annen når den går ut. Hver oppgave skriver én parameter med en konstant, en annen parameter, et tilfeldig tall eller en enkel beregning. Bruk den til tellere, tilfeldige hvileanimasjoner, menylogikk og andre oppgaver som skal kjøre én gang per tilstandsendring.

Animator Driver ligger på en Animator-tilstand. Komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver) ligger på et GameObject og kopierer animerte flyttallsverdier til andre Animator-komponenter for hvert bilde.

## Felt [#fields]

| Navn | Type | Standardverdi | Beskrivelse |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | tom | Kjører oppgavene i listerekkefølge i `OnStateEnter`. Vises som On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | tom | Kjører oppgavene i listerekkefølge i `OnStateExit`. Vises som On Exit Tasks. |
| `localOnly` | `bool` | `false` | Hopper over oppgavene på andre spilleres avatarkopier og på propper du ikke har satt ut. Se [Synkroniseringsregler](#sync-rules). |

Inspector viser hver oppgave som en formel, for eksempel `Counter = Counter + 1`. Menyen har valg for å flytte én eller alle oppgaver mellom listene for inngang og utgang. Du kan ikke redigere driveren i Play Mode.

## Oppgavefelt [#task-fields]

Hver oppføring er en `ABI.CCK.Components.AnimatorDriverTask`.

| Navn | Type | Standardverdi | Beskrivelse |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Typen til parameteren oppgaven skriver til. Velg mellom `None`, `Float`, `Int`, `Bool` og `Trigger`. Editoren henter typen fra kontrolleren når du velger parameteren. |
| `targetName` | `string` | tom | Navnet på parameteren oppgaven skriver til. |
| `op` | `Operator` | `Set` | Operasjonen, som beskrevet i tabellen nedenfor. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Kilden til hver operand. Velg `Static`, `Parameter` eller `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Konstanten for `Static` eller minimumsverdien for `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Maksimumsverdien for `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Typen til kildeparameteren for `Parameter`. |
| `aName`, `bName`, `cName` | `string` | tom | Navnet på kildeparameteren for `Parameter`. |

En `Random`-operand bruker flyttallsvarianten av `Random.Range(min, max)`. En `Parameter`-operand leser Bool som `1` eller `0`, Int med `GetInteger` og Float med `GetFloat`. Kildetypene Trigger og `None` gir `0`.

## Operatorer [#operators]

Driveren leser alltid operand A. Den leser B for alle operatorer unntatt `Set`, `IPart` og `FPart`, og C bare for `Conditional`. Resultatet er et flyttall fram til driveren skriver det.

| Operator | Resultat |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (rest ved flyttallsdivisjon i C#, med fortegnet til A) |
| `Power` | A opphøyd i B |
| `Log` | Logaritmen til A med B som grunntall |
| `Equal`, `NotEqual` | `1` eller `0`, med sammenligning via `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` eller `0` |
| `IPart` | A avrundet ned til nærmeste heltall |
| `FPart` | A minus A avrundet ned til nærmeste heltall |
| `LogicalAnd`, `LogicalOr` | `1` eller `0`. Verdier fra og med `0.5` regnes som sanne. |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A og B trunkert til `int` og deretter kombinert |
| `LeftShift`, `RightShift` | A trunkert til `int` og forskjøvet B biter |
| `RotateLeft`, `RotateRight` | A trunkert til `int` og rotert B biter modulo 32 |
| `Conditional` | B hvis A er minst `0.5`, ellers C |

I spillbuilden heter to av operatorene `LessThen` og `MoreThen`. Spillet lagrer operatorene som tall, så stavemåten påvirker ikke kontrolleren.

Ved skriving blir et Bool-mål sant fra og med `0.5`, mens driveren avrunder for et Int-mål med `Mathf.RoundToInt`. Et Trigger-mål utløses fra og med `0.5`. Lavere verdier utløser det ikke.

## Inngang og utgang [#enter-and-exit]

Driveren kjører alle inngangsoppgavene i rekkefølge når Animator går inn i tilstanden, og kjører deretter ingen oppgaver før Animator går ut og utgangsoppgavene kjører i rekkefølge. Oppgavene leser parameterne når de kjører, så en senere oppgave i samme liste får verdien en tidligere oppgave skrev, så lenge den skrev direkte til Animator. I Play Mode i Unity skriver driveren i CCK direkte til Animator uten synkroniseringsregler.

## Synkroniseringsregler [#sync-rules]

Første gang tilstandsatferden kjører, finner den ut hvilken type Animator den ligger på (se [Atferd for Animator-tilstander](/cck/state-behaviours/)). Typen avgjør om oppgavene kjører og hvordan driveren skriver resultatet.

| Animator | Kjøretidspunkt | Skriving |
| --- | --- | --- |
| Hovedanimatoren på din egen avatar | Alltid | `PlayerSetup.ChangeAnimatorParam`, samme metode som menyen bruker. Synkroniserte parametere når de andre spillerne som vanlig, og metoden ignorerer skrivebeskyttede parametere. |
| Hovedanimatoren på en annen spillers avatar | Bare når Local Only er av | Driveren bruker avatarkopiens Animator Manager. Endringen blir på klienten din. |
| Animator på en prop, på klienten til spilleren som satte den ut | Alltid | Hvis en synkronisert verdi i [CVR Spawnable](/cck/components/cvr-spawnable) bruker dette parameternavnet, setter driveren verdien og spillet synkroniserer den til de andre spillerne. Ellers skriver driveren direkte til Animator. |
| Animator på en prop, på de øvrige klientene | Bare når Local Only er av | Driveren skriver direkte til Animator. Endringen blir på den klienten. |
| Animator i verdenen og sekundære Animator-komponenter på avatarer | Alltid, uavhengig av Local Only | Driveren skriver direkte til Animator på hver klient. |

Slå på Local Only når driveren skriver til en synkronisert parameter. Eieren beregner da verdien én gang og alle andre mottar den via synkronisering, slik at klientene ikke overskriver hverandres verdier. La innstillingen være av når hver klient skal beregne verdien selv, for eksempel for en lokal `#`-parameter på en avatar. Hver klient som kjører oppgaven, trekker sine egne tilfeldige operander. Alle spillerne får derfor bare samme tilfeldige verdi hvis eieren skriver den til en synkronisert parameter.

Sekundære Animator-komponenter på avatarer regnes som øvrige Animator-komponenter. En driver på en slik komponent kjører på hver klient uavhengig av Local Only og går aldri via avatarens parametersynkronisering.

## Avatarer, propper og verdener [#avatars-props-and-worlds]

| Innhold | Virkemåte |
| --- | --- |
| Avatarer | Virker på hovedanimatoren med full synkronisering for spilleren som bruker avataren. Se [Parametersettere](/avatars/parameter-setters) for hvordan verdien når andre spillere. |
| Propper | Spilleren som satte ut proppen, styrer synkroniserte verdier via parameternavn. For andre spillere kjører driveren bare når Local Only er av, og endringene blir på deres egen klient. |
| Verdener | Kjører på hver klient. Driveren synkroniserer ingen verdier selv, så bruk verdier som allerede er like på alle klienter. |

## Relaterte emner [#related]

Du kan bruke samme type fra Lua. Se [CCK-bindinger](/lua/api/bindings-cck).
