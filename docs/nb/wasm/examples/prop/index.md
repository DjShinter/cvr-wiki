---
title: Eksempler for rekvisitter
description: "Hva et WASM-skript på en rekvisitt kan gjøre, hvilke begrensninger som gjelder, og hvordan du jobber med dem."
tags: [wasm, examples, prop]
sourceHash: "e6a9eda3d479"
---

Et rekvisittskript kjører på hver klient som laster inn rekvisitten. Skrivetilgang er begrenset til rekvisittens eget hierarki. Klienten til spilleren som satte ut rekvisitten, kjører med eierkonteksten `Self` og kan fjerne den. Hele skripttilstanden nullstilles når rekvisitten forsvinner.

## Hva rekvisittskript kan gjøre

Et rekvisittskript kan lese og skrive i sitt eget hierarki. Det mottar livssyklus- og fysikkhendelser fra Unity og spillhendelser som `OnPlayerJoined`, `OnPropSpawned` og `OnPropDespawned`. På egne kolliderere får det også `OnPlayerTriggerEnter(Player)` og de andre trigger- og kollisjonshendelsene for spillere.

Bruk `Prop.GetCurrentProp().GetSpawner()` for å finne spilleren som satte ut rekvisitten, eller sjekk `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self` for å finne ut om rekvisitten ble satt ut på denne klienten. På klienten til spilleren som satte den ut, kan skriptet kalle `Prop.Destroy()` på sin egen rekvisitt.

`LocalPlayer` og `LocalPlayer.CharacterController` finnes i settet med bindinger som rekvisitter og verdener deler. Dermed kan for eksempel et hoppbrett skyte den lokale spilleren opp i lufta. En rekvisitt kan også sende og motta nettverksmeldinger med `WasmScripting.Networking` og lese inndata fra brukeren på klienten med `CVR.CVRInput`. [Skripting for rekvisitter](../../prop-scripting.md) går gjennom funksjonene medlem for medlem og viser hvordan du sikter, leser klikk og gjør strålekast.

## Hva rekvisittskript ikke kan gjøre

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` har bare bindinger for verdener. I en rekvisittmodul går kallene derfor til tomme stuber. Unity-typene som er forbeholdt verdener (`Graphics`, `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input`), er heller ikke tilgjengelige. Du kan heller ikke opprette objekter. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` og alle teksturkonstruktørene er stuber i en rekvisitt.

Bindingen for `Prop.Destroy()` krever eierkonteksten `Self`, så kallet er forbeholdt den virtuelle maskinen til spilleren som satte ut rekvisitten, og verdensskript. Et rekvisittskript kan heller ikke endre Transform-komponenter utenfor rekvisittroten eller skrive inndata. `CVRInput.Set*` har bare effekt i virtuelle maskiner for verdener.

## Slik jobber du med rekvisittskript

Med `WasmUtils.GetOwnerContext()` kan du sjekke hvem som satte ut rekvisitten. Du får `Self` på den spillerens klient og `Other` på alle andre. Bruk `[WasmSerialized]` på feltene du vil ta med fra Inspector til kjøremiljøet for hver rekvisitt. `prop.GetRootTransform()` og `prop.GetRootObject()` er vertskall, så hent dem én gang i `Start` og ta vare på referansene.

For nettverkssynkronisert tilstand gir du autoritet til spilleren som satte ut rekvisitten. La de andre klientene sjekke avsenderen før de tar i bruk endringer fra en melding. Rekvisitten kan lastes inn mye senere på en annen klient enn hos spilleren som satte den ut, så la skriptet på den andre klienten be om gjeldende tilstand i `Start`.

## Vanlige feil

Tilstanden forsvinner når rekvisitten fjernes. Når du setter den ut på nytt, får den en ny virtuell maskin. Rekvisitter har ikke noe lagrings-API.

`OnPropSpawned` utløses for hver rekvisitt som settes ut på denne klienten. Bruk `Start` når du skal reagere på at din egen rekvisitt er lastet inn.

Kall som er forbeholdt verdener, returnerer standardverdier uten feilmelding i en rekvisitt. Det kan skjule en feil, så sjekk listen over [funksjoner i verdener](../world/index.md) før du overfører kode fra et verdensskript. `[DefaultExecutionOrder]` styrer bare rekkefølgen på WASM-skriptkomponenter i samme virtuelle maskin. Det kan ikke styre rekkefølgen i forhold til Unity.

## Eksempel

I [Terningkast](/wasm/examples/prop/dice-roller/) er det spilleren som satte ut terningen, som kaster den. Alle ser samme resultat, også spillere som kommer senere og ber om tallet på terningen.

## Relatert

[Tillatelser](/wasm/permissions/) forklarer tilgangsmodellen, [Hendelser](/wasm/events/#prop-events) viser signaturene til rekvisitthendelsene, [Nettverk](/wasm/networking/) viser hvordan du lar en eier ha autoritet, og [Vertsfunksjoner i CVR](/wasm/api/cvr-bindings/#prop) gir de nøyaktige navnene på bindingene.
