---
title: Verdenstilladelser
description: De ekstra tilladelser, et CVR-verdensscript kan anmode brugeren om, herunder adgang til brugerens identitet, fillager med en lagerkvote og adgang til HTTP-domæner.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Et verdensscript kan anmode om yderligere adgang med `WorldPermissions.Request(...)`, f.eks. til brugerens faktiske bruger-id, til fillager med en bestemt lagerkvote, til læsning af rå filer eller til en liste over HTTPS-domæner. Scriptet får først adgang, når brugeren har gennemgået og godkendt anmodningen på tilladelsessiden.

Spillet gemmer brugerens valg for hver verden i `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` under mappen med lokale programdata. API'et er kun tilgængeligt via verdenslinkeren, så scripts på props og avatarer kan ikke bruge det.

## Tilladelsessættet [#the-permission-set]

Gæsten bruger typen `WasmScripting.WorldPermissions` til tilladelsessættet. På værtssiden svarer `WasmScripting.WorldPermissions` til `WasmWorldPermissions`.

| Felt | Gæstens standardværdi | Virkning |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Hvis brugeren ikke har givet tilladelse, returnerer `Player.GetUserId()` værdien `Guid.Empty` som en streng, mens `GetUsername()` er tilgængelig uanset tilladelsen. |
| `FileStorageApiAllowed` | `false` | Hvis brugeren ikke har givet tilladelse, kaster hvert kald til `FileStorage` en undtagelse. |
| `FileStorageReadRawFiles` | `false` | Hvis en fil ikke findes i fillagerets eget format, kan scriptet i stedet læse den almindelige fil, som brugeren har lagt i verdenens mappe `LocalStorage`. I det nuværende klientbuild kræver det også denne tilladelse at oprette en fil. Se [Fillager](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Lagerkvote angivet i byte. |
| `HttpApiAllowed` | `false` | Værten gemmer værdien og sender den til alle abonnenter. Det nuværende klientbuild har ingen HTTP-værtsbinding. |
| `HttpAllowedDomains` | ingen | Hvis en post på listen ikke begynder med `https://`, kaster kaldet en undtagelse med fejlmeddelelsen »only https protocol is allowed in http api«. |

Tabellen viser gæstens standardværdier. Værten bruger andre startværdier, hvis der endnu ikke er gemt en tilladelsesfil for verdenen. I så fald opretter værten en ny `WasmWorldPermissions` med alle flag slået fra og en lagerkvote på 0. Det gælder, indtil brugeren godkender en anmodning.

## Behandling af anmodninger [#request-flow]

1. Når `CVRGameEventSystem.World.OnWorldLoad` udløses for en brugerskabt verden, læser `WorldPermissionsManager` tilladelserne fra `WasmPermissions.json` eller bruger det tomme tilladelsessæt, hvis der ikke er gemt en fil. Den udløser derefter `OnPermissionsChanged` og nulstiller flaget, der angiver, om der allerede er vist en anmodning i sessionen. Verdens-VM'er, der definerer `OnWorldPermissionsChanged`, får den aktuelle tilstand.
2. Scriptet anmoder om tilladelse ved at kalde `WorldPermissions.Request(permissions)`, som i verdenslinkeren er bundet til værtsfunktionen `WorldPermissions_fn_Request_1(structPtr)` i modulet `CVR`. Kun verdenslinkeren har denne binding. Værtsfunktionen læser en `WorldPermissionsMarshalStruct` fra gæstens hukommelse og konverterer den.
3. `RequestNewPermissions` åbner kun tilladelsessiden, hvis der endnu ikke er vist en anmodning i sessionen, og `IsContentsSame` viser, at de ønskede tilladelser afviger fra de gældende. Brugeren bliver derfor højst spurgt én gang pr. indlæsning af verdenen.
4. På `WasmPermissionsPage` kan brugeren slå hvert flag til eller fra og justere lagerkvoten med en skyder. Siden viser de ønskede domæner som skrivebeskyttet tekst og har både en knap til at åbne lagermappen og knappen Apply.
5. Når brugeren vælger Apply, skriver `AcceptPermissions` valgene til `WasmPermissions.json`. Hvis de gælder den verden, der er indlæst, udløser funktionen også `OnPermissionsChanged` og erstatter `CurrentPermissions`.
6. VM'en kalder den eksporterede gæstefunktion `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, hvorefter gæsten videresender hændelsen til hver scriptkomponent, der definerer `OnWorldPermissionsChanged`. Denne hændelse har kun verdens-VM'er som abonnenter.

## Skyderen til lagerkvoten [#storage-slider]

Skyderen på `WasmPermissionsPage` lader brugeren vælge mellem 46 faste kvoter fra 1 KB til 16 GB (`17179869184` byte).

## Filer på disken [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` står for den udgivne verdens id. Mappens og filernes placering er beskrevet under [Fillager](file-storage.md).

## Sammenhæng med adgangskontrol [#relation-to-access-checks]

Verdenstilladelser supplerer opdelingen i linkere og kontrollen af ejer og adgangsområde, som er beskrevet under [Tilladelser](permissions.md). Da proplinkeren ikke har nogen `FileStorage`-funktioner, kan verdenstilladelserne ikke give props eller avatarer adgang til fillageret.

## Opslag af gældende tilladelser [#reading-the-current-state]

I gæstens API ligger gældende tilladelser i `WorldPermissions.CurrentPermissions`. Lad som regel scriptet anmode om tilladelse én gang og reagere i `OnWorldPermissionsChanged`, som også kaldes én gang under indlæsningen med de gemte tilladelser.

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

## Kilde [#source]

| Type | Rolle |
|------|------|
| `WasmWorldPermissions` | Typen for tilladelsessættet på værtssiden. |
| `WorldPermissionsManager` | Læser og gemmer tilladelsessættet og viser højst én anmodning pr. session. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struct til overførsel mellem gæst og vært, som kontrollerer, at domæneposterne starter med `https://`. |
| `WasmPermissionsPage` | Tilladelsessidens brugerflade og skyderens faste værdier. |
| `WasmScripting.WorldPermissions` | API'et på gæstesiden. |

## Relaterede sider [#related]

[Tilladelser](permissions.md) beskriver de adgangskontroller, der altid gælder, mens [Fillager](file-storage.md) gennemgår det API, som tilladelserne giver adgang til. Kommunikation inden for samme instans kræver ingen verdenstilladelse og er beskrevet under [Netværk](networking.md).
