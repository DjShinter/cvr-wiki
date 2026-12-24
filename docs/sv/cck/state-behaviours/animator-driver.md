---
title: "Animator Driver (tillståndsbeteende)"
description: "Tillståndsbeteende som anger, kopierar, slumpar eller beräknar Animator-parametrar vid inträde i eller utträde ur ett Animator-tillstånd."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "3bb7542b04a7"
---

Tillståndsbeteendet Animator Driver kör en lista med parameteruppgifter vid inträde i ett Animator-tillstånd och en annan vid utträde. Varje uppgift skriver en parameter utifrån en konstant, en annan parameter, ett slumptal eller en enkel beräkning. Det passar exempelvis för räknare, slumpade tomgångsanimationer och menylogik som ska köras en gång per tillståndsbyte.

Tillståndsbeteendet hör till ett Animator-tillstånd. Komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver) sitter på ett GameObject och kopierar animerade flyttalsvärden till andra Animator-komponenter varje bildruta.

## Fält [#fields]

| Namn | Typ | Standardvärde | Beskrivning |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | tom | Uppgifter som körs i listordning i `OnStateEnter`. Visas som On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | tom | Uppgifter som körs i listordning i `OnStateExit`. Visas som On Exit Tasks. |
| `localOnly` | `bool` | `false` | Hoppar över uppgifterna på andra spelares avatarkopior och på props som någon annan har spawnat. Se [synkroniseringsregler](#sync-rules). |

Inspector visar varje uppgift som en formel, exempelvis `Counter = Counter + 1`. Menyalternativen kan flytta en enskild uppgift eller alla uppgifter mellan listorna för inträde och utträde. Beteendet kan inte redigeras i uppspelningsläget.

## Uppgiftsfält [#task-fields]

Varje post är en `ABI.CCK.Components.AnimatorDriverTask`.

| Namn | Typ | Standardvärde | Beskrivning |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Typen för parametern som skrivs. Möjliga värden är `None`, `Float`, `Int`, `Bool` och `Trigger`. Redigeraren hämtar typen från kontrollern när parametern väljs. |
| `targetName` | `string` | tom | Namnet på parametern som skrivs. |
| `op` | `Operator` | `Set` | Operation enligt tabellen nedan. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Källa för respektive operand. Möjliga värden är `Static`, `Parameter` och `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Konstant för `Static` eller minimivärde för `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Maximivärde för `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Källparameterns typ för `Parameter`. |
| `aName`, `bName`, `cName` | `string` | tom | Källparameterns namn för `Parameter`. |

En operand av typen `Random` beräknas med `Random.Range(min, max)` över flyttal. En operand av typen `Parameter` läser Bool som `1` eller `0`, Int med `GetInteger` och Float med `GetFloat`. Källor av typen Trigger eller `None` ger `0`.

## Operatorer [#operators]

Operand A läses alltid. B läses för alla operatorer utom `Set`, `IPart` och `FPart`, medan C bara läses för `Conditional`. Resultatet är ett flyttal fram till skrivningen.

| Operator | Resultat |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (rest vid flyttalsdivision i C#, med samma tecken som A) |
| `Power` | A upphöjt till B |
| `Log` | Logaritmen av A med basen B |
| `Equal`, `NotEqual` | `1` eller `0`, efter jämförelse med `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` eller `0` |
| `IPart` | A avrundat nedåt till närmaste heltal |
| `FPart` | A minus A avrundat nedåt till närmaste heltal |
| `LogicalAnd`, `LogicalOr` | `1` eller `0`, där värden från `0.5` räknas som sanna |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A och B trunkeras till `int` och kombineras sedan |
| `LeftShift`, `RightShift` | A trunkeras till `int` och skiftas B steg |
| `RotateLeft`, `RotateRight` | A trunkeras till `int` och roteras med B modulo 32 steg |
| `Conditional` | B om A är minst `0.5`, annars C |

I spelbuilden stavas två av operatorerna `LessThen` och `MoreThen`. Operatorerna lagras som tal, så stavningen påverkar inte kontrollern.

Vid skrivning blir ett Bool-mål sant från `0.5`, medan ett Int-mål avrundas med `Mathf.RoundToInt`. Ett Trigger-mål utlöses från `0.5`. Lägre värden utlöser det inte.

## Inträde och utträde [#enter-and-exit]

Alla inträdesuppgifter körs i ordning när tillståndet nås. Inga fler uppgifter körs förrän tillståndet lämnas, då utträdesuppgifterna körs i ordning. Parametrar läses när respektive uppgift körs, så en senare uppgift i listan kan läsa vad en tidigare uppgift skrev om skrivningen gick direkt till Animator. I Unitys uppspelningsläge skriver CCK direkt till Animator utan synkroniseringsregler.

## Synkroniseringsregler [#sync-rules]

Första gången beteendet körs avgör det vilken sorts Animator-komponent det finns på. Det avgör om uppgifterna körs och hur resultatet skrivs. Se [tillståndsbeteenden](/cck/state-behaviours/).

| Animator | Körs när | Skrivmetod |
| --- | --- | --- |
| Huvudkomponenten Animator på den egna avataren | Alltid | `PlayerSetup.ChangeAnimatorParam`, samma väg som menyn använder. Synkroniserade parametrar skickas till andra spelare som vanligt och skrivskyddade parametrar ignoreras. |
| Huvudkomponenten Animator på en annan spelares avatar | Bara när Local Only är av | Avatarkopians Animator-hanterare. Skrivningen gäller bara på den lokala klienten. |
| Animator på en prop, hos spelaren som spawnade den | Alltid | Om ett synkvärde i [CVR Spawnable](/cck/components/cvr-spawnable) använder samma parameternamn skrivs värdet dit och synkroniseras till övriga spelare. Annars skrivs värdet direkt till Animator. |
| Animator på en prop, hos övriga spelare | Bara när Local Only är av | Direkt till Animator. Skrivningen gäller bara på den klienten. |
| Animator i världar och underordnade Animator-komponenter på avatarer | Alltid, Local Only ignoreras | Direkt till Animator på varje klient. |

Local Only bör vara på när beteendet skriver en synkroniserad parameter. Då räknar ägarens klient ut värdet en gång och övriga klienter tar emot det via synkroniseringen, så att skrivningar från andra klienter inte konkurrerar. Alternativet kan vara av när varje klient ska räkna ut sitt eget värde, exempelvis för en lokal parameter med `#` på en avatar. Slumpoperander beräknas separat på varje klient som kör uppgiften. Ett slumpvärde blir därför lika för alla bara när ägarens klient skriver det till en synkroniserad parameter.

Underordnade Animator-komponenter på avatarer räknas till kategorin Övriga. Ett tillståndsbeteende på en sådan komponent körs på varje klient oavsett Local Only och använder aldrig avatarens parametersynkronisering.

## Avatarer, props och världar [#avatars-props-and-worlds]

| Innehåll | Stöd |
| --- | --- |
| Avatarer | Fungerar på huvudkomponenten Animator med full synkronisering för bäraren. Se [skrivning till parametrar](/avatars/parameter-setters) för hur skrivningen når andra spelare. |
| Props | Spelaren som spawnade propen styr synkvärdena via parameternamnen. Övriga spelare kör beteendet bara med Local Only av, och deras skrivningar stannar på respektive klient. |
| Världar | Körs på varje klient. Eftersom beteendet inte synkroniserar något på egen hand bör det använda värden som redan är lika på alla klienter. |

## Vidare läsning [#related]

Samma typ går att nå från Lua. Se [CCK-bindningar](/lua/api/bindings-cck).
