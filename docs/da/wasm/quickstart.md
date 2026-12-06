---
title: Det første WASM-script
description: 'Sådan skriver, bygger og kører du et WASM-script i ChilloutVR, så der står "Hello, world!" i loggen.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

I denne vejledning sætter du et WASM-projekt op fra bunden og får dit første script til at køre i ChilloutVR. Du installerer CCK Wasm-pakken, tilføjer en `CCKWasmProjectDescriptor` til indholdets rodobjekt og skriver en `WasmBehaviour` med »Hello, world!« som logbesked. Til sidst bygger og uploader du indholdet. Hele forløbet tager under fem minutter, hvis du har skrevet et Unity-script før.

## Forudsætninger [#what-you-need]

Brug den Unity-version, der passer til CVR CCK, og importér pakken `CVR.CCK.Wasm` i projektet. Det første build kræver en internetforbindelse, fordi buildforløbet henter previewversionen af .NET 10 SDK, WASI SDK 25 og CCK WASM-modul 0.0.86 og gemmer dem i `ChilloutVR/CVRBuildTools/` under den lokale mappe til programdata.

## Status [#status]

WASM-scripts kører allerede i spillet på public-scripting, som følger den stabile udgivelse, og på public-nightly. Den udgave af CCK, der skal til for at bygge WASM-scripts, er dog stadig i lukket test med adgang efter invitation. På længere sigt er planen, at WASM-systemet afløser CVR's understøttelse af Lua-scripts.

## Trin 1. Oprettelse af scriptet [#step-1-create-the-script]

Vælg `Assets > Create > CVR Wasm Behavior (C#)` i Unity, og navngiv filen `HelloWorld.cs`. Scriptet oprettes ud fra skabelonen nedenfor.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Tre dele af skabelonen har betydning for, hvordan buildforløbet behandler scriptet.

| Del | Betydning |
| --- | --- |
| `using WasmScripting;` | Navnerummet med `WasmBehaviour` og serialiseringsattributterne. |
| `: WasmBehaviour` | Alle scripts til WASM arver fra denne klasse, der selv arver fra `MonoBehaviour`. |
| `partial` | Påkrævet. Serialiseringsgeneratoren opretter den anden del af klassen under build. |

## Trin 2. En hilsen i loggen [#step-2-say-hello]

Sæt logkaldet ind i `Start()` som vist her.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()
    {
        Debug.Log("Hello, world!");
    }

    void Update() { }
}
```

Bindingen for `Debug.Log(string)` sender teksten til CVR's logsystem, så den vises i Console i Play Mode og i spillets log, når scriptet kører i CVR.

## Trin 3. Tilknytning til et GameObject [#step-3-attach-to-a-gameobject]

1. Opret en kube i scenen via `GameObject > 3D Object > Cube`.
2. Markér den kube, du lige har oprettet.
3. Vælg Add Component i Inspector, og tilføj `HelloWorld` via søgefeltet.

## Trin 4. Projektbeskrivelse på rodobjektet [#step-4-wire-a-content-descriptor]

Rodobjektet for avataren, proppen eller verdenen skal have en `CCKWasmProjectDescriptor`. Brug en prop eller en verden første gang, du afprøver scriptet, da den nuværende klient udløser en undtagelse, hver gang et avatarscript foretager et kald med adgangskontrol. Det gælder næsten alle Unity-kald. `Debug.Log` er uden adgangskontrol, så eksemplet her virker også på en avatar, men næste kald vil sandsynligvis udløse en undtagelse. Se [Tilladelser og adgangskontrol](permissions.md#layer-2-the-script-context).

1. Markér indholdets rodobjekt.
2. Tilføj komponenten via Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Lad alle felter stå med deres standardværdier, da buildprocessoren selv finder dine `WasmBehaviour`-komponenter.

Flyt dit `HelloWorld`-GameObject ind under indholdets rodobjekt, hvis det ligger et andet sted i hierarkiet.

## Trin 5. Build af indholdet [#step-5-build]

Følg den almindelige arbejdsgang i CCK. Vælg `CVRSpawnable`, og klik på Upload, hvis du bygger en prop. Brug den tilsvarende uploadknap til en avatar eller en verden. Ved første build viser Console statuslinjerne `Installing .NET SDK` og `Installing WASI SDK`, mens værktøjerne installeres. Opsætningen tager nogle minutter og sker kun én gang. Derefter genbruger buildforløbet værktøjerne fra cachen, så et build tager få sekunder.

Buildforløbet gemmer modulet som `Assets/WasmModule.wasm` og tilføjer en `WasmVMAnchor` på indholdets rodobjekt med en reference til modulet.

## Trin 6. Kontrol af loggen [#step-6-see-the-log]

Når du går ind i en instans med det færdige indhold, indlæser CVR WASM-modulet og kalder `Start`. Meddelelsen nedenfor bør stå i spillets log eller i Console, hvis du afprøvede scriptet i Play Mode.

```text
Hello, world!
```

## Relaterede sider [#what-to-read-next]

[Udvikling af et WASM-script](authoring.md) beskriver hele arbejdsgangen, herunder serialiseringsattributterne og felterne i projektbeskrivelsen. [Hændelser](events.md) viser, hvad scriptet ellers kan reagere på, bl.a. `Update`, `OnPlayerJoined` og triggerhændelser, mens [Tilladelser og adgangskontrol](permissions.md) forklarer, hvilke regler i sandboxen der får bestemte kald til at udløse undtagelser, og hvordan koden kan tilpasses reglerne.

[Eksempler](/wasm/examples/) viser trin for trin, hvordan et komplet racersystem bygges op, mens [Ydeevne](performance.md) beskriver, hvordan scriptet kan køre hurtigt, efterhånden som det bliver større.

## Fejlfinding [#if-something-went-wrong]

[Fejlfinding](troubleshooting.md) gennemgår de fejl, der ofte opstår med det første script. Hentningen under første build kan gå i stå, kompilatoren kan melde `error CS0103` for en tilsyneladende importeret type, og kald kan udløse `WasmAccessDeniedException`. Siden beskriver også, hvordan et script kan kompilere uden at have nogen synlig virkning under kørsel.
