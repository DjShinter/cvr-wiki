---
title: WASM-eksempler i propkontekst
description: "Muligheder, begrænsninger og anbefalede fremgangsmåder for WASM-scripts på props."
tags: [wasm, examples, prop]
sourceHash: "1d7cd358201d"
---

Et propscript kører på alle klienter, der har indlæst proppen og tillader dens scripts. Som standard gælder det spilleren, der spawnede proppen, og dennes venner. Scriptet kan kun ændre objekter inden for sin egen prop og kan afgøre, om det kører på klienten hos spilleren, der spawnede proppen. Hele scriptets tilstand går tabt, når proppen fjernes.

## Muligheder for propscripts [#what-prop-scripts-can-do]

Et propscript kan læse og skrive i proppens eget hierarki. Det modtager Unitys livscyklus- og fysikhændelser, spilhændelser som `OnPlayerJoined`, `OnPropSpawned` og `OnPropDespawned` samt `OnPlayerTriggerEnter(Player)` og de øvrige trigger- og kollisionshændelser for spillere på proppens egne collidere.

Kald `Prop.GetCurrentProp().GetSpawner()` for at finde spilleren, der spawnede proppen. Kontrollér med `WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self`, om kopien kører på den spillers klient. Ejerkonteksten er `Self` på den klient og `Other` på alle andre. Kopien hos spilleren, der spawnede proppen, kan fjerne sin egen prop med `Prop.Destroy()`.

`LocalPlayer` og `LocalPlayer.CharacterController` er også tilgængelige for props, så en prop som en hoppeplade kan sende den lokale spiller op i luften. Proppen kan sende og modtage netværksbeskeder med `Networking`, og hver kopi af den samme spawnede prop modtager de andre kopiers beskeder. Den kan læse `CVR.CVRInput`, hvis værdier altid afspejler input fra spilleren på den pågældende klient. [Vejledningen til propscripts](../../prop-scripting.md) gennemgår hver mulighed og viser, hvordan du sigter, aflæser klik og udfører raycasts.

## Begrænsninger for propscripts [#what-prop-scripts-cannot-do]

`FileStorage`, `WorldPermissions`, `WorldSettings` og `World` er forbeholdt verdener. På en prop kompilerer kaldene, men har ingen virkning og returnerer standardværdier uden fejl. Oprettelse af objekter er også forbeholdt verdener. `Instantiate`, `AddComponent`, `new GameObject()`, `new Material(...)`, `new Mesh()` og de fleste konstruktører for `Texture2D` har ingen virkning på en prop. Hvis et kald skal returnere et objekt, returnerer det et objekt, som ikke er `null`, men heller ikke er det ønskede objekt. Indbyg alt, hvad proppen har brug for, i Unity, og slå delene til og fra med `SetActive`. `GraphicsBuffer`, `ComputeBuffer`, `ComputeShader`, `RenderParams`, `AvatarBuilder`, `Input` og kald til `Graphics` er ligeledes forbeholdt verdener, så aflæs spillerens betjening med `CVRInput` i stedet for `Input`. Undtagelserne, der virker på props, er `new PhysicMaterial(...)`, konstruktøren `new Texture2D(width, height, textureFormat, mipCount, linear, createUninitialized, ignoreMipmapLimit, mipmapLimitGroupName)` med otte argumenter og overbelastningen af `Graphics.DrawMeshInstanced` med tolv argumenter, hvor det sidste er en `LightProbeProxyVolume`. Hver side i [typereferencen](/wasm/api/types/) angiver, hvilke medlemmer der virker på props.

`Prop.Destroy()` virker kun på klienten hos spilleren, der spawnede proppen. På alle andre klienter udløser kaldet en undtagelse, hvis fejlmeddelelse angiver, at ejerkonteksten `Self` er påkrævet. Et propscript kan heller ikke ændre objekter uden for proppen (verdenen, avatarer eller andre props), og `CVRInput.Set*` har ingen virkning på props, da kun verdensscripts kan ændre spillerens input.

## Anbefalede fremgangsmåder [#patterns-that-work]

Læs `WasmUtils.GetOwnerContext()` én gang i `Start` for at afgøre, om den lokale spiller spawnede proppen. Markér private felter med `[SerializeField]`, hvis de skal indstilles i Inspector. Med `[WasmSerialized]` alene beholder feltet værdien fra koden, fordi Unity hverken viser eller gemmer det. Gem returværdierne fra `prop.GetRootTransform()` og `prop.GetRootObject()` i cachen i `Start`, så de kan genbruges frem for at blive hentet for hvert billede.

Lad spilleren, der spawnede proppen, styre den tilstand, alle skal se, og lad kun de andre kopier anvende indgående beskeder efter kontrol af afsenderen. En anden spillers kopi af proppen kan blive indlæst længe efter den første, så lad den bede spilleren, der spawnede proppen, om den aktuelle tilstand fra sit eget `Start`.

## Typiske fejl [#common-mistakes]

Proppens tilstand går tabt, når proppen fjernes. Når proppen spawnes igen, starter den forfra, og props har ingen API til lagring.

`OnPropSpawned` betyder ikke, at scriptets egen prop lige er blevet spawnet. Hændelsen udløses for hver prop, der spawner, mens scriptet kører, så brug `Start` til kode, der skal køre, når scriptets egen prop kommer til syne.

Kald, der er forbeholdt verdener, udløser ingen undtagelse på en prop. De returnerer standardværdier uden fejlmeddelelser, hvilket kan skjule en fejl, så gennemgå oversigten over [verdenskontekst](../world/index.md), før du porterer et verdensscript. Desuden kan `[DefaultExecutionOrder]` bygges, men har ingen virkning i den aktuelle CCK. Kald derfor det ene script fra det andet, når rækkefølgen har betydning.

## Afprøvning [#test-it]

Build & Test spawner ikke props i det aktuelle klientbuild. ChilloutVR viser "Loading local test prop", og intet dukker op. Upload proppen, og spawn den i stedet. Din egen klient er tilstrækkelig til at afprøve funktioner, som kun spilleren, der spawnede proppen, kan se. Synkronisering kræver en anden klient. Tilslut den anden klient til samme instans, spawn proppen på den ene, og kontrollér, hvad den anden ser, også efter at den anden klient har tilsluttet sig igen. Brug en konto, der er på din venneliste, eller indstil den klients Scripts-filter for props til Show. Ellers kører den anden klient slet ikke proppens script.

## Eksempler i dette afsnit [#examples-in-this-section]

I eksemplet [Terningekast](/wasm/examples/prop/dice-roller/) kaster spilleren, der spawnede proppen, terningen. Alle ser samme resultat, og spillere, der kommer senere, beder om det aktuelle terningetal.

## Relaterede sider [#related]

Siden om [tilladelser](/wasm/permissions/) beskriver adgangsmodellen, siden om [hændelser](/wasm/events/#prop-events) viser signaturerne for prophændelser, siden om [netværk](/wasm/networking/) gennemgår fremgangsmåder, hvor spilleren, der spawnede proppen, styrer tilstanden, og [CVR API](/wasm/api/cvr-bindings/#prop) beskriver medlemmerne på `Prop`.
