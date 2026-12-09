---
title: "Animator Driver som tilstandsadfærd"
description: "Tilstandsadfærd, der sætter, kopierer, beregner eller genererer tilfældige værdier for Animator-parametre ved indgang i eller udgang fra en Animator-tilstand."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Animator Driver som tilstandsadfærd kører én liste med parameteropgaver ved indgang i sin Animator-tilstand og en anden ved udgang. Hver opgave skriver én parameter ud fra en konstant, en anden parameter, et tilfældigt tal eller en beregning. Brug den til tællere, tilfældige hvileanimationer, menulogik og andre handlinger, der skal udføres én gang pr. tilstandsskift.

Komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver) sidder derimod på et GameObject og kopierer animerede float-værdier til andre Animator-komponenter for hvert billede. Denne tilstandsadfærd sidder på en Animator-tilstand.

## Felter [#fields]

| Navn | Type | Standard | Beskrivelse |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | Tom | Opgaverne kører i listerækkefølge i `OnStateEnter`. Inspector viser listen som On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | Tom | Opgaverne kører i listerækkefølge i `OnStateExit`. Inspector viser listen som On Exit Tasks. |
| `localOnly` | `bool` | `false` | Springer opgaverne over på andre klienters kopier af avataren og på props, som en anden spiller spawnede. Se [Regler for synkronisering](#sync-rules). |

Inspector viser hver opgave som en formel, f.eks. `Counter = Counter + 1`, og har menupunkter til at flytte én eller alle opgaver mellem listerne for indgang og udgang. Editoren tillader ikke ændringer af driveren i afspilningstilstand.

## Opgavefelter [#task-fields]

Hver post er en `ABI.CCK.Components.AnimatorDriverTask`.

| Navn | Type | Standard | Beskrivelse |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Typen på den parameter, opgaven skriver til. Mulighederne er `None`, `Float`, `Int`, `Bool` og `Trigger`. Editoren henter typen fra controlleren, når du vælger parameteren. |
| `targetName` | `string` | Tom | Navnet på den parameter, opgaven skriver til. |
| `op` | `Operator` | `Set` | Operationen fra tabellen nedenfor. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Kilden for hver operand. Mulighederne er `Static`, `Parameter` og `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Konstanten for `Static` eller minimum for `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Maksimum for `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Kildeparameterens type for `Parameter`. |
| `aName`, `bName`, `cName` | `string` | Tom | Kildeparameterens navn for `Parameter`. |

Driveren beregner en `Random`-operand med `Random.Range(min, max)` for float-værdier. For en `Parameter`-operand læser den en Bool som `1` eller `0`, en Int med `GetInteger` og en Float med `GetFloat`. En Trigger eller en kilde af typen `None` giver `0`.

## Operatorer [#operators]

Driveren læser altid operand A. Den læser B for alle operatorer undtagen `Set`, `IPart` og `FPart` og læser kun C for `Conditional`. Hvert resultat er en float, indtil driveren skriver det.

| Operator | Resultat |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (C#-rest for float, med fortegnet fra A) |
| `Power` | A opløftet til potensen B |
| `Log` | Logaritmen af A med grundtallet B |
| `Equal`, `NotEqual` | `1` eller `0`, sammenlignet med `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` eller `0` |
| `IPart` | A rundet ned til nærmeste heltal |
| `FPart` | A minus A rundet ned til nærmeste heltal |
| `LogicalAnd`, `LogicalOr` | `1` eller `0`, hvor værdier på `0.5` eller højere tæller som sande |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A og B forkortet til `int` og derefter kombineret |
| `LeftShift`, `RightShift` | A forkortet til `int` og forskudt med B |
| `RotateLeft`, `RotateRight` | A forkortet til `int` og roteret med B modulo 32 |
| `Conditional` | B, hvis A er `0.5` eller højere, ellers C |

Spilbuildet staver to af operatorerne `LessThen` og `MoreThen`. Spillet gemmer dem som tal, så stavemåden påvirker ikke controlleren.

Når driveren skriver resultatet, bliver et Bool-mål sandt ved `0.5` eller højere. Driveren afrunder et Int-mål med `Mathf.RoundToInt` og udløser kun et Trigger-mål ved `0.5` eller højere.

## Indgang og udgang [#enter-and-exit]

Driveren kører alle indgangsopgaver i rækkefølge, når Animator går ind i tilstanden, og venter derefter til udgangen, hvor den kører alle udgangsopgaver i rækkefølge. Opgaverne læser parametrene, når de kører, så en senere opgave kan læse en værdi fra en tidligere opgave på samme liste, hvis driveren skrev direkte til Animator. I Unitys afspilningstilstand skriver driveren i CCK direkte til Animator uden synkroniseringsregler.

## Regler for synkronisering [#sync-rules]

Første gang adfærden udløses, afgør den, hvilken type Animator den sidder på. Typen afgør, om opgaverne kører, og hvordan driveren skriver resultatet. Se [Tilstandsadfærd](/cck/state-behaviours/).

| Animator | Kørsel | Skrivning |
| --- | --- | --- |
| Hoved-Animator på din egen avatar | Altid | `PlayerSetup.ChangeAnimatorParam`, som også menuen bruger. Spillet sender synkroniserede parametre til andre spillere som normalt og ignorerer skrivebeskyttede parametre. |
| Hoved-Animator på en anden spillers avatar | Kun når Local Only er slået fra | Via Animator-administratoren på kopien. Skrivningen gælder kun på din klient. |
| Animator på en prop, på klienten der spawnede den | Altid | Hvis en synkroniseringsværdi på [CVR Spawnable](/cck/components/cvr-spawnable) bruger parameternavnet, sætter og synkroniserer driveren værdien. Ellers skriver den direkte til Animator. |
| Animator på en prop, på andre klienter | Kun når Local Only er slået fra | Direkte til Animator. Skrivningen gælder kun på den pågældende klient. |
| Animator i en verden eller underordnet Animator på en avatar | Altid, uanset Local Only | Direkte til Animator på hver klient. |

Slå Local Only til, når driveren skriver en synkroniseret parameter. Ejerens klient beregner værdien én gang, og de øvrige klienter modtager den gennem synkronisering uden selv at skrive konkurrerende værdier. Lad indstillingen være slået fra, når hver klient skal beregne sin egen værdi, f.eks. for en lokal `#`-parameter på en avatar. Hver klient, der kører opgaven, trækker tilfældige værdier separat, så spillerne kun får samme tilfældige værdi, hvis ejeren skriver den til en synkroniseret parameter.

Underordnede Animator-komponenter på avatarer tæller som øvrige Animator-komponenter. Driveren kører på dem på alle klienter uanset Local Only og bruger aldrig avatarens parametersynkronisering.

## Avatarer, props og verdener [#avatars-props-and-worlds]

| Indhold | Bemærkninger |
| --- | --- |
| Avatarer | Virker på hoved-Animator med fuld synkronisering for bæreren. Se [Ændring af avatarparametre](/avatars/parameter-setters) for overførsel til andre spillere. |
| Props | Spilleren, der spawnede proppen, styrer synkroniseringsværdier efter parameternavn. Andre klienter kører kun adfærden med Local Only slået fra, og deres skrivninger gælder kun lokalt. |
| Verdener | Driveren kører på alle klienter og synkroniserer ikke selv noget. Brug værdier, der allerede er ens på alle klienter. |

## Relaterede sider [#related]

Lua kan også tilgå typen. Se [CCK-bindinger](/lua/api/bindings-cck).
