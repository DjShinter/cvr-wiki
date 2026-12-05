---
title: Verdenstilladelser
description: De ekstra tilladelser, et CVR-verdensscript kan bede brugeren om, f.eks. adgang til brugerens identitet, fillager med en lagerkvote og HTTP-domæner.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Med `WorldPermissions.Request(...)` kan dit verdensscript bede om adgang til det faktiske bruger-id, fillager med en lagerkvote, læsning af rå filer eller adgang til bestemte HTTPS-domæner. Brugeren gennemgår anmodningen på en tilladelsesside, og scriptet får først adgang efter godkendelse. Valgene gemmes pr. verden i `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` under mappen med lokale programdata. API'et findes kun i verdenslinkeren, så props og avatarer kan ikke bruge det.

## Tilladelserne

På gæstesiden er tilladelsessættet `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`), og på værtssiden er det `WasmWorldPermissions`.

| Felt | Gæstens standardværdi | Virkning |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Uden tilladelsen returnerer `Player.GetUserId()` værdien `Guid.Empty` som streng. `GetUsername()` kan altid kaldes. |
| `FileStorageApiAllowed` | `false` | Uden tilladelsen kaster alle kald til `FileStorage` en undtagelse. |
| `FileStorageReadRawFiles` | `false` | Gør det muligt også at læse almindelige filer, som brugeren har lagt i verdens mappe `LocalStorage`. I det nuværende klientbuild kræves tilladelsen også for at oprette en fil. Se [Fillager](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Kvoten i byte. |
| `HttpApiAllowed` | `false` | Gemmes og sendes til alle abonnenter. Der er ingen HTTP-værtsbinding i dette build. |
| `HttpAllowedDomains` | ingen | Hvert domæne skal starte med `https://`. Ellers kaster anmodningen en undtagelse med beskeden "only https protocol is allowed in http api". |

Værtens startværdier er anderledes end gæstens standardværdier i tabellen. Hvis verdenen ikke har nogen gemt tilladelsesfil, starter værten med en ny `WasmWorldPermissions`. Alle flag er slået fra, og lagerkvoten er 0, indtil brugeren godkender en anmodning.

## Sådan behandles en anmodning

1. Når `CVRGameEventSystem.World.OnWorldLoad` udløses for en brugerskabt verden, indlæser `WorldPermissionsManager` filen `WasmPermissions.json` eller bruger de tomme standardindstillinger. Den udløser `OnPermissionsChanged` og nulstiller flaget for, om der allerede er vist en anmodning i sessionen. Verdens-VM'er, der definerer `OnWorldPermissionsChanged`, modtager den aktuelle tilstand.
2. Scriptet beder om tilladelse med `WorldPermissions.Request(permissions)`. Kaldet går til værtsfunktionen `WorldPermissions_fn_Request_1(structPtr)` i modulet `CVR`, som kun er bundet i verdenslinkeren. Funktionen læser en `WorldPermissionsMarshalStruct` fra gæstens hukommelse og konverterer den.
3. `RequestNewPermissions` åbner kun siden, hvis brugeren endnu ikke er blevet spurgt i denne session, og anmodningen afviger fra det gældende tilladelsessæt (`IsContentsSame`). Brugeren ser derfor højst én anmodning, hver gang verdenen indlæses.
4. På `WasmPermissionsPage` kan brugeren slå hvert flag til eller fra og ændre lagerkvoten med en skyder. De ønskede domæner vises som skrivebeskyttet tekst. En knap åbner lagermappen, og Apply gemmer valgene.
5. Når brugeren trykker på Apply, skriver `AcceptPermissions` til `WasmPermissions.json`. Hvis tilladelserne gælder den verden, der er indlæst nu, udløser funktionen `OnPermissionsChanged` og erstatter `CurrentPermissions`.
6. VM'en kalder den eksporterede gæstefunktion `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, og gæsten sender hændelsen videre til alle scriptkomponenter, der definerer `OnWorldPermissionsChanged`. Kun verdens-VM'er abonnerer på hændelsen.

## Skyderen til lagerkvoten

Skyderen i `WasmPermissionsPage` har 46 faste trin fra 1 KB til 16 GB (`17179869184` byte).

## Filer på disken

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` er id'et for den udgivne verden. Se, hvordan lageret er organiseret, under [Fillager](file-storage.md).

## Sammenhæng med adgangskontrol

Verdenstilladelser gælder oven i opdelingen i linkere og de kontroller af ejer og adgangsområde, som er beskrevet under [Tilladelser](permissions.md). Fillager er forbeholdt verdener, fordi proplinkeren ikke indeholder nogen `FileStorage`-funktioner.

## Læs de gældende tilladelser

Gæstens API giver dig det gældende tilladelsessæt i `WorldPermissions.CurrentPermissions`. Bed normalt om tilladelse én gang, og reagér i `OnWorldPermissionsChanged`. Hændelsen udløses også én gang under indlæsning med de gemte tilladelser.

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

## Kilde

| Type | Rolle |
|------|------|
| `WasmWorldPermissions` | Værtens tilladelsessæt. |
| `WorldPermissionsManager` | Indlæser og gemmer tilladelser og viser højst én anmodning pr. session. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struct til overførsel mellem gæst og vært. Kontrollerer `https://`. |
| `WasmPermissionsPage` | Brugerfladen og skyderens faste trin. |
| `WasmScripting.WorldPermissions` | Gæstens API. |

## Se også

[Tilladelser](permissions.md) gennemgår de kontroller, der altid gælder. [Fillager](file-storage.md) beskriver det API, som tilladelserne giver adgang til. [Netværk](networking.md) inden for samme instans kræver ingen verdenstilladelse.
