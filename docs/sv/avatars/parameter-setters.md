---
title: "Skrivning till parametrar"
description: "Alla sätt att ändra avatarers Animator-parametrar vid körning: Advanced Settings, OSC, utlösare, parameterströmmar, Lua, WASM och vilka som synkroniseras."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "d9a181474632"
---

Avatarens Animator-parametrar kan ändras via menyn Advanced Settings, OSC-program, CCK-komponenter på avataren och skript. Om andra spelare ser ändringen beror både på hur värdet skrivs och på vilken parameter det gäller. Reglerna nedan hjälper vid felsökning av värden som bara ändras lokalt eller skrivningar som verkar sakna effekt.

## Sätt att ändra en parameter [#who-can-change-a-parameter]

| Skrivväg | Konfiguration | Andra spelare ser ändringen |
| --- | --- | --- |
| Menyn Advanced Settings i Quick Menu eller Main Menu | En post i listan Advanced Settings på [CVR Avatar](/cck/components/cvr-avatar) | Ja |
| Profiler och standardvärden i menyn | Ingen särskild konfiguration. Spelaren sparar profiler och standardvärdena hämtas från menyposterna | Ja |
| OSC `/avatar/parameters/<name>` | Ett OSC-program på datorn hos spelaren som bär avataren, se [OSC](/avatars/osc/) | Ja |
| [CVR Advanced Avatar Settings Trigger](/cck/components/cvr-advanced-avatar-settings-trigger) | Ett utlösarområde på avataren som pekare kan träda in i | Ja |
| [CVR Parameter Stream](/cck/components/cvr-parameter-stream), Output inställt på Avatar Animator | En post i en parameterström på avataren, se [Parameterströmmar](/avatars/parameter-streams/) | Ja |
| CVR Parameter Stream, Output inställt på Sub Animator | En post i en parameterström med en annan `Animator` på avataren som mål | Nej |
| [CVR Animator Driver](/cck/components/cvr-animator-driver) med avatarens egen `Animator` som mål | En drivare vars fältvärden ändras av animationerna | Ja |
| Tillståndsbeteendet [Animator Driver](/cck/state-behaviours/animator-driver) på avatarens Animator Controller | Uppgifter vid inträde i och utträde ur ett tillstånd | Ja, när beteendet körs på bärarens klient |
| Lua `SetParameter` | Ett Lua-skript, se [AvatarAPI](/lua/api/avatar-api#animator-parameters) | Ja på den lokala spelarens egen avatar, nej på andra spelares avatarer |
| WASM | Saknar stöd i den aktuella skriptbuilden, se [WASM-skript](#wasm-scripts) | |

”Ja” innebär att värdet skrivs på bärarens klient och sedan når alla andra genom synkroniseringen i Advanced Avatar Settings. Det gäller bara parametrar som har en plats i synklayouten. Kryssrutan Advanced Settings på CVR Avatar måste vara markerad, parameternamnet får inte börja med `#`, parametern får inte vara en utlösarparameter och den måste rymmas inom budgeten på 3200 bitar ([Synkronisering och profiler i AAS](/avatars/aas-bookkeeping/)). En parameter utan plats i synklayouten ändras bara på bärarens skärm, oavsett hur värdet skrivs.

Parameterströmmen och komponenten Advanced Avatar Settings Trigger körs bara på bärarens egen kopia av avataren. Spelet tar bort båda komponenterna när det läser in avatarens kopior hos andra spelare. En post med Sub Animator som utgång påverkar därför bara den aktuella `Animator` på bärarens skärm.

Tillståndsbeteendet Animator Driver körs även på andra spelares kopior, där det bara ändrar den lokala kopian, såvida Local Only inte är markerat. Tabellen [Synkroniseringsregler](/cck/state-behaviours/animator-driver#sync-rules) omfattar alla typer av Animator-komponenter. En CVR Animator Driver-komponent med avatarens egen `Animator` som mål skriver på samma sätt till parametern på varje betraktares kopia när animationen på den kopian ändrar fältvärdet.

## Gemensamma regler för parameterskrivning [#rules-every-path-shares]

Menyn, profiler, OSC, utlösaren, parameterströmmens utgång Avatar Animator, tillståndsbeteendet Animator Driver och Lua använder samma skrivmetod i spelet. En CVR Animator Driver-komponent med avatarens egen `Animator` som mål använder också metoden, men bara på bärarens klient. Följande regler gäller:

1. Parameternamnet måste stämma exakt med namnet på en parameter i avatarens `Animator`, inklusive stora och små bokstäver. En skrivning till ett namn som inte finns i kontrollern ignoreras utan något meddelande.
2. De 25 [kärnparametrarna](/avatars/animator-parameters/), till exempel `GestureLeft` och `Grounded`, samt alla parametrar som styrs av en animationskurva är skrivskyddade. Skrivningar till dem ignoreras.
3. Värdet omvandlas till parameterns deklarerade typ. Float tar värdet som det är, Int avrundar till närmaste heltal, Bool blir `true` vid `0.5` eller högre och Trigger aktiveras vid `0.5` eller högre och återställs under den gränsen.
4. Skrivningar av flyttal, heltal och booleska värden hoppas över om värdet är identiskt med det senaste som spelet skrev, se [Upprepade parametervärden](#repeated-values-are-skipped).
5. Bara skrivningar på bärarens klient kan nå andra spelare, och då bara för parametrar med en plats i synklayouten. Utlösarparametrar synkroniseras aldrig.

Två komponenter förbigår delar av reglerna. I CVR Animator Driver blir ett Bool-fält `true` först över `0.5`. Ett Trigger-fält utlöser parametern direkt på `Animator` varje gång värdet ändras till något över `0.5`, utan kontrollerna ovan. Med utgången Sub Animator skriver parameterströmmen direkt till sin `Animator`. Decimaldelen i Int-värden kapas utan avrundning, Bool blir `true` vid `0.5` eller högre, utlösarparametrar skrivs aldrig och parametrar som styrs av animationskurvor hoppas över. På andra spelares kopior skriver CVR Animator Driver direkt till respektive `Animator`. Float- och Int-fälten hoppar bara över kurvstyrda parametrar, medan Bool- och Trigger-fälten inte hoppar över några parametrar. Där kan ett fält i drivaren alltså även ändra en kärnparameter som `Grounded` eller en kurvstyrd boolesk parameter.

## Upprepade parametervärden [#repeated-values-are-skipped]

Spelet minns det senaste flyttal, heltal eller booleska värde som det skrev till varje parameter. En ny skrivning av samma värde hoppas över utan kontroll av det aktuella värdet i `Animator`. En skrivning som hoppas över skickas varken till andra spelare eller via OSC. Utlösarparametrar är undantagna och utlöses vid varje skrivning.

Problemet uppstår bara när något ändrar `Animator` utan att gå via spelets skrivmetod, till exempel ett Lua-skript som anropar Unitys egna skrivmetoder i `Animator` direkt. En ny skrivning av det tidigare värdet via någon av vägarna på den här sidan får då ingen effekt förrän skrivvärdet ändras. Undvik att blanda de två skrivsätten för samma parameter. Spelet glömmer de sparade värdena varje gång det sätter ihop kontrollern på nytt. Det sker när en sitt- eller dödsanimation byts in på en [plats för ersättningsklipp](/avatars/override-slots-and-layers/), när en dold avatar tillhörande en annan spelare visas igen och när en betraktares klient tar bort eller återställer humanoidriggen på en annan spelares avatar (Dehumanize Remote Avatars). Före 2026.4.0 nådde varje skrivning `Animator`.

## Värden som visas i menyerna [#what-the-menus-show]

Reglagen under Advanced Settings i Quick Menu och Main Menu följer ändringar från menyerna själva, OSC, utlösaren, parameterströmmens utgång Avatar Animator, tillståndsbeteendet Animator Driver och Lua. Komponenten CVR Animator Driver ändrar parametern utan att meddela menyerna. En menypost som också skrivs av en sådan drivare kan därför visa ett gammalt värde.

På sidan för avatarinställningar i Main Menu finns alternativet Auto Apply Changes bredvid knappen Apply Changes (inställningen `AvatarSettingsAutoApply`, aktiverad som standard). När alternativet är avstängt syns en ändring som görs på sidan bara på förhandsvisningsavataren tills spelaren trycker på Apply Changes. Först då når den den faktiska avataren och andra spelare.

## WASM-skript [#wasm-scripts]

I den aktuella skriptbuilden (public-scripting, build 27800895) kan WASM-skript inte skriva till avatarparametrar. I ett avatarskript ger varje skrivmetod i `Animator` (`SetFloat`, `SetInteger`, `SetBool`, `SetTrigger`, `ResetTrigger`) ett undantag eftersom spelet inte ger avatarskript någon ägarkontext eller något eget innehåll. I spelloggen heter felet `WasmAccessDeniedException`, men skriptet får ett `WasmScripting.WasmRemoteException` med spelets felmeddelande, exempelvis `Animator_fn_SetFloat_1 requires Self scope, the target object is ExternalContent.`. Fånga därför undantaget som `Exception` (se [Undantag i skript](/wasm/errors-and-debugging#exceptions-in-your-script)). Ett världs- eller propskript får bara anropa dessa skrivmetoder på Animator-komponenter inom den egna världen eller propen och kan alltså inte heller nå någon spelares avatar. Använd en post i Advanced Settings eller Lua, som också bara körs i skriptbuilden. Läsning fungerar från världs- och propskript, se [Animator-parametrar](/avatars/animator-parameters/#scripting-view).

## Testning [#testing]

Aktivera Settings > Implementation > OSC > Enable Verbose Logging för att kontrollera vilka skrivningar som når parametern. Spelet loggar då varje avatarparameter som skickas via OSC och skickar bara en parameter när en skrivning faktiskt har ändrat den. En skrivning som hoppas över eller ignoreras ger därför ingen loggrad (se [OSC](/avatars/osc/)). Anslut till samma instans med en andra klient eller be en vän kontrollera avataren för att se vad andra spelare ser. Använd den uppladdade avataren vid testet, eftersom en Build & Test-avatar inte skickar några parametervärden och visas som Incompatible för andra spelare. Kopian av avataren hos andra spelare visar precis de synkroniserade värdena, utan de ändringar som stannat lokalt.
