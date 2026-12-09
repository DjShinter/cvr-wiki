---
title: WASM-exempel för props
description: "Möjligheter och begränsningar för WASM-skript på props, med lösningar som fungerar i propkontexten."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

Varje klient som läser in en prop kör dess skript. Åtkomstkontrollen tillåter ändringar i propens egen hierarki och spärrar ändringar i världen, på avatarer och på andra props. Klienten hos spelaren som spawnade propen har ägarkontexten `Self` och kan därför förstöra propen. När propen tas bort nollställs hela skriptets tillstånd.

## Tillgängliga funktioner för propskript [#what-prop-scripts-can-do]

Ett propskript kan läsa och ändra propens egen hierarki. Utöver livscykel- och fysikhändelser från Unity tar skriptet emot spelhändelser som `OnPlayerJoined`, `OnPropSpawned` och `OnPropDespawned`. Från propens egna colliders får skriptet `OnPlayerTriggerEnter(Player)` och övriga utlösar- och kollisionshändelser som gäller spelare.

`Prop.GetCurrentProp().GetSpawner()` returnerar spelaren som spawnade propen, medan `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` visar om det var den lokala spelaren. På den spelarens klient kan skriptet förstöra sin egen prop genom att anropa `Prop.Destroy()`.

Eftersom `LocalPlayer` och `LocalPlayer.CharacterController` ingår i de gemensamma bindningarna för props och världar kan till exempel en hoppplatta skjuta iväg den lokala spelaren. Propskript kan också skicka och ta emot nätverksmeddelanden via `WasmScripting.Networking` och läsa spelarens insignaler på den lokala klienten via `CVR.CVRInput`. [Guiden till propskript](../../prop-scripting.md) beskriver vad varje API-medlem ger tillgång till och visar hur skript kan sikta, läsa av klick och göra stråltester.

## Begränsningar för propskript [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` och `World` har bindningar enbart för världar, så anrop från propskript går till stubbar utan effekt. Samma begränsning gäller Unity-typerna `Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder` och `Input`, med undantag för en överlagring av `Graphics.DrawMeshInstanced` och `RenderParams.lightProbeProxyVolume`. Möjligheterna att skapa objekt är också begränsade. I props går `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` och texturkonstruktorerna till stubbar. Spelets kompatibilitetsimporter för Unity 2022 ger props tillgång till `new PhysicMaterial(...)` och överlagringen av `new Texture2D(...)` med åtta argument.

Eftersom bindningen för `Prop.Destroy()` kräver ägarkontexten `Self` får bara den virtuella maskinen hos spelaren som spawnade propen göra anropet. Världsskript får också anropa metoden. Propskript kan inte ändra Transform-komponenter utanför hierarkin under propens rotobjekt eller skriva insignaler, eftersom `CVRInput.Set*` bara får effekt i virtuella maskiner för världar.

## Konfiguration och synkronisering [#patterns-that-work]

`WasmUtils.GetOwnerContext()` returnerar `Self` på klienten hos spelaren som spawnade propen och `Other` på alla andra klienter. Märk de fält vars värden ska följa med från Inspector till körningen med `[WasmSerialized]`, så att varje prop får sitt eget konfigurerade tillstånd. Eftersom `prop.GetRootTransform()` och `prop.GetRootObject()` är värdanrop räcker det att göra anropen i `Start` och cacha resultaten.

När propens tillstånd synkroniseras över nätverket bör spelaren som spawnade propen ha skrivrätten. Övriga klienter tillämpar inkommande meddelanden först efter att ha kontrollerat avsändaren. Eftersom deras kopior av propen kan läsas in långt senare begär respektive klient det aktuella tillståndet från spelaren som spawnade propen i `Start`.

## Vanliga misstag [#common-mistakes]

När en prop tas bort går tillståndet förlorat. Om propen spawnas igen får den en ny virtuell maskin, och något lagrings-API finns inte för props.

`OnPropSpawned` utlöses för varje prop som spawnas på klienten. För kod som ska köras när den egna propen startar används `Start`.

När ett propskript gör ett anrop som bara har bindning i en värld returneras ett standardvärde utan undantag. Eftersom det kan dölja fel bör listan över tillgängliga funktioner i [världskontexten](../world/index.md) kontrolleras innan kod porteras från en värld. `[DefaultExecutionOrder]` ordnar bara WASM-skriptkomponenter inom samma virtuella maskin, så deras körordning i förhållande till Unity påverkas inte.

## Tärningsexempel [#included-in-this-book]

I [Tärningskast](/wasm/examples/prop/dice-roller/) kastar spelaren som spawnade propen, och hela instansen får se samma resultat. Spelare som ansluter senare begär det aktuella värdet.

## Vidare läsning [#related]

Åtkomstmodellen beskrivs på sidan om [behörigheter](/wasm/permissions/) och prophändelsernas signaturer finns på sidan om [händelser](/wasm/events/#prop-events). Sidan om [nätverk](/wasm/networking/) beskriver hur skrivrätten kan tilldelas ägaren, och [CVR:s värdfunktioner](/wasm/api/cvr-bindings/#prop) listar bindningarnas exakta namn.
