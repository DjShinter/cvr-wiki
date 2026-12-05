---
title: Exempel för avatarkontexten
description: "Vad ett WASM-skript på en avatar kan göra i det aktuella spelbygget och vilka lösningar du kan använda när skriptet inte räcker till."
tags: [wasm, examples, avatar]
sourceHash: "86c3497fd889"
---

Ett avatarskript körs på alla klienter som laddar avataren. Avatarmoduler använder samma bindningar som props, så `FileStorage`, `WorldPermissions`, `WorldSettings` och `World` är tomma stubbar där. I det aktuella spelbygget får avatarens rotobjekt dessutom ingen skriptkontext, så varje anrop som gör en åtkomstkontroll kastar ett undantag. Läs nästa avsnitt innan du bygger något med skript på en avatar.

## Läget i 4.0.3-Preview.2-WASM

I det aktuella spelbygget tilldelar `CVRScriptContext` bara skriptkontext till rotobjekt med `CVRSpawnable` (prop) eller `CVRWorld` (värld). En avatars rotobjekt (`CVRAvatar`) får `None` för både objektkontext och ägarkontext. Varje bindning som gör en åtkomstkontroll kastar därför `WasmAccessDeniedException`, eftersom `None` inte uppfyller något ägarkrav, inte ens `Any`.

Det gäller alla Unity-medlemmar utom `Debug.Log*`, `Object.ToString` och `Object.GetHashCode`. Det innebär att `transform.position`, `Time.time` och `GetComponent` kastar undantag, liksom CVR-anrop med åtkomstkontroll som `Player.GetUsername`, `LocalPlayer.Respawn` och `Avatar.SetCollisionExcludeLayers`. Objekt i avataren räknas inte till åtkomstomfånget `Self`, så skrivningar som `GameObject.SetActive` på avatarens egna barnobjekt stoppas. `WasmUtils.GetOwnerContext()` returnerar `None` i stället för `Self` eller `Other`.

Anrop som saknar åtkomstkontroll fungerar fortfarande. Det gäller `Debug.Log`, `Networking.*`, `Avatar.GetCurrentAvatar()`, `Avatar.GetWearer()`, de övriga läsmetoderna i `Player`, `Avatar`, `AvatarPoint`, `Prop` och `Portal`, liksom `LocalPlayer.PlayerObject`, läsmetoderna i `LocalPlayer.CharacterController` och läsning från `CVRInput`. Du kan avgöra vem som bär avataren genom att jämföra `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject`, eftersom inget av anropen gör en åtkomstkontroll.

`Networking`-anrop körs, men har begränsad användning. Nätverks-ID:t hämtas från rotobjektets namn. På den egna klienten heter spelarobjektet `_PLAYERLOCAL`, medan alla andra klienter använder spelarens användar-ID. Kopian hos den som bär avataren får därför ett annat nätverks-ID än alla andra kopior. Meddelanden från den klienten kommer aldrig fram till de andra kopiorna, och meddelanden till den egna kopian kommer heller aldrig fram. [Nätverk](/wasm/networking/#batching-and-flushing) beskriver hur ID:t används.

Varje sida i [typreferensen](/wasm/api/types/) markerar vilka medlemmar som fungerar på avatarer. Testa avatarskript i den aktuella klienten innan du förlitar dig på dem. Resten av sidan och exemplen beskriver hur skripten är tänkta att fungera när avatarkontexterna har kopplats in.

## Vad avatarskript är tänkta att kunna göra

Det här är det tänkta beteendet. I det aktuella spelbygget kastar anropen till hierarkin nedan undantag och `WasmUtils.GetOwnerContext()` returnerar `None` på alla klienter.

Ett avatarskript kan läsa och skriva i sin egen hierarki, alltså `transform`, barnobjekt av typen `GameObject` och deras komponenter. Det reagerar på Unitys livscykelhändelser (`Awake`, `Start`, `Update`, `LateUpdate`, `FixedUpdate`, `OnEnable`, `OnDisable`) och på utlösar- och kollisionshändelser från sina egna colliders. Det kan också lyssna på CVR-spelhändelser som `OnPlayerJoined`, `OnPlayerLeft`, `OnPlayerRespawned`, `OnInstanceOwnerChange` (som utlöses när instansägaren byts, även om `Networking.GetInstanceOwner()` inte returnerar någon verklig spelare i det aktuella spelbygget) och `OnInputReady`.

Skriptet använder `WasmUtils.GetOwnerContext()` för att skilja den som bär avataren från övriga spelare. Metoden är tänkt att returnera `Self` på den egna klienten och `Other` på de andra klienterna. Skriptet skickar och tar emot nätverksmeddelanden med `WasmScripting.Networking`. I det aktuella spelbygget kan den egna kopian och de andra kopiorna inte nå varandra. Skriptet läser insignaler med `CVR.CVRInput`. Värdena gäller alltid den lokala spelaren, och skrivningar via `CVRInput.Set*` får bara effekt i virtuella maskiner för världar.

## Vad avatarskript inte kan göra

`FileStorage`, `WorldPermissions`, `WorldSettings` och `World` saknar bindningar för avatarer. Anrop till dem gör därför ingenting och ger inget fel. De Unity-typer som bara fungerar i världar (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`) är också otillgängliga.

Ett avatarskript kan inte heller ändra objekt utanför avatarens eget rotobjekt, eftersom kontrollen av åtkomstomfånget stoppar ändringen. Det tar aldrig emot `OnWorldPermissionsChanged`, som bara utlöses i virtuella maskiner för världar.

## Så arbetar du med begränsningarna

I det aktuella spelbygget returnerar `WasmUtils.GetOwnerContext()` värdet `None` på en avatar, så ett villkor med `== Self` uppfylls aldrig. För att avgöra vem som bär avataren, jämför `Avatar.GetCurrentAvatar().GetWearer()` med `LocalPlayer.PlayerObject` en gång i `Start` och spara resultatet.

Lägg sådant som ska synas eller synkroniseras över nätverket i en prop. En prop som fästs på avataren med `CVR Attachment` kan anropa `SetActive` på sina egna barnobjekt och synkronisera mellan klienter. För att bara visa och dölja föremål räcker avatarens Advanced Settings.

Kod som styr utseendet körs på alla klienter, medan logik som bara ska köras en gång hör hemma hos den som bär avataren. Använd därför kontrollen ovan så att kostsam kod och kod som bestämmer det gemensamma tillståndet bara körs på den klienten. Gör samma sak med insignaler. `CVRInput` på en annan klients kopia gäller spelaren på den klienten. Låt bara den som bär avataren agera på insignalerna.

Koppla gränssnittet via beständiga UnityEvents till `public` metoder märkta med `[ExternallyVisible]`. Märk privata fält med `[WasmSerialized]` om de innehåller tillstånd som ställs in i Inspector, till exempel ett växlingsläge eller ett tillbehörsindex.

## Vanliga misstag

Försök att ändra världens tillstånd från ett avatarskript stoppas av kontrollen av åtkomstomfånget. Att spara referenser till andra innehålls transformkomponenter och sedan försöka skriva till dem misslyckas av samma skäl. Även läsning styrs av varje bindnings åtkomstmask.

Avatarer har inget lagrings-API. Tillståndet finns bara kvar så länge avataren är laddad. `OnApplicationQuit`, `OnGUI` och `OnApplicationFocus` skickas heller aldrig till skriptet. [Händelser](/wasm/events/) listar vad du kan lyssna på från en avatar.

## Exempel på skript och inställningar

[Visa och dölj tillbehör](/wasm/examples/avatar/accessory-toggle/) visar hur du växlar tillbehör i det aktuella spelbygget, med Toggle i Advanced Settings utan skript eller med en prop som fästs på avataren och vars skript håller tillbehören synkroniserade för alla.

## Se även

[Behörigheter](/wasm/permissions/) beskriver åtkomstmodellen. [Nätverk](/wasm/networking/) visar hur du når andra klienter och [CVR:s insignaler](/wasm/api/cvr-input/) förklarar reglerna för att läsa och skriva insignaler.
