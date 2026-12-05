---
title: Kom godt i gang
description: 'Skriv, byg og kør dit første CVR WASM-script, der skriver "Hello, world!" i loggen.'
tags: [wasm, quickstart, tutorial]
sourceHash: "75bf8356393a"
---

Her bygger du dit første CVR WASM-script fra bunden. Installer CCK Wasm-pakken, tilføj en `CCKWasmProjectDescriptor` til indholdets rodobjekt, og skriv en `WasmBehaviour`, der logger "Hello, world!". Derefter bygger og uploader du indholdet. Hvis du har skrevet et Unity-script før, tager det under fem minutter.

## Det skal du bruge

Brug den Unity-version, der passer til CVR CCK, og importer pakken `CVR.CCK.Wasm` i dit projekt. Første build kræver også en internetforbindelse, fordi buildforløbet henter .NET 10 preview SDK, WASI SDK 25 og CCK WASM-modul 0.0.86 til `ChilloutVR/CVRBuildTools/` i din lokale mappe til programdata.

## Status

WASM-scripts kører allerede i spillet på grenen public-scripting, som følger den stabile udgivelse, og på public-nightly, men den CCK-version med WASM, du skal bruge til at bygge dem, er stadig i lukket test og kræver en invitation. På sigt skal systemet erstatte Lua-scripting i CVR.

## Trin 1. Opret scriptet

Vælg `Assets > Create > CVR Wasm Behavior (C#)` i Unity, og giv filen navnet `HelloWorld.cs`. Unity opretter scriptet ud fra denne skabelon.

```csharp
using UnityEngine;
using WasmScripting;

public partial class HelloWorld : WasmBehaviour
{
    void Start()  { }
    void Update() { }
}
```

Skabelonen har tre dele, du skal kende.

| Del | Betydning |
| --- | --- |
| `using WasmScripting;` | Navnerummet med `WasmBehaviour` og serialiseringsattributterne. |
| `: WasmBehaviour` | Alle scripts til WASM arver fra denne klasse, der selv arver fra `MonoBehaviour`. |
| `partial` | Påkrævet. Serialiseringsgeneratoren opretter den anden del af klassen under build. |

## Trin 2. Skriv en hilsen

Tilføj et logkald i `Start()`.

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

`Debug.Log(string)` er bundet til CVR's logsystem, så strengen vises i Unity-konsollen i Play Mode og i spillets log, når du er i spillet.

## Trin 3. Sæt scriptet på et GameObject

1. Tilføj en kube til scenen med `GameObject > 3D Object > Cube`.
2. Vælg kuben.
3. Klik på Add Component i Inspector, søg efter `HelloWorld`, og tilføj komponenten.

## Trin 4. Tilføj en projektbeskrivelse

Indholdets rodobjekt (roden for avataren, proppen eller verdenen) skal have en `CCKWasmProjectDescriptor`. Brug en prop eller en verden til din første test. I den nuværende klient udløser alle kald med adgangskontrol en undtagelse i avatarscripts. Det gælder næsten alle Unity-kald (se [Tilladelser og adgangskontrol](permissions.md#layer-2-the-script-context)). `Debug.Log` har ingen adgangskontrol, så lige netop dette eksempel virker også på en avatar. Det næste, du prøver, vil sandsynligvis udløse en undtagelse.

1. Vælg indholdets rodobjekt.
2. Vælg Add Component > ChilloutVR Editor > CCK Wasm Project Descriptor.
3. Behold standardindstillingerne. Buildprocessoren finder automatisk dine `WasmBehaviour`-komponenter.

Sørg for, at dit `HelloWorld`-spilobjekt er et underobjekt af indholdets rodobjekt.

## Trin 5. Byg indholdet

Brug den almindelige arbejdsgang i CCK. For en prop vælger du `CVRSpawnable` og klikker på Upload. For en avatar eller en verden bruger du den tilsvarende uploadknap. Under det første build viser Unity-konsollen statuslinjerne `Installing .NET SDK` og `Installing WASI SDK`. Opsætningen tager et par minutter og sker kun én gang. Derefter genbruger buildforløbet de hentede værktøjer fra cachen, og et build tager få sekunder.

Modulet gemmes som `Assets/WasmModule.wasm`, og indholdets rodobjekt får en `WasmVMAnchor`, der peger på modulet.

## Trin 6. Se loggen

Når du går ind i en instans med det indhold, du har bygget, indlæser CVR WASM-modulet og kalder `Start`. Du bør se følgende i spillets log eller i Unity-konsollen, hvis du testede i Play Mode.

```text
Hello, world!
```

## Læs videre

[Skriv et WASM-script](authoring.md) gennemgår hele arbejdsgangen, serialiseringsattributterne og felterne i projektbeskrivelsen. Under [Hændelser](events.md) kan du se, hvad dit script ellers kan reagere på, f.eks. `Update`, `OnPlayerJoined` og triggerhændelser. [Tilladelser og adgangskontrol](permissions.md) forklarer, hvorfor visse kald udløser undtagelser, og hvordan du indretter koden efter reglerne i sandboxen.

[Eksempler](/wasm/examples/) bygger trin for trin op til et komplet racersystem, og [Ydeevne](performance.md) viser, hvordan du holder dit script hurtigt, efterhånden som det vokser.

## Hvis noget gik galt

[Fejlfinding](troubleshooting.md) dækker de typiske problemer, første gang du bygger et script. Downloaden kan gå i stå, du kan få `error CS0103` for en type, der ser ud til at være importeret, et kald kan udløse `WasmAccessDeniedException`, og et script kan kompilere uden at gøre noget synligt.
