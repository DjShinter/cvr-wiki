---
title: Eksempler for propper
description: "Muligheter, begrensninger og anbefalte fremgangsmåter for WASM-skript på propper."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

Et propskript kjører på alle klienter som har lastet inn proppen og tillater skriptene dens (som standard hos spilleren som satte ut proppen og vennene til denne spilleren). Skriptet kan bare endre objekter innenfor sin egen prop. Det kan også avgjøre om det kjører på klienten til spilleren som satte ut proppen. Når proppen fjernes, går hele skripttilstanden tapt.

## Muligheter for propskript [#what-prop-scripts-can-do]

Et propskript kan lese og skrive på objekter under proppens eget rotobjekt. Det mottar livssyklus- og fysikkhendelser fra Unity, spillhendelser som `OnPlayerJoined`, `OnPropSpawned` og `OnPropDespawned`, samt `OnPlayerTriggerEnter(Player)` og de øvrige trigger- og kollisjonshendelsene for spillere på proppens egne collidere.

Finn spilleren som satte ut proppen, med `Prop.GetCurrentProp().GetSpawner()`. For å avgjøre om kopien kjører på den spillerens klient, sjekk `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`. Eierkonteksten er `Self` på den spillerens klient og `Other` på alle andre. Kopien hos spilleren som satte ut proppen, kan fjerne sin egen prop med `Prop.Destroy()`.

`LocalPlayer` og `LocalPlayer.CharacterController` er også tilgjengelige for propper, slik at en prop som fungerer som hoppbrett, kan skyte den lokale spilleren opp i luften. Propper kan sende og motta nettverksmeldinger med `Networking`, og hver kopi av den samme proppen mottar det de andre sender. Skriptet kan lese `CVR.CVRInput`, der verdiene alltid beskriver inndata fra spilleren på den aktuelle klienten. [Skripting for propper](../../prop-scripting.md) gjennomgår hver funksjon og viser hvordan skriptet kan sikte, registrere klikk og bruke raycasts.

## Begrensninger for propskript [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` er forbeholdt verdener. I en prop kompilerer kallene, men de har ingen virkning og returnerer standardverdier uten feilmelding. Oppretting av objekter er også forbeholdt verdener. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` og de fleste konstruktørene for `Texture2D` har ingen virkning i en prop. Et kall som skal returnere et objekt, gir tilbake et objekt som ikke er `null`, men som heller ikke er det du ba om. Legg inn alt proppen trenger i Unity på forhånd, og aktiver eller deaktiver delene med `SetActive`. `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` og kallene til `Graphics` er også forbeholdt verdener, så bruk `CVRInput` i stedet for `Input` for å lese spillerens inndata. Unntakene som faktisk fungerer i propper, er `new PhysicMaterial(...)`, `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` med åtte argumenter og varianten av `Graphics.DrawMeshInstanced` med tolv argumenter der det siste er en `LightProbeProxyVolume`. Hver side i [Typereferansen](/wasm/api/types/) angir hvilke medlemmer som fungerer i propper.

`Prop.Destroy()` fungerer bare på klienten til spilleren som satte ut proppen. På alle andre klienter kaster kallet et unntak med en melding om at eierkonteksten `Self` kreves. Et propskript kan heller ikke endre objekter utenfor sin egen prop (verdenen, avatarer eller andre propper). `CVRInput.Set*` har ingen virkning i en prop fordi bare verdensskript kan endre spillerens inndata.

## Oppsett og synkronisering av propskript [#patterns-that-work]

Les av `WasmUtils.GetOwnerContext()` én gang i `Start` for å avgjøre om den lokale spilleren satte ut proppen. Merk private felt som skal kunne angis i Inspector, med `[SerializeField]`. Med bare `[WasmSerialized]` beholder feltet verdien fra koden, fordi Unity verken viser eller lagrer det. Hent `prop.GetRootTransform()` og `prop.GetRootObject()` i `Start` og behold referansene, slik at skriptet slipper å hente dem for hvert bilde.

Gi spilleren som satte ut proppen, styringsrett over tilstanden som alle skal se. La andre kopier bruke innkommende meldinger først etter at de har kontrollert avsenderen. En annen spillers kopi av proppen kan bli lastet inn lenge etter den første. La den derfor be spilleren som satte ut proppen, om gjeldende tilstand fra sin egen `Start`.

## Vanlige feil [#common-mistakes]

Når proppen fjernes, går tilstanden tapt. Neste gang proppen settes ut, begynner skriptet på nytt, og propper har ingen tilgang til et lagrings-API.

`OnPropSpawned` utløses for hver prop som settes ut mens skriptet kjører. Bruk derfor `Start` når skriptet skal reagere på at dets egen prop settes ut.

Kall som er forbeholdt verdener, kaster ingen unntak i propper. De returnerer standardverdier uten feilmelding, noe som kan skjule feil. Sjekk derfor listen over [funksjoner i verdener](../world/index.md) før du porterer kode fra et verdensskript. `[DefaultExecutionOrder]` kan bygges, men har ingen virkning i gjeldende CCK. La derfor ett skript kalle et annet når rekkefølgen har betydning.

## Testing [#test-it]

Build & Test setter ikke ut propper i gjeldende spillbuild. ChilloutVR viser «Loading local test prop», men ingenting dukker opp. Last opp proppen og sett den ut. Test på egen klient for å kontrollere funksjoner som bare spilleren som satte ut proppen, ser. Alt som synkroniseres, krever en ekstra klient. Bli med i samme instans fra en annen klient, sett ut proppen på den ene og sjekk hva den andre ser, også etter at den andre klienten har blitt med på nytt. Bruk en konto som er venn med din konto, eller sett filteret Scripts for propper til Show på den andre klienten. Ellers kjører den andre klienten ikke propskriptet.

## Eksempler i denne delen [#examples-in-this-section]

I [Terningkast](/wasm/examples/prop/dice-roller/) kaster spilleren som satte ut terningen, og alle ser samme resultat. Klienter som laster inn terningen senere, ber om å få vite hvilken side som vender opp.

## Videre lesning [#related]

[Tillatelser](/wasm/permissions/) forklarer tilgangsmodellen, [Hendelser](/wasm/events/#prop-events) viser signaturene for prophendelser, [Nettverk](/wasm/networking/) viser løsninger der spilleren som satte ut proppen, har styringsrett, og [CVR API](/wasm/api/cvr-bindings/#prop) beskriver medlemmene i `Prop`.
