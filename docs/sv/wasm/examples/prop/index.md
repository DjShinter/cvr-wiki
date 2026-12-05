---
title: Exempel för propkontexten
description: "Vad ett WASM-skript på en prop kan göra, vilka gränser som gäller och vilka lösningar som fungerar bra."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Ett propskript körs på varje klient som läser in propen. Åtkomstkontrollen tillåter ändringar inom propens egen hierarki och stoppar ändringar i världen, på avatarer och på andra props. Klienten som spawnade propen kör med ägarkontexten `Self` och kan förstöra propen. Allt skripttillstånd nollställs när propen försvinner.

## Vad propskript kan göra

Ett propskript kan läsa och ändra sin egen hierarki. Det tar emot livscykel- och fysikhändelser från Unity, spelhändelser som `OnPlayerJoined`, `OnPropSpawned` och `OnPropDespawned` samt `OnPlayerTriggerEnter(Player)` och andra händelser när spelare aktiverar utlösare eller kolliderar med propens egna colliders.

Anropa `Prop.GetCurrentProp().GetSpawner()` för att hitta spelaren som spawnade propen. Med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` kan du kontrollera om den lokala spelaren spawnade propen. På den spelarens klient kan skriptet anropa `Prop.Destroy()` på sin egen prop.

`LocalPlayer` och `LocalPlayer.CharacterController` ingår i bindningarna för både props och världar. En prop som fungerar som hoppplatta kan därför skjuta iväg den lokala spelaren. En prop kan också skicka och ta emot nätverksmeddelanden med `WasmScripting.Networking` och läsa `CVR.CVRInput`, vars värden beskriver användarens insignaler på den här klienten. [Guiden till propskript](../../prop-scripting.md) går igenom vad varje medlem gör och visar hur du siktar, läser av klick och gör stråltester.

## Vad propskript inte kan göra

`FileStorage`, `WorldPermissions`, `WorldSettings` och `World` har bara bindningar för världar. I en propmodul går anropen därför till tomma stubbar. Detsamma gäller Unity-typer som bara fungerar i världar (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) och anrop som skapar objekt. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` och alla texturkonstruktorer är stubbar på props.

Bindningen för `Prop.Destroy()` kräver ägarkontexten `Self`. Därför får bara den virtuella maskinen hos spelaren som spawnade propen (och världsskript) anropa den. Ett propskript kan heller inte ändra transformkomponenter utanför propens rotobjekt eller skriva insignaler. `CVRInput.Set*` får bara effekt i virtuella maskiner för världar.

## Lösningar som fungerar

Med `WasmUtils.GetOwnerContext()` kan du se om du spawnade propen. Metoden ger `Self` på klienten som spawnade propen och `Other` på övriga klienter. Märk tillstånd som du vill föra över från Inspector till körtid för varje prop med `[WasmSerialized]`. `prop.GetRootTransform()` och `prop.GetRootObject()` är värdanrop, så spara resultaten i `Start` för att återanvända dem.

När du synkroniserar tillstånd över nätverket ger du skrivrätten till spelaren som spawnade propen. Låt övriga klienter tillämpa inkommande meddelanden först när de har kontrollerat avsändaren. Deras kopia av propen kan läsas in långt senare, så låt dem be spelaren som spawnade propen om det aktuella tillståndet i `Start`.

## Vanliga misstag

Propens tillstånd försvinner när propen tas bort. Om du spawnar den igen får den en ny virtuell maskin, och props har inget API för lagring.

`OnPropSpawned` körs för varje prop som spawnas på klienten. Använd `Start` när du vill köra kod när just din prop startar.

Anrop som bara fungerar i världar ger standardvärden utan att kasta undantag på en prop. Det kan dölja fel, så kontrollera listan i [Världskontexten](../world/index.md) innan du porterar kod från en värld. `[DefaultExecutionOrder]` styr bara ordningen mellan WASM-skriptkomponenter i samma virtuella maskin och påverkar inte ordningen i förhållande till Unity.

## Exempel

I [Tärningskast](/wasm/examples/prop/dice-roller/) kastar spelaren som spawnade propen. Alla ser samma resultat och spelare som ansluter senare frågar vilket tal tärningen visar.

## Se även

I [Behörigheter](/wasm/permissions/) beskrivs åtkomstmodellen. Du hittar prophändelsernas signaturer i [Händelser](/wasm/events/#prop-events), mönster för att ge en ägare skrivrätt i [Nätverk](/wasm/networking/) och bindningarnas exakta namn i [CVR:s värdfunktioner](/wasm/api/cvr-bindings/#prop).
