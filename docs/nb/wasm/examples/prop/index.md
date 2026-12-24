---
title: Eksempler for propper
description: "Muligheter, begrensninger og anbefalte fremgangsmåter for WASM-skript på propper."
tags: [wasm, examples, prop]
sourceHash: "8fc481508a6d"
---

Et propskript kjører på hver klient som laster inn proppen, og tilgangskontrollen tillater bare skriving i proppens eget hierarki. Verdenen, avatarene og andre propper ligger utenfor dette tilgangsområdet. Klienten til spilleren som satte ut proppen, har eierkonteksten `Self` og kan fjerne proppen. Når proppen forsvinner, nullstilles hele skripttilstanden.

## Tilgang og funksjoner for propskript [#what-prop-scripts-can-do]

Et propskript kan lese og skrive i proppens eget hierarki, og mottar livssyklus- og fysikkhendelser fra Unity og spillhendelser som `OnPlayerJoined`, `OnPropSpawned` og `OnPropDespawned`. På proppens egne collidere mottar skriptet også `OnPlayerTriggerEnter(Player)` og de andre trigger- og kollisjonshendelsene for spillere.

Finn spilleren som satte ut proppen, med `Prop.GetCurrentProp().GetSpawner()`. Hvis det holder å vite om den lokale spilleren satte den ut, bruk `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. På den spillerens klient kan skriptet fjerne sin egen prop med `Prop.Destroy()`.

Propper og verdener deler bindingene for `LocalPlayer` og `LocalPlayer.CharacterController`, så en prop som fungerer som hoppbrett, kan skyte den lokale spilleren opp i luften. Propskriptet kan også sende og motta nettverksmeldinger med `WasmScripting.Networking` og bruke `CVR.CVRInput` til å lese inndata fra spilleren på den aktuelle klienten. [Skripting for propper](../../prop-scripting.md) går gjennom alle de tilgjengelige medlemmene og viser hvordan skriptet kan sikte, registrere klikk og bruke raycasts.

## Begrensninger for propskript [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` har bare bindinger for verdener, så kall til dem i en propmodul går til stubber uten virkning. Unity-typene som er forbeholdt verdener (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`), er også utilgjengelige, med unntak av én overlastet variant av `Graphics.DrawMeshInstanced` og `RenderParams.lightProbeProxyVolume`. Kall til `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` og teksturkonstruktørene går til stubber i propskript. Unntakene er `new PhysicMaterial(...)` og varianten av `new Texture2D(...)` med åtte argumenter, som får bindinger for propper gjennom spillets kompatibilitetsimporter for Unity 2022.

Siden bindingen for `Prop.Destroy()` krever eierkonteksten `Self`, kan bare den virtuelle maskinen til spilleren som satte ut proppen, og verdensskript gjøre kallet. Propskript kan bare endre verdier i Transform-komponenter innenfor proppens eget hierarki. Skriving av inndata med `CVRInput.Set*` virker bare i virtuelle maskiner for verdener.

## Oppsett og synkronisering av propskript [#patterns-that-work]

`WasmUtils.GetOwnerContext()` viser om det var den lokale spilleren som satte ut proppen. Kallet gir `Self` på den spillerens klient og `Other` på alle andre klienter. Merk feltene for proppens egen tilstand med `[WasmSerialized]` hvis verdiene fra Inspector skal følge med til kjøremiljøet. Både `prop.GetRootTransform()` og `prop.GetRootObject()` er vertskall, så hent verdiene én gang i `Start` og behold referansene.

Gi spilleren som satte ut proppen, styringsrett over den nettverkssynkroniserte tilstanden, og la de andre klientene bruke innkommende meldinger først etter at de har kontrollert avsenderen. En annen klient kan laste inn proppen lenge etter at den ble satt ut. La derfor skriptet på den klienten be spilleren som satte ut proppen, om gjeldende tilstand i `Start`.

## Vanlige feil [#common-mistakes]

Når proppen forsvinner, går tilstanden tapt. Proppen får en ny virtuell maskin neste gang den settes ut, og propper har ikke tilgang til et lagrings-API.

`OnPropSpawned` utløses for hver prop som settes ut på klienten. Bruk derfor `Start` hvis skriptet skal reagere på at proppen det er knyttet til, settes ut.

Når et propskript gjør et kall som er forbeholdt verdener, får det en standardverdi uten at kallet kaster et unntak. Det kan skjule feil, så se oversikten over [funksjoner i verdener](../world/index.md) før du porterer kode fra et verdensskript. `[DefaultExecutionOrder]` styrer rekkefølgen på WASM-skriptkomponenter bare innenfor samme virtuelle maskin, så det påvirker ikke når de kjører i forhold til Unity.

## Eksempel [#included-in-this-book]

I eksemplet [Terningkast](/wasm/examples/prop/dice-roller/) kaster spilleren som satte ut terningen, og alle ser det samme resultatet. Klienter som laster den inn senere, ber om å få vite hvilken side som vender opp.

## Videre lesning [#related]

[Tillatelser](/wasm/permissions/) forklarer tilgangsmodellen, og [Hendelser](/wasm/events/#prop-events) viser signaturene til hendelser for propper. [Nettverk](/wasm/networking/) viser hvordan eieren kan ha styringsrett, mens [Vertsfunksjoner i CVR](/wasm/api/cvr-bindings/#prop) oppgir de nøyaktige navnene på bindingene.
