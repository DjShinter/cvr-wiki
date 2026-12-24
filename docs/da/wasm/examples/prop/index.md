---
title: WASM-eksempler i propkontekst
description: "Muligheder, begrænsninger og anbefalede fremgangsmåder for WASM-scripts på props."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

Et propscript kører på alle klienter, der indlæser proppen. Adgangskontrollen lader scriptet skrive inden for proppens eget hierarki og afviser skrivning til verdenen, avatarer og andre props. Klienten hos spilleren, der spawnede proppen, kører scriptet med ejerkonteksten `Self` og kan derfor fjerne proppen. Når proppen despawner, nulstilles hele scriptets tilstand.

## Muligheder for propscripts [#what-prop-scripts-can-do]

Et propscript kan læse og skrive i proppens eget hierarki. Det modtager både Unitys livscyklus- og fysikhændelser og spilhændelser som `OnPlayerJoined`, `OnPropSpawned` og `OnPropDespawned`. På proppens egne collidere modtager scriptet også `OnPlayerTriggerEnter(Player)` og de øvrige trigger- og kollisionshændelser for spillere.

Brug `Prop.GetCurrentProp().GetSpawner()` til at finde spilleren, der spawnede proppen, eller kontrollér med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, om det er den lokale spiller. På den spillers klient kan scriptet fjerne sin egen prop med `Prop.Destroy()`.

Da `LocalPlayer` og `LocalPlayer.CharacterController` er fælles bindinger for props og verdener, kan en prop som en hoppeplade sende den lokale spiller op i luften. Propscripts kan også sende og modtage netværksbeskeder med `WasmScripting.Networking` og læse `CVR.CVRInput`, hvis værdier afspejler brugerens input på klienten. [Vejledningen til propscripts](../../prop-scripting.md) gennemgår alle tilgængelige medlemmer og viser, hvordan du sigter, aflæser klik og udfører raycasts.

## Begrænsninger for propscripts [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` har kun bindinger i verdener, så kald til dem i et propmodul ender i tomme stubbe uden virkning. Unity-typerne forbeholdt verdener er også utilgængelige (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`), bortset fra én overbelastning af `Graphics.DrawMeshInstanced` og egenskaben `RenderParams.lightProbeProxyVolume`. Et propscript kan heller ikke oprette objekter med `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` eller teksturkonstruktørerne, da de ender i stubbe. Spillets kompatibilitetsimporter til Unity 2022 giver dog props adgang til `new PhysicMaterial(...)` og til overbelastningen af `new Texture2D(...)` med otte argumenter.

Bindingen til `Prop.Destroy()` kræver ejerkonteksten `Self`, så kaldet kun kan foretages af den virtuelle maskine hos spilleren, der spawnede proppen, eller af et verdensscript. Et propscript kan heller ikke ændre transformer uden for rodobjektets hierarki. Skrivning af inputværdier er forbeholdt verdener, hvor `CVRInput.Set*` har virkning.

## Anbefalede fremgangsmåder [#patterns-that-work]

`WasmUtils.GetOwnerContext()` returnerer `Self` på klienten hos spilleren, der spawnede proppen, og `Other` på alle andre klienter. Markér felter med `[WasmSerialized]`, hvis de indeholder tilstand for den enkelte prop, som scriptet skal overtage fra Inspector ved kørsel. Da `prop.GetRootTransform()` og `prop.GetRootObject()` er værtskald, kan du gemme deres returværdier i `Start` og genbruge dem senere.

Når tilstanden skal synkroniseres over netværket, skal spilleren, der spawnede proppen, styre den, og de andre klienter skal kontrollere afsenderen, før de anvender en indgående besked. Da en anden spillers kopi af proppen kan blive indlæst længe efter den første, skal den bede spilleren, der spawnede proppen, om den aktuelle tilstand i `Start`.

## Typiske fejl [#common-mistakes]

Proppens tilstand går tabt, når den despawner. Hvis proppen spawnes igen, får den en ny virtuel maskine, og der findes ingen lager-API til props.

`OnPropSpawned` udløses for alle props, der spawner på klienten, så brug `Start` til kode, der skal køre, når scriptets egen prop spawner.

Når et propscript foretager kald, der er forbeholdt verdener, returnerer de standardværdier uden at udløse en undtagelse. Det kan skjule fejl, så gennemgå oversigten over [verdenskontekst](../world/index.md), før du porterer et verdensscript. Da `[DefaultExecutionOrder]` kun ordner WASM-scriptkomponenter i den samme virtuelle maskine, kan attributten ikke ændre kørselsrækkefølgen i forhold til Unity.

## Eksempel med terningekast [#included-in-this-book]

I eksemplet [Terningekast](/wasm/examples/prop/dice-roller/) kaster spilleren, der spawnede proppen, terningen, så alle ser det samme resultat, mens spillere, der kommer senere, beder om det aktuelle terningetal.

## Relaterede sider [#related]

Siden om [tilladelser](/wasm/permissions/) beskriver adgangsmodellen, og siden om [hændelser](/wasm/events/#prop-events) viser signaturerne for prophændelser. Siden om [netværk](/wasm/networking/) gennemgår, hvordan ejeren kan styre den fælles tilstand, og [CVR's værtsfunktioner](/wasm/api/cvr-bindings/#prop) viser bindingernes præcise navne.
