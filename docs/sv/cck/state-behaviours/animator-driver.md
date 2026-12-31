---
title: "Animator Driver (tillståndsbeteende)"
description: "Tillståndsbeteende som anger, kopierar, slumpar fram eller beräknar Animator-parametrar när ett tillstånd nås eller lämnas."
tags: [cck, animator, state-behaviours, parameters]
source: "ABI.CCK.Components.AnimatorDriver (Assembly-CSharp.dll)"
sourceHash: "14a0dc2a71a2"
---

Tillståndsbeteendet Animator Driver har två listor med parameteruppgifter. Den ena körs när Animator går in i ett tillstånd och den andra när tillståndet lämnas. Varje uppgift skriver ett parametervärde från en konstant, en annan parameter, ett slumptal eller en enkel beräkning. Det lämpar sig för räknare, slumpmässiga tomgångsanimationer, menylogik och andra åtgärder som ska ske en gång per tillståndsbyte.

Tillståndsbeteendet läggs till på ett Animator-tillstånd. Den separata komponenten [CVR Animator Driver](/cck/components/cvr-animator-driver) sitter på ett GameObject och kopierar i varje bildruta animerade flyttalsvärden till andra Animator-komponenter.

## Fält [#fields]

| Namn | Typ | Standardvärde | Beskrivning |
| --- | --- | --- | --- |
| `EnterTasks` | `List<AnimatorDriverTask>` | tom | Uppgifterna körs i listans ordning när tillståndet nås. Visas som On Enter Tasks. |
| `ExitTasks` | `List<AnimatorDriverTask>` | tom | Uppgifterna körs i listans ordning när tillståndet lämnas. Visas som On Exit Tasks. |
| `localOnly` | `bool` | `false` | Uppgifterna hoppas över på andra klienters kopior av en avatar och på props som en annan spelare har spawnat. Se [synkroniseringsregler](#sync-rules). |

I Inspector visas varje uppgift som en formel, exempelvis `Counter = Counter + 1`. Det finns menyalternativ för att flytta en uppgift eller alla uppgifter mellan inträdes- och utträdeslistorna. Tillståndsbeteendet går inte att redigera i Play Mode.

## Uppgiftsfält [#task-fields]

Varje post i de båda listorna har följande fält.

| Namn | Typ | Standardvärde | Beskrivning |
| --- | --- | --- | --- |
| `targetType` | `ParameterType` | `None` | Typen på parametern som ska skrivas: `None`, `Float`, `Int`, `Bool` eller `Trigger`. När parametern väljs hämtar redigeraren typen från kontrollern. |
| `targetName` | `string` | tom | Namn på parametern som ska skrivas. |
| `op` | `Operator` | `Set` | Operation enligt tabellen nedan. |
| `aType`, `bType`, `cType` | `SourceType` | `Static` | Källa för respektive operand: `Static`, `Parameter` eller `Random`. |
| `aValue`, `bValue`, `cValue` | `float` | `0` | Konstanten för `Static` eller det lägsta värdet för `Random`. |
| `aMax`, `bMax`, `cMax` | `float` | `1` | Det högsta värdet för `Random`. |
| `aParamType`, `bParamType`, `cParamType` | `ParameterType` | `None` | Typ på källparametern för `Parameter`. |
| `aName`, `bName`, `cName` | `string` | tom | Namn på källparametern för `Parameter`. |

En `Random`-operand är ett flyttal som slumpas fram med `Random.Range(min, max)`. En `Parameter`-operand läser Bool som `1` eller `0`, Int med `GetInteger` och Float med `GetFloat`. Källor av typen Trigger eller `None` ger `0`.

## Operatorer [#operators]

Operand A läses alltid. B läses för alla operatorer utom `Set`, `IPart` och `FPart`, och C läses bara för `Conditional`. Alla resultat behandlas som flyttal fram till skrivningen.

| Operator | Resultat |
| --- | --- |
| `Set` | A |
| `Addition`, `Subtraction`, `Multiplication`, `Division` | `A + B`, `A - B`, `A * B`, `A / B` |
| `Modulo` | A % B (rest vid flyttalsdivision i C#, med samma tecken som A) |
| `Power` | A upphöjt till B |
| `Log` | Logaritmen av A med basen B |
| `Equal`, `NotEqual` | `1` eller `0` efter jämförelse med `Mathf.Approximately` |
| `LessThan`, `LessEqual`, `MoreThan`, `MoreEqual` | `1` eller `0` |
| `IPart` | A avrundat nedåt till heltal |
| `FPart` | A minus värdet av A avrundat nedåt |
| `LogicalAnd`, `LogicalOr` | `1` eller `0`, där värden från `0.5` räknas som sanna |
| `BitwiseAnd`, `BitwiseOr`, `BitwiseXor` | A och B trunkeras till `int` och kombineras sedan |
| `LeftShift`, `RightShift` | A trunkeras till `int` och bitskiftas B steg |
| `RotateLeft`, `RotateRight` | A trunkeras till `int` och bitroteras B modulo 32 steg |
| `Conditional` | B om A är minst `0.5`, annars C |

I spelbuilden heter två av operatorerna `LessThen` och `MoreThen`. Eftersom operatorerna lagras som tal påverkar stavningen inte kontrollern.

När resultatet skrivs blir en Bool-parameter sann vid `0.5` eller högre. En Int-parameter avrundas till närmaste heltal (värden precis mitt emellan, exempelvis `2.5`, avrundas till det jämna heltalet). En Trigger-parameter utlöses om resultatet är minst `0.5`. Lägre värden har ingen effekt på Animator-komponenter i props och världar eller på avatarers underordnade Animator-komponenter. I avatarens huvudkomponent Animator (på den egna avataren eller på den lokala kopian av någon annans) återställs däremot utlösarparametern. Det nollställer en utlösare som har aktiverats men ännu inte använts av en övergång.

## Inträde och utträde [#enter-and-exit]

Vid inträde i tillståndet körs först alla inträdesuppgifter i ordning. Därefter sker ingenting förrän tillståndet lämnas och alla utträdesuppgifter körs i ordning. Parametrarna läses när respektive uppgift körs. En senare uppgift i samma lista kan därför läsa ett värde som en tidigare uppgift har skrivit, förutsatt att värdet skrevs direkt till Animator. När CCK körs i Unitys Play Mode sker skrivningen direkt till Animator utan några synkroniseringsregler.

## Synkroniseringsregler [#sync-rules]

Första gången beteendet aktiveras identifieras vilken typ av Animator-komponent det sitter på (se [tillståndsbeteenden](/cck/state-behaviours/)). Typen avgör både om uppgifterna körs och hur resultatet skrivs.

| Animator | Villkor för körning | Skrivning |
| --- | --- | --- |
| Den egna avatarens huvudkomponent Animator | Alltid | På samma sätt som menyn Advanced Settings skriver värdet. Synkroniserade parametrar skickas till övriga spelare som vanligt och skrivskyddade parametrar ignoreras (se [skrivning till parametrar](/avatars/parameter-setters)). |
| En annan spelares huvudkomponent Animator på avataren | Endast med Local Only av | Bara den lokala kopian av spelarens avatar påverkas. Skrivningen stannar på den egna klienten. |
| Animator på en prop, på klienten som spawnade den | Alltid | Om ett synkvärde i [CVR Spawnable](/cck/components/cvr-spawnable) använder det aktuella parameternamnet anges och synkroniseras synkvärdet till övriga spelare. Annars skrivs värdet direkt till Animator. |
| Animator på en prop, på övriga klienter | Endast med Local Only av | Direkt till Animator. Skrivningen stannar på respektive klient. |
| Animator i världar och underordnade Animator-komponenter på avatarer | Alltid, Local Only ignoreras | Direkt till Animator på varje klient. |

Aktivera Local Only när beteendet skriver en synkroniserad parameter. Ägaren beräknar då värdet en gång och alla andra tar emot det via synkronisering, så att klienternas skrivningar inte konkurrerar. Låt alternativet vara av om varje klient ska beräkna värdet själv, exempelvis för en lokal parameter med `#` på en avatar. Slumpvärden tas fram separat på varje klient som kör uppgiften. Samma slumpvärde kan därför bara visas hos alla spelare om ägaren skriver det till en synkroniserad parameter.

Underordnade Animator-komponenter på avatarer räknas som övriga Animator-komponenter. Ett beteende på en sådan komponent körs på varje klient oavsett Local Only och använder aldrig avatarens parametersynkronisering.

## Avatarer, props och världar [#avatars-props-and-worlds]

| Innehåll | Kommentar |
| --- | --- |
| Avatarer | Fungerar på huvudkomponenten Animator med full synkronisering för den som bär avataren. Se [skrivning till parametrar](/avatars/parameter-setters) för hur skrivningen når övriga spelare. |
| Props | Spelaren som spawnade propen styr synkvärden via parameternamn. Övriga spelare kör bara beteendet om Local Only är av och deras skrivningar stannar på den egna klienten. |
| Världar | Körs på varje klient. Eftersom beteendet självt inte synkroniserar något bör det styras av värden som redan är lika på alla klienter. |

## Vidare läsning [#related]

Samma typ är tillgänglig från Lua, se [CCK-bindningar](/lua/api/bindings-cck).
