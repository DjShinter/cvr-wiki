---
title: WASM-exempel för avatarer
description: Möjligheter och begränsningar för WASM-skript på avatarer i den aktuella spelbuilden, med lösningar för sådant som avatarskripten ännu inte kan göra.
tags: [wasm, examples, avatar]
sourceHash: "d8da6dcc54a7"
---

Ett avatarskript körs på varje klient som läser in avataren, inklusive klienten för spelaren som bär den. Avatarmoduler använder samma uppsättning bindningar som props, vilket innebär att `FileStorage`, `WorldPermissions`, `WorldSettings` och `World` är tomma stubbar. I den aktuella spelbuilden saknar avatarens rotobjekt dessutom skriptkontext helt, så alla anrop som gör en åtkomstkontroll kastar undantag. Gå igenom begränsningarna i nästa avsnitt innan ett skript läggs till på en avatar.

## Skriptstöd i 4.0.3-Preview.2-WASM [#current-state-on-403-preview2-wasm]

I den aktuella spelbuilden (public-scripting 2026-12-08, build 27217775, den stabila versionen 2026.4.0 med skriptstöd) tilldelar `CVRScriptContext` bara skriptkontext till rotobjekt med `CVRSpawnable` (prop) eller `CVRWorld` (värld). När rotobjektet har `CVRAvatar` blir både objektkontexten och ägarkontexten `None`. Alla bindningar som gör en åtkomstkontroll kastar då `WasmAccessDeniedException`, eftersom `None` inte uppfyller något krav på ägarkontext, inte ens `Any`.

I Unity gäller det alla medlemmar utom `Debug.Log*`, `Object.ToString` och `Object.GetHashCode`. Det innebär att exempelvis `transform.position`, `Time.time` och `GetComponent` kastar undantag, liksom CVR-anrop med åtkomstkontroll, däribland `Player.GetUsername`, `LocalPlayer.Respawn` och `Avatar.SetCollisionExcludeLayers`. Eftersom objekt i avataren inte räknas till åtkomstomfånget `Self` stoppas även skrivningar till avatarens egna barnobjekt, som `GameObject.SetActive`. `WasmUtils.GetOwnerContext()` returnerar `None` där ägarkontexten annars skulle vara `Self` eller `Other`.

Anrop utan åtkomstkontroll fungerar fortfarande. Hit hör `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()` och `Avatar.GetWearer()`, liksom övriga läsmetoder i `Player`, `Avatar`, `AvatarPoint`, `Prop` och `Portal`. Detsamma gäller `LocalPlayer.PlayerObject`, läsmetoderna i `LocalPlayer.CharacterController` och läsning från `CVRInput`. Eftersom både `Avatar.GetCurrentAvatar().GetWearer()` och `LocalPlayer.PlayerObject` fungerar utan åtkomstkontroll går det att jämföra dem för att avgöra om den lokala spelaren bär avataren.

Anrop till `Networking` fungerar, men de räcker inte för att synkronisera alla kopior av avataren. Nätverks-ID:t hämtas från rotobjektets namn. På klienten för spelaren som bär avataren heter spelarobjektet `_PLAYERLOCAL`, medan det på övriga klienter har spelarens användar-ID som namn. Spelarens egen kopia får därför ett annat nätverks-ID än de övriga kopiorna, och meddelanden mellan den egna kopian och de andra kommer aldrig fram, oavsett riktning. Hur ID:t används beskrivs i [Nätverk](/wasm/networking/#batching-and-flushing).

Varje sida i [typreferensen](/wasm/api/types/) anger vilka medlemmar som fungerar på avatarer. Prova avatarskript i den aktuella klienten innan de tas i bruk. Resten av sidan och exemplen beskriver hur skripten är tänkta att fungera när avatarer får stöd för skriptkontext.

## Avsett beteende för avatarskript [#what-avatar-scripts-are-meant-to-do]

Avsnittet beskriver hur avatarskript är avsedda att fungera. I den aktuella spelbuilden kastar anropen till avatarens hierarki undantag, och `WasmUtils.GetOwnerContext()` returnerar `None` på alla klienter.

Ett avatarskript kan läsa från och skriva till den egna hierarkin, däribland `transform`, barnobjekt av typen `GameObject` och deras komponenter. Det reagerar både på Unitys livscykelhändelser (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) och på utlösar- och kollisionshändelser från sina egna colliders. Skriptet kan också lyssna på spelhändelser i CVR, som `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (som utlöses vid byte av instansägare även om `Networking.GetInstanceOwner()` inte returnerar någon verklig spelare i den aktuella spelbuilden) och `OnInputReady`.

För att avgöra om den lokala spelaren bär avataren använder skriptet `WasmUtils.GetOwnerContext()`, som är tänkt att returnera `Self` på den spelarens klient och `Other` på övriga klienter. Skriptet skickar och tar emot meddelanden med `WasmScripting.Networking`, även om den egna kopian och de andra kopiorna inte kan nå varandra i den aktuella spelbuilden. När skriptet läser insignaler via `CVR.CVRInput` gäller värdena alltid spelaren på den egna klienten. Skrivningar via `CVRInput.Set*` får bara effekt i virtuella maskiner för världar.

## Funktioner som saknas i avatarskript [#what-avatar-scripts-cannot-do]

Eftersom `FileStorage`, `WorldPermissions`, `WorldSettings` och `World` saknar bindningar för avatarer får anrop till dem ingen effekt och ger inget fel. Avatarskript har heller ingen tillgång till Unity-typer som bara fungerar i världar (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). Den överlagring av `Graphics.DrawMeshInstanced` som finns i proplänkaren och `RenderParams.lightProbeProxyVolume` har båda åtkomstkontroll. Anropen kastar därför undantag i avatarskript, precis som anrop med namn från Unity 2022 som nu fungerar i props (`Rigidbody.velocity`, `PhysicMaterial` med flera).

Kontrollen av åtkomstomfånget hindrar avatarskript från att ändra objekt utanför avatarens egen hierarki. Avatarskript får heller aldrig händelsen `OnWorldPermissionsChanged`, eftersom den bara utlöses i virtuella maskiner för världar.

## Lösningar inom skriptets begränsningar [#working-with-these-limits]

I den aktuella spelbuilden returnerar `WasmUtils.GetOwnerContext()` alltid `None` på en avatar, så ett villkor med `== Self` uppfylls aldrig. För att avgöra om den lokala spelaren bär avataren kan skriptet jämföra `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject` en gång i `Start` och spara resultatet.

En prop lämpar sig bättre för funktioner som påverkar utseendet eller behöver synkroniseras över nätverket. Om propen fästs på avataren med komponenten `CVR Attachment` kan skriptet anropa `SetActive` på propens egna barnobjekt och synkronisera tillståndet mellan klienter. För att enbart visa och dölja föremål räcker avatarens Advanced Settings, som inte kräver något skript.

Kod som styr utseendet körs på alla klienter, medan logik som bara ska köras en gång hör hemma på klienten där spelaren bär avataren. Kontrollen ovan kan därför användas för att köra kostsam kod eller kod med skrivrätt till det gemensamma tillståndet enbart på den klienten. Samma kontroll behövs för insignaler, eftersom `CVRInput` på övriga klienter innehåller deras lokala spelares insignaler. Skriptet ska alltså bara reagera på insignaler från spelaren som bär avataren.

Koppla gränssnittet via beständiga Unity-händelser till metoder som är `public` och märkta med `[ExternallyVisible]`. Använd `[WasmSerialized]` på privata fält för tillstånd som anges i Inspector, till exempel ett växlingsläge eller ett tillbehörsindex.

## Vanliga misstag [#common-mistakes]

Kontrollen av åtkomstomfånget hindrar avatarskript från att ändra världens tillstånd. Av samma skäl går det inte att ändra transformkomponenter som tillhör annat innehåll, även om skriptet har sparat referenser till dem. Vid läsning avgör varje bindnings åtkomstmask vad skriptet får läsa.

Eftersom avatarer saknar ett lagrings-API finns skriptets tillstånd bara kvar så länge avataren är inläst. Skriptet tar heller aldrig emot `OnApplicationQuit`, `OnGUI` eller `OnApplicationFocus`. Vilka händelser avatarskript kan lyssna på framgår av [Händelser](/wasm/events/).

## Exempel på skript och inställningar [#included-in-this-book]

[Växling av avatartillbehör](/wasm/examples/avatar/accessory-toggle/) visar två lösningar för den aktuella spelbuilden. En post av typen Toggle i Advanced Settings växlar tillbehöret utan skript, medan ett skript på en prop som fästs på avataren växlar tillbehöret och synkroniserar valet för alla som ser avataren.

## Vidare läsning [#related]

Åtkomstmodellen beskrivs i [Behörigheter](/wasm/permissions/), kommunikationen mellan klienter i [Nätverk](/wasm/networking/) och reglerna för läsning och skrivning i [CVR:s insignaler](/wasm/api/cvr-input/).
