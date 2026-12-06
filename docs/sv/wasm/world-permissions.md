---
title: Världsbehörigheter
description: Extra behörigheter som ett världsskript i CVR kan begära av användaren, till exempel åtkomst till användarens identitet, fillagring med lagringskvot och åtkomst till HTTP-domäner.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Ett världsskript behöver användarens godkännande för vissa funktioner. Med `WorldPermissions.Request(...)` begär skriptet åtkomst till användarens faktiska ID, fillagring med en angiven lagringskvot, läsning av råfiler eller åtkomst till de HTTPS-domäner som anges i begäran. Användaren granskar begäran på en behörighetssida, och valen sparas för respektive värld i `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` under mappen för lokala programdata. Eftersom API:t bara finns i världslänkaren kan det inte användas från props eller avatarer.

## Behörigheter och standardvärden [#the-permission-set]

Tabellen visar vilka behörigheter som ingår i modulens typ `WasmScripting.WorldPermissions` och vilka standardvärden de har. På värdsidan motsvaras `WasmScripting.WorldPermissions` av typen `WasmWorldPermissions`.

| Fält | Standardvärde i modulen | Effekt |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Om behörigheten saknas returnerar `Player.GetUserId()` värdet `Guid.Empty` i strängform. Anrop till `GetUsername()` kräver aldrig den här behörigheten. |
| `FileStorageApiAllowed` | `false` | Varje anrop till `FileStorage` kastar ett undantag om behörigheten saknas. |
| `FileStorageReadRawFiles` | `false` | Om en läsning inte hittar den lagrade filen får den söka vidare bland vanliga filer som användaren har lagt i världens mapp `LocalStorage`. I den aktuella spelbuilden krävs behörigheten också för att skapa en ny fil. Se [Fillagring](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Anger lagringskvoten i byte. |
| `HttpApiAllowed` | `false` | Värdet sparas och sänds ut, men den aktuella spelbuilden saknar värdbindning för HTTP. |
| `HttpAllowedDomains` | inga | Om någon post inte börjar med `https://` kastar begäran ett undantag med meddelandet "only https protocol is allowed in http api". |

För en värld som saknar en sparad behörighetsfil börjar värden med en ny `WasmWorldPermissions`, vars startvärden skiljer sig från modulens. Alla flaggor är avstängda och lagringskvoten är 0 tills användaren bekräftar en begäran med Apply.

## Behandling av en begäran [#request-flow]

1. När en användarskapad värld läses in utlöses `CVRGameEventSystem.World.OnWorldLoad`. Då läser `WorldPermissionsManager` in `WasmPermissions.json` eller använder tomma standardvärden om filen saknas. Därefter utlöser den `OnPermissionsChanged` och återställer flaggan som begränsar visningen till en begäran per session. De av världens virtuella maskiner (VM:er) som definierar `OnWorldPermissionsChanged` får de aktuella behörigheterna.
2. Anropa `WorldPermissions.Request(permissions)` från skriptet. Anropet går till värdfunktionen `WorldPermissions_fn_Request_1(structPtr)` i modulen `CVR`, som bara har en bindning i världslänkaren. Funktionen läser en `WorldPermissionsMarshalStruct` ur modulens minne och konverterar strukturen.
3. `RequestNewPermissions` öppnar sidan bara om ingen begäran redan har visats under sessionen och de begärda behörigheterna skiljer sig från de aktuella enligt jämförelsen med `IsContentsSame`. Varje gång en värld läses in kan den alltså visa högst en begäran.
4. Granska begäran i `WasmPermissionsPage`. Sidan visar en av/på-knapp för varje flagga, ett reglage för lagringskvoten och de begärda domänerna som skrivskyddad text. Där finns också en knapp för att öppna lagringsmappen och knappen Apply.
5. Välj Apply för att låta `AcceptPermissions` skriva filen `WasmPermissions.json`. Om de sparade behörigheterna gäller den aktuella världen utlöser funktionen även `OnPermissionsChanged` och ersätter `CurrentPermissions`.
6. Den virtuella maskinen sänder ut ändringen genom att anropa modulens export `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. Modulen förmedlar då ändringen till alla skriptkomponenter som definierar `OnWorldPermissionsChanged`. Bara världarnas VM:er prenumererar på händelsen.

## Reglaget för lagringskvoten [#storage-slider]

I `WasmPermissionsPage` kan lagringskvoten ställas in på något av 46 fasta värden, från 1 KB till 16 GB (`17179869184` byte).

## Filer på disk [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

I sökvägen står `{worldId}` för den publicerade världens ID. Hur lagringen är ordnad beskrivs i [Fillagring](file-storage.md).

## Världsbehörigheter och åtkomstkontroller [#relation-to-access-checks]

Världsbehörigheterna gäller utöver uppdelningen mellan världslänkaren och proplänkaren samt de kontroller av ägarkontext och åtkomstomfång som beskrivs i [Behörigheter](permissions.md). Eftersom proplänkaren helt saknar funktioner för `FileStorage` kan en världsbehörighet inte ge props eller avatarer åtkomst till fillagring.

## Avläsning av aktuella behörigheter [#reading-the-current-state]

Skriptet läser av de aktuella behörigheterna via `WorldPermissions.CurrentPermissions` i modulens API. Vanligen räcker det att begära behörigheter en gång och hantera ändringar i `OnWorldPermissionsChanged`, som också utlöses en gång med de sparade behörigheterna när världen läses in.

```csharp
using WasmScripting;

public partial class SaveSystem : WasmBehaviour
{
    void Start()
    {
        WorldPermissions.Request(new WorldPermissions {
            FileStorageApiAllowed = true,
            FileStorageReadRawFiles = true,
            FileStorageStorageLimit = 1024 * 1024,
        });
    }

    void OnWorldPermissionsChanged()
    {
        if (WorldPermissions.CurrentPermissions.FileStorageApiAllowed) LoadGame();
    }

    void LoadGame() { }
}
```

## Källa [#source]

| Typ | Roll |
|------|------|
| `WasmWorldPermissions` | Typen som värden använder för behörigheterna. |
| `WorldPermissionsManager` | Läser in och sparar behörigheterna samt ser till att högst en begäran visas per session. |
| `WorldPermissionsBindings` | Bindning för `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struktur som överför behörigheterna mellan modulen och värden och kontrollerar prefixet `https://`. |
| `WasmPermissionsPage` | Behörighetssidans gränssnitt, inklusive de fasta värdena för lagringsreglaget. |
| `WasmScripting.WorldPermissions` | API:t för behörigheter i WASM-modulen. |

## Vidare läsning [#related]

[Behörigheter](permissions.md) beskriver de kontroller som alltid gäller, och [Fillagring](file-storage.md) beskriver API:t som världsbehörigheterna ger tillgång till. [Nätverksanrop](networking.md) inom samma instans kräver ingen världsbehörighet.
