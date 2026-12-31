---
title: "Animator Driver som tilstandsadfærd"
description: "Tilstandsadfærd, der sætter, kopierer eller beregner Animator-parametre, også med tilfældige værdier, når Animator går ind i eller forlader en tilstand."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

Animator Driver som tilstandsadfærd udfører en liste med parameteropgaver, når Animator går ind i tilstanden, og en anden liste, når Animator forlader den. Hver opgave skriver til én parameter ud fra en konstant, en anden parameter, et tilfældigt tal eller en simpel beregning. Brug den til tællere, tilfældige hvileanimationer, menulogik og andre handlinger, der skal udføres én gang ved et tilstandsskift.

Den skal skelnes fra komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver), som sidder på et GameObject og for hvert billede kopierer animerede float-værdier fra sine pladser til andre Animator-komponenter. Tilstandsadfærden sidder på selve Animator-tilstanden.

## Felter [#fields]

| Navn | Type | Standard | Beskrivelse |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | tom | Opgaverne udføres i listerækkefølge, når Animator går ind i tilstanden. Vises som On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | tom | Opgaverne udføres i listerækkefølge, når Animator forlader tilstanden. Vises som On Exit Tasks. |
| `localOnly` | `bool` | `false` | Springer opgaverne over på andre spilleres kopier af en avatar og på props, som du ikke selv har spawnet. Se [Regler for synkronisering](#sync-rules). |

I Inspector vises hver opgave som en formel, f.eks. `Counter = Counter + 1`. Menupunkterne gør det muligt at flytte en enkelt opgave eller alle opgaver mellem listerne for indgang og udgang. Driveren kan ikke redigeres i afspilningstilstand.

## Opgavefelter [#task-fields]

Hver post på de to lister har følgende felter.

| Navn | Type | Standard | Beskrivelse |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Typen på den parameter, der skrives til. Mulighederne er `None`, `Float`, `Int`, `Bool` og `Trigger`. Editoren udfylder feltet ud fra controlleren, når du vælger parameteren. |
| `targetName` | `string` | tom | Navnet på den parameter, der skrives til. |
| `op` | `Operator` | `Set` | Operationen, se tabellen nedenfor. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Kilden til hver operand. Mulighederne er `Static`, `Parameter` og `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Konstanten for `Static` eller minimumværdien for `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Maksimumværdien for `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Kildeparameterens type for `Parameter`. |
| `aName`, `bName`, `cName` | `string` | tom | Kildeparameterens navn for `Parameter`. |

En operand af typen `Random` beregnes med `Random.Range(min, max)` for float-værdier. Med `Parameter` som operandkilde læser driveren en Bool som `1` eller `0`, en Int med `GetInteger` og en Float med `GetFloat`. En Trigger eller en kilde af typen `None` giver `0`.

## Operatorer [#operators]

Driveren læser altid operand A. Den læser B for alle operatorer bortset fra `Set`, `IPart` og `FPart`, og C læses kun for `Conditional`. Alle resultater er float-værdier, indtil de skrives til parameteren.

| Operator | Resultat |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (rest ved division med float-værdier i C#, med samme fortegn som A) |
| `Power` | A opløftet til potensen B |
| `Log` | Logaritmen til A med grundtal B |
| `Equal`, `NotEqual` | `1` eller `0`, efter sammenligning med `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` eller `0` |
| `IPart` | A rundet ned til et heltal |
| `FPart` | A minus værdien af A rundet ned til et heltal |
| `LogicalAnd`, `LogicalOr` | `1` eller `0`, hvor værdier på mindst `0.5` regnes for sande |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A og B afkortes til `int` og kombineres derefter |
| `LeftShift`, `RightShift` | A afkortes til `int` og bitforskydes med B |
| `RotateLeft`, `RotateRight` | A afkortes til `int`, og bittene roteres med B modulo 32 |
| `Conditional` | B, hvis A er mindst `0.5`, ellers C |

I spilbuildet staves to af operatorerne `LessThen` og `MoreThen`. Operatorerne gemmes som tal, så stavemåden har ingen betydning for din controller.

Når driveren skriver resultatet, bliver en Bool-parameter sand ved en værdi på mindst `0.5`. En Int-parameter afrundes til nærmeste heltal (en værdi præcis midt imellem, f.eks. `2.5`, afrundes til det lige heltal). En Trigger udløses, hvis resultatet er mindst `0.5`. Et lavere resultat har ingen virkning på Animator-komponenter på props, i verdener eller på avatarers underordnede Animator-komponenter. På en avatars hoved-Animator (din egen eller din kopi af en anden spillers avatar) nulstiller det dog triggeren, hvis den er sat og endnu ikke brugt i en tilstandsovergang.

## Indgang og udgang [#enter-and-exit]

Driveren udfører alle indgangsopgaver i rækkefølge ved indgang i tilstanden og venter derefter, til Animator forlader tilstanden. Her udfører driveren alle udgangsopgaver i rækkefølge. Opgaverne læser parametrene på udførelsestidspunktet. En senere opgave på samme liste kan derfor læse en værdi fra en tidligere opgave, hvis den blev skrevet direkte til Animator. I Unitys afspilningstilstand skriver CCK-driveren direkte til Animator uden at anvende synkroniseringsreglerne.

## Regler for synkronisering [#sync-rules]

Første gang tilstandsadfærden udløses, afgør den, hvilken slags Animator den sidder på (se [Tilstandsadfærd](/cck/state-behaviours/)). Det afgør både, om opgaverne udføres, og hvordan resultatet skrives.

| Animator | Hvornår opgaverne udføres | Skrivning af resultatet |
| --- | --- | --- |
| Hoved-Animator på din egen avatar | Altid | På samme måde som menuen Advanced Settings skriver værdien. Synkroniserede parametre sendes som normalt til andre spillere, og skrivebeskyttede parametre ignoreres (se [Ændring af avatarparametre](/avatars/parameter-setters)). |
| Hoved-Animator på en anden spillers avatar | Kun når Local Only er slået fra | Kun på din kopi af spillerens avatar. Ændringen bliver på din klient. |
| Animator på en prop, hos spilleren, der spawnede den | Altid | Hvis en synkroniseringsværdi på [CVR Spawnable](/cck/components/cvr-spawnable) bruger det pågældende parameternavn, sættes værdien og synkroniseres til andre spillere. Ellers skrives der direkte til Animator. |
| Animator på en prop, hos øvrige spillere | Kun når Local Only er slået fra | Direkte til Animator. Ændringen bliver på den pågældende klient. |
| Animator i en verden eller underordnet Animator på en avatar | Altid, Local Only ignoreres | Direkte til Animator på hver klient. |

Slå Local Only til, når driveren skriver til en synkroniseret parameter. Ejeren beregner værdien én gang, hvorefter de andre spillere modtager den via synkronisering. Dermed undgår du modstridende værdier fra flere klienter. Lad indstillingen være slået fra, når hver klient selv skal beregne værdien, f.eks. for en lokal `#`-parameter på en avatar. Hver klient, der udfører opgaven, trækker selv de tilfældige operander. Spillerne får derfor kun samme tilfældige værdi, hvis ejeren genererer værdien og skriver den til en synkroniseret parameter.

Avatarers underordnede Animator-komponenter regnes som øvrige Animator-komponenter. På dem kører driveren på hver klient uanset Local Only og bruger aldrig avatarens parametersynkronisering.

## Avatarer, props og verdener [#avatars-props-and-worlds]

| Indhold | Bemærkninger |
| --- | --- |
| Avatarer | Virker på hoved-Animator med fuld synkronisering for spilleren, der bærer avataren. Se [Ændring af avatarparametre](/avatars/parameter-setters) for at læse, hvordan værdien når frem til andre spillere. |
| Props | Spilleren, der spawnede proppen, styrer synkroniseringsværdier ud fra parameternavnet. Andre spillere kører kun opgaverne med Local Only slået fra, og ændringerne bliver på deres egne klienter. |
| Verdener | Driveren kører på alle klienter. Den synkroniserer ikke selv værdier, så den skal bruge værdier, som allerede er ens på alle klienter. |

## Relaterede sider [#related]

Typen er også tilgængelig fra Lua, se [CCK-bindinger](/lua/api/bindings-cck).
