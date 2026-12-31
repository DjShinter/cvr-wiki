---
title: Exempel för propkontexten
description: "Vad ett WASM-skript på en prop kan och inte kan göra samt lämpliga arbetssätt för propskript."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

Ett propskript körs på varje klient som har läst in propen och tillåter dess skript (som standard spelaren som spawnade den och den spelarens vänner). Skriptet kan ändra objekt inom den egna propen men saknar skrivrätt utanför den. Det kan avgöra om det körs på klienten hos spelaren som spawnade propen, och hela skriptets tillstånd går förlorat när propen tas bort.

## Tillgängliga funktioner i propskript [#what-prop-scripts-can-do]

Ett propskript kan läsa och ändra objekt under den egna propens rotobjekt. Det tar emot Unitys livscykel- och fysikhändelser, spelhändelser som `OnPlayerJoined`, `OnPropSpawned` och `OnPropDespawned` samt `OnPlayerTriggerEnter(Player)` och övriga utlösar- och kollisionshändelser för spelare på propens egna colliders.

Spelaren som spawnade propen hämtas med `Prop.GetCurrentProp().GetSpawner()`. Kontrollera om den aktuella kopian körs på den spelarens klient med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Ägarkontexten är `Self` på klienten hos spelaren som spawnade propen och `Other` på alla andra klienter. Den spelarens kopia kan ta bort sin egen prop med `Prop.Destroy()`.

`LocalPlayer` och `LocalPlayer.CharacterController` är även tillgängliga för props, så en prop kan till exempel fungera som en hoppplatta och skjuta iväg den lokala spelaren. Props kan skicka och ta emot nätverksmeddelanden med `Networking`, och varje kopia av samma spawnade prop tar emot meddelandena som de andra skickar. Skriptet kan läsa `CVR.CVRInput`, vars värden alltid beskriver spelarens inmatning på den aktuella klienten. [Guiden till propskript](../../prop-scripting.md) går igenom funktionerna och visar hur skriptet kan sikta, läsa av klick och göra stråltester.

## Begränsningar för propskript [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` och `World` fungerar bara i världar. Anropen kompileras i en prop men utför ingen åtgärd och returnerar standardvärden utan felmeddelande. Även skapandet av objekt är begränsat till världar. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` och de flesta konstruktorer för `Texture2D` har ingen effekt i en prop. Ett anrop som skulle returnera ett objekt ger en referens som inte är `null` men som inte motsvarar det begärda objektet. Bygg in allt propen behöver i Unity och aktivera och inaktivera delarna med `SetActive`. Även `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` och anropen till `Graphics` fungerar bara i världar. Läs därför av spelarens inmatning via `CVRInput` i stället för `Input`. Undantagen som fungerar i props är `new PhysicMaterial(...)`, konstruktorn med åtta argument `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` och överlagringen av `Graphics.DrawMeshInstanced` med tolv argument, där det sista är en `LightProbeProxyVolume`. Varje sida i [typreferensen](/wasm/api/types/) anger vilka medlemmar som fungerar i props.

`Prop.Destroy()` fungerar bara på klienten hos spelaren som spawnade propen. På alla andra klienter kastar metoden ett undantag vars felmeddelande anger att ägarkontexten `Self` krävs. Propskript kan inte heller ändra objekt utanför den egna propen (världen, avatarer eller andra props), och `CVRInput.Set*` har ingen effekt i props eftersom endast världsskript får ändra spelarens inmatning.

## Lämpliga arbetssätt [#patterns-that-work]

Läs av `WasmUtils.GetOwnerContext()` en gång i `Start` för att avgöra om den lokala spelaren spawnade propen. Märk privata fält som ska kunna ställas in i Inspector med `[SerializeField]`. Med enbart `[WasmSerialized]` behåller fältet sitt värde från koden eftersom Unity varken visar eller sparar det. Cacha resultaten från `prop.GetRootTransform()` och `prop.GetRootObject()` i `Start` så att anropen inte behöver upprepas i varje bildruta.

För tillstånd som alla spelare ska kunna se tilldelas spelaren som spawnade propen skrivrätten. De andra kopiorna tillämpar inkommande meddelanden först efter att ha kontrollerat avsändaren. En betraktares kopia av propen kan läsas in långt efter den första kopian, så låt den begära det aktuella tillståndet från spelaren som spawnade propen i sin egen `Start`.

## Vanliga misstag [#common-mistakes]

Propens tillstånd försvinner när propen tas bort. En prop som spawnas på nytt börjar om från början och props har inget lagrings-API.

`OnPropSpawned` betyder inte att den egna propen precis har spawnats. Händelsen utlöses för varje prop som spawnas medan skriptet körs, så använd `Start` för att köra kod när den egna propen startar.

Anrop som bara fungerar i världar kastar inga undantag i props. De returnerar standardvärden utan felmeddelande, vilket kan dölja fel. Kontrollera därför listan i [världskontexten](../world/index.md) innan kod porteras från ett världsskript. `[DefaultExecutionOrder]` går också att kompilera men har ingen effekt i den aktuella versionen av CCK, så låt ett skript anropa ett annat när körordningen har betydelse.

## Testning [#test-it]

Build & Test spawnar inga props i den aktuella spelbuilden. ChilloutVR visar "Loading local test prop" och ingenting visas. Ladda upp propen och spawna den i stället. Den egna klienten räcker för att testa funktioner som bara spelaren som spawnade propen ser. Synkroniserade funktioner kräver en andra klient. Anslut till samma instans med en annan klient, spawna propen på den ena och kontrollera vad som visas på den andra, även efter att den andra klienten har anslutit på nytt. Använd ett konto som är vän med det första kontot eller ställ in den andra klientens Scripts-filter för props på Show så att skriptet kan köras även där.

## Exempel i avsnittet [#examples-in-this-section]

I [Tärningskast](/wasm/examples/prop/dice-roller/) kastar spelaren som spawnade propen tärningen, alla ser samma resultat och betraktare som ansluter senare begär det aktuella tärningsvärdet.

## Vidare läsning [#related]

[Behörigheter](/wasm/permissions/) beskriver åtkomstmodellen, [Händelser](/wasm/events/#prop-events) innehåller signaturerna för prophändelser, [Nätverk](/wasm/networking/) visar arbetssätt där spelaren som spawnade propen har skrivrätt och [CVR-API](/wasm/api/cvr-bindings/#prop) beskriver medlemmarna på `Prop`.
