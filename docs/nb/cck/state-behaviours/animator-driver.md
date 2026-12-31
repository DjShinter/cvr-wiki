---
title: "Animator Driver (tilstandsatferd)"
description: "Tilstandsatferd som setter, kopierer, trekker tilfeldige verdier for eller beregner Animator-parametere når Animator går inn i eller ut av en tilstand."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

Tilstandsatferden Animator Driver utfører en liste med parameteroppgaver når Animator går inn i tilstanden, og en annen når Animator går ut av den. Hver oppgave setter én parameter til en konstant, en annen parameters verdi, et tilfeldig tall eller resultatet av en enkel beregning. Bruk den til tellere, tilfeldige hvileanimasjoner, menylogikk og andre oppgaver som skal utføres én gang per tilstandsendring.

Animator Driver er knyttet til en Animator-tilstand, mens den separate komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver) sitter på et GameObject og kopierer animerte flyttallsverdier til andre Animator-komponenter for hvert bilde.

## Felt [#fields]

| Navn | Type | Standardverdi | Beskrivelse |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | tom | Oppgavene utføres i listerekkefølge når Animator går inn i tilstanden. Vises som On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | tom | Oppgavene utføres i listerekkefølge når Animator går ut av tilstanden. Vises som On Exit Tasks. |
| `localOnly` | `bool` | `false` | Hopper over oppgavene på avatarkopier på andre klienter og på propper du ikke har satt ut. Se [Synkroniseringsregler](#sync-rules). |

Inspector viser hver oppgave som en formel, for eksempel `Counter = Counter + 1`, og har menyvalg for å flytte én oppgave eller alle oppgavene mellom listen for inngang og listen for utgang. Driveren kan ikke redigeres i Play Mode.

## Oppgavefelt [#task-fields]

Hver oppføring i de to listene har følgende felt.

| Navn | Type | Standardverdi | Beskrivelse |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Typen til parameteren som skal settes: `None`, `Float`, `Int`, `Bool` eller `Trigger`. Editoren henter typen fra kontrolleren når du velger parameteren. |
| `targetName` | `string` | tom | Navnet på parameteren som skal settes. |
| `op` | `Operator` | `Set` | Operasjonen, se tabellen nedenfor. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Kilden til hver operand: `Static`, `Parameter` eller `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Konstanten for `Static` eller minsteverdien for `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Størsteverdien for `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Typen til kildeparameteren for `Parameter`. |
| `aName`, `bName`, `cName` | `string` | tom | Navnet på kildeparameteren for `Parameter`. |

En operand av typen `Random` bruker flyttallsvarianten av `Random.Range(min, max)`. En operand av typen `Parameter` leser Bool som `1` eller `0`, Int med `GetInteger` og Float med `GetFloat`. Trigger og `None` som kilde gir `0`.

## Operatorer [#operators]

Driveren leser alltid operand A. Den leser B for alle operatorer unntatt `Set`, `IPart` og `FPart`, og leser bare C for `Conditional`. Alle resultater er flyttall fram til de skrives til parameteren.

| Operator | Resultat |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (rest ved flyttallsdivisjon i C#, beholder fortegnet til A) |
| `Power` | A opphøyd i B |
| `Log` | Logaritmen til A med grunntall B |
| `Equal`, `NotEqual` | `1` eller `0`, sammenlignet med `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` eller `0` |
| `IPart` | A avrundet ned til nærmeste heltall |
| `FPart` | A minus A avrundet ned til nærmeste heltall |
| `LogicalAnd`, `LogicalOr` | `1` eller `0`, der verdier fra og med `0.5` regnes som sanne |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A og B trunkert til `int` og deretter kombinert |
| `LeftShift`, `RightShift` | A trunkert til `int` og forskjøvet B biter |
| `RotateLeft`, `RotateRight` | A trunkert til `int` og rotert B biter modulo 32 |
| `Conditional` | B hvis A er minst `0.5`, ellers C |

To av operatorene heter `LessThen` og `MoreThen` i spillbuilden. Spillet lagrer operatorene som tall, så stavemåten har ingen betydning for kontrolleren din.

Når driveren skriver resultatet, blir en Bool-parameter sann ved `0.5` eller høyere. For en Int-parameter avrundes resultatet til nærmeste heltall (ligger det nøyaktig midt mellom to heltall, som `2.5`, velges partallet). En Trigger-parameter utløses ved `0.5` eller høyere. Et lavere resultat har ingen virkning på Animator-komponenter i verdener, på propper eller på sekundære Animator-komponenter på avatarer. På hovedanimatoren til en avatar (din egen eller din kopi av en annen spillers avatar) nullstiller driveren derimot utløseren, slik at en Trigger som er satt, men ennå ikke brukt i en overgang, blir nullstilt.

## Inngang og utgang [#enter-and-exit]

Alle inngangsoppgavene utføres i rekkefølge når Animator går inn i tilstanden. Driveren gjør deretter ingenting før Animator går ut av tilstanden og alle utgangsoppgavene utføres i rekkefølge. Oppgavene leser parametere idet de utføres, så en senere oppgave i samme liste får verdien som en tidligere oppgave skrev, forutsatt at den ble skrevet direkte til Animator. I CCK i Unitys Play Mode skriver driveren direkte til Animator uten synkroniseringsregler.

## Synkroniseringsregler [#sync-rules]

Første gang tilstandsatferden utløses, finner den ut hvilken type Animator den sitter på (se [Atferd for Animator-tilstander](/cck/state-behaviours/)). Typen avgjør både om oppgavene utføres og hvordan driveren skriver resultatet.

| Animator | Når oppgavene utføres | Hvordan driveren skriver |
| --- | --- | --- |
| Hovedanimatoren på egen avatar | Alltid | På samme måte som menyen Advanced Settings. Synkroniserte parametere sendes som vanlig til andre spillere, og skrivebeskyttede parametere ignoreres (se [Parametersettere](/avatars/parameter-setters)). |
| Hovedanimatoren på en annen spillers avatar | Bare når Local Only er av | Bare på din kopi av avataren deres. Endringen forblir på din klient. |
| Animator på en prop, på klienten til spilleren som satte den ut | Alltid | Hvis en synkronisert verdi i [CVR Spawnable](/cck/components/cvr-spawnable) bruker dette parameternavnet, setter driveren verdien, og spillet synkroniserer den til andre. Ellers skriver driveren direkte til Animator. |
| Animator på en prop, på øvrige klienter | Bare når Local Only er av | Direkte til Animator. Endringen forblir på den aktuelle klienten. |
| Animator-komponenter i verdener og sekundære Animator-komponenter på avatarer | Alltid, uavhengig av Local Only | Direkte til Animator på hver klient. |

Slå på Local Only når driveren skal skrive til en synkronisert parameter. Da beregner eieren verdien én gang, og alle andre mottar den gjennom synkronisering, slik at andre klienter ikke konkurrerer om å endre den. La innstillingen være av når hver klient skal beregne verdien selv, for eksempel for en lokal `#`-parameter på en avatar. Hver klient som utfører oppgaven, trekker tilfeldige operander separat. En tilfeldig verdi blir derfor bare lik hos alle spillerne hvis eieren skriver verdien til en synkronisert parameter.

Sekundære Animator-komponenter på avatarer regnes som øvrige Animator-komponenter. En driver på en slik komponent kjører på alle klienter uavhengig av Local Only og bruker aldri avatarens parametersynkronisering.

## Avatarer, propper og verdener [#avatars-props-and-worlds]

| Innhold | Merknader |
| --- | --- |
| Avatarer | Fungerer på hovedanimatoren med full synkronisering for spilleren som bruker avataren. Se [Parametersettere](/avatars/parameter-setters) for hvordan endringen når andre spillere. |
| Propper | Spilleren som satte ut proppen, styrer synkroniserte verdier via parameternavn. Hos andre spillere kjører driveren bare med Local Only av, og endringene forblir lokale. |
| Verdener | Kjører på alle klienter. Driveren synkroniserer ingen verdier selv, så bruk verdier som allerede er like på alle klienter. |

## Relaterte emner [#related]

Den samme typen er tilgjengelig fra Lua, se [CCK-bindinger](/lua/api/bindings-cck).
