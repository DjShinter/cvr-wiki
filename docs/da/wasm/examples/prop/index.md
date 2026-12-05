---
title: Eksempler i propkontekst
description: "Hvad et WASM-script på en prop kan gøre, hvilke begrænsninger der gælder, og hvilke fremgangsmåder der fungerer."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Et prop-script kører på hver klient, der indlæser proppen. Scriptet kan skrive inden for proppens eget hierarki. Adgangskontrollen afviser skrivning til verdenen, avatarer og andre props. Klienten hos spilleren, der spawnede proppen, kører med ejerkonteksten `Self` og kan fjerne proppen. Hele scriptets tilstand nulstilles, når proppen despawner.

## Hvad prop-scripts kan gøre

Et prop-script kan læse og skrive i sit eget hierarki. Det modtager hændelser fra Unitys livscyklus og fysik samt spilhændelser som `OnPlayerJoined`, `OnPropSpawned` og `OnPropDespawned`. På sine egne collidere modtager det `OnPlayerTriggerEnter(Player)` og de øvrige trigger- og kollisionshændelser for spillere.

Find spilleren, der spawnede proppen, med `Prop.GetCurrentProp().GetSpawner()`. Tjek `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` for at se, om det er den lokale spiller. På den spillers klient kan scriptet kalde `Prop.Destroy()` på sin egen prop.

`LocalPlayer` og `LocalPlayer.CharacterController` findes blandt de fælles bindinger for props og verdener, så en prop som en hoppeplade kan slynge den lokale spiller op i luften. En prop kan også sende og modtage netværksbeskeder med `WasmScripting.Networking` og læse `CVR.CVRInput`, som afspejler brugerens input på den pågældende klient. [Vejledningen til prop-scripting](../../prop-scripting.md) gennemgår de tilgængelige medlemmer og viser, hvordan du sigter, aflæser klik og laver raycasts.

## Hvad prop-scripts ikke kan gøre

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` har kun bindinger i verdener. I et propmodul er kaldene tomme stubber uden virkning. Det samme gælder Unity-typerne, der kun er tilgængelige i verdener (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`). Du kan heller ikke oprette objekter. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` og alle teksturkonstruktører er stubber i en prop.

En anden spillers klient kan ikke kalde `Prop.Destroy()`, fordi bindingen kræver ejerkonteksten `Self`. Kaldet virker kun i den virtuelle maskine hos spilleren, der spawnede proppen, eller fra et verdensscript. Et prop-script kan heller ikke ændre transformer uden for proppens rodobjekt eller skrive input, da `CVRInput.Set*` kun virker i virtuelle maskiner for verdener.

## Fremgangsmåder, der virker

Brug `WasmUtils.GetOwnerContext()` til at afgøre, om den lokale spiller spawnede proppen. På den spillers klient får du `Self`, og på alle andre får du `Other`. Sæt `[WasmSerialized]` på de tilstandsfelter, du vil overføre fra Inspector til scriptet under kørsel. `prop.GetRootTransform()` og `prop.GetRootObject()` er værtskald, så gem deres returværdier i `Start`.

Når tilstanden skal synkroniseres over netværket, skal spilleren, der spawnede proppen, styre den. Lad først de andre klienter anvende en indgående besked, når de har kontrolleret afsenderen. En anden spillers kopi af proppen kan blive indlæst længe efter den første, så lad den anmode om den aktuelle tilstand i `Start`.

## Almindelige fejl

Proppens tilstand går tabt, når den despawner. Den får en ny virtuel maskine, hvis den spawnes igen, og props har ingen lager-API.

`OnPropSpawned` udløses for hver prop, der spawner på klienten. Brug `Start` til at køre kode, når scriptets egen prop spawner.

Kald, der kun virker i verdener, kaster ingen undtagelse i en prop. De returnerer bare standardværdier, hvilket kan skjule fejl. Tjek derfor oversigten over [verdenskontekst](../world/index.md), før du overfører verdenskode. `[DefaultExecutionOrder]` styrer kun rækkefølgen af WASM-scriptkomponenter i samme virtuelle maskine og påvirker derfor ikke rækkefølgen i forhold til Unity.

## Eksempler i denne vejledning

I [Terningekast](/wasm/examples/prop/dice-roller/) kaster spilleren, der spawnede proppen, terningen, og alle ser samme resultat. Spillere, der kommer senere, beder om det aktuelle terningetal.

## Relaterede sider

Se [tilladelser](/wasm/permissions/) for adgangsmodellen, [hændelser](/wasm/events/#prop-events) for signaturerne på prophændelser, [netværk](/wasm/networking/) for fremgangsmåder, hvor ejeren styrer tilstanden, og [CVR-værtsfunktioner](/wasm/api/cvr-bindings/#prop) for bindingernes nøjagtige navne.
