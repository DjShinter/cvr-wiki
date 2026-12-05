---
title: Världsbehörigheter
description: Vilka extra behörigheter ett världsskript i CVR kan be användaren om, till exempel åtkomst till användarens identitet, fillagring, lagringskvot och HTTP-domäner.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Vissa funktioner i världsskript kräver att användaren först ger sitt godkännande. Med `WorldPermissions.Request(...)` kan skriptet be om åtkomst till användarens faktiska ID, fillagring med en viss lagringskvot, läsning av råfiler eller åtkomst till en lista över HTTPS-domäner. Användaren granskar begäran på en behörighetssida. Valen sparas per värld i `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` under mappen för lokala programdata. API:t finns bara i världslänkaren, så det kan inte användas av props eller avatarer.

## Behörigheterna

I modulen heter typen `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`). På värdsidan heter den `WasmWorldPermissions`.

| Fält | Standardvärde i modulen | Effekt |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Utan behörigheten returnerar `Player.GetUserId()` värdet `Guid.Empty` som en sträng. `GetUsername()` kan alltid anropas utan den här behörigheten. |
| `FileStorageApiAllowed` | `false` | Utan behörigheten kastar varje anrop till `FileStorage` ett undantag. |
| `FileStorageReadRawFiles` | `false` | Gör att en läsning även kan hitta vanliga filer som användaren lagt i världens mapp `LocalStorage`. I det aktuella spelbygget krävs behörigheten även för att skapa en ny fil. Se [Fillagring](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Lagringskvot i byte. |
| `HttpApiAllowed` | `false` | Sparas och skickas ut. Det här bygget saknar värdbindning för HTTP. |
| `HttpAllowedDomains` | inga | Varje post måste börja med `https://`. Annars kastar begäran ett undantag med meddelandet "only https protocol is allowed in http api". |

Värden har andra startvärden än modulen. När en värld saknar en sparad fil börjar värden med en ny `WasmWorldPermissions`. Där är alla flaggor av och lagringskvoten är 0 tills användaren tillämpar sina val.

## Så behandlas en begäran

1. När en användarskapad värld laddas utlöses `CVRGameEventSystem.World.OnWorldLoad`. Då läser `WorldPermissionsManager` in `WasmPermissions.json` eller använder tomma standardinställningar, utlöser `OnPermissionsChanged` och återställer flaggan som begränsar antalet förfrågningar per session. Världens VM:er som definierar `OnWorldPermissionsChanged` får det aktuella tillståndet.
2. Skriptet begär behörigheter med `WorldPermissions.Request(permissions)`. Det är värdfunktionen `WorldPermissions_fn_Request_1(structPtr)` i modulen `CVR`, som bara är bunden i världslänkaren. Funktionen läser en `WorldPermissionsMarshalStruct` från modulens minne och konverterar den.
3. `RequestNewPermissions` jämför begäran med de aktuella behörigheterna (`IsContentsSame`). Sidan öppnas bara om de skiljer sig åt och ingen förfrågan redan har visats under sessionen. Världen kan därför visa högst en förfrågan varje gång den laddas.
4. Granska begäran i `WasmPermissionsPage`. Där finns ett reglage för lagringskvoten, en av/på-knapp för varje flagga, en skrivskyddad lista över de begärda domänerna, en knapp som öppnar lagringsmappen och knappen Apply.
5. När du väljer Apply skriver `AcceptPermissions` filen `WasmPermissions.json`. Om behörigheterna gäller världen du befinner dig i utlöser den också `OnPermissionsChanged` och ersätter `CurrentPermissions`.
6. VM:n skickar ut ändringen genom att anropa modulens export `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. Modulen vidarebefordrar den till varje skriptkomponent som definierar `OnWorldPermissionsChanged`. Bara världars VM:er prenumererar på händelsen.

## Reglaget för lagringskvoten

Reglaget i `WasmPermissionsPage` har 46 fasta lägen mellan 1 KB och 16 GB (`17179869184` byte).

## Filer på disk

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` är den publicerade världens ID. I [Fillagring](file-storage.md) beskrivs hur filerna är ordnade.

## Förhållandet till åtkomstkontrollerna

Världsbehörigheter gäller utöver uppdelningen mellan länkarna och kontrollerna av ägarkontext och åtkomstomfång som beskrivs i [Behörigheter](permissions.md). De kan inte ge en prop eller avatar tillgång till fillagring, eftersom prop-länkaren saknar alla `FileStorage`-funktioner.

## Läs av aktuella behörigheter

Modulens API ger dig de aktuella behörigheterna via `WorldPermissions.CurrentPermissions`. Begär behörigheter en gång och hantera ändringar i `OnWorldPermissionsChanged`. Händelsen körs också när världen laddas och ger dig de sparade behörigheterna.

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

## Källa

| Typ | Roll |
|------|------|
| `WasmWorldPermissions` | Värdens uppsättning behörigheter. |
| `WorldPermissionsManager` | Läser och sparar behörigheterna och visar högst en förfrågan per session. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struktur för överföring mellan modulen och värden, med kontroll av `https://`. |
| `WasmPermissionsPage` | Gränssnittet och reglagets fasta lägen. |
| `WasmScripting.WorldPermissions` | Modulens API. |

## Relaterat

I [Behörigheter](permissions.md) finns kontrollerna som alltid gäller. [Fillagring](file-storage.md) beskriver API:t som de här behörigheterna ger åtkomst till. [Nätverk](networking.md) inom samma instans kräver ingen världsbehörighet.
