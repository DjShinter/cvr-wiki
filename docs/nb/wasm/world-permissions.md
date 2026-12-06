---
title: Verdenstillatelser
description: Tilleggstillatelser som verdensskript i CVR kan be brukeren om, blant annet tilgang til bruker-ID og HTTP-domener samt fillagring med en lagringskvote.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Med `WorldPermissions.Request(...)` kan et verdensskript be om å få lese den faktiske bruker-ID-en, lagre filer innenfor en lagringskvote, lese råfiler eller få tilgang til HTTPS-domener som skriptet oppgir i en liste. Skriptet må ha brukerens samtykke, og brukeren går gjennom forespørselen på en egen tillatelsesside. Spillet lagrer valgene for hver verden i `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` under mappen for lokale programdata. Fordi bare verdenslenkeren har dette API-et, kan propper og avatarer ikke bruke det.

## Tillatelser og standardverdier [#the-permission-set]

Gjesten bruker typen `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`) til å angi tillatelsene, mens verten bruker `WasmWorldPermissions`.

| Felt | Standardverdi på gjestesiden | Virkning |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Hvis tillatelsen mangler, returnerer `Player.GetUserId()` verdien `Guid.Empty` som en streng. Kall til `GetUsername()` krever ingen tillatelse. |
| `FileStorageApiAllowed` | `false` | Alle kall til `FileStorage` kaster et unntak hvis brukeren ikke har gitt tillatelsen. |
| `FileStorageReadRawFiles` | `false` | Lar skriptet lese vanlige filer brukeren har lagt i verdenens `LocalStorage`-mappe, hvis filen ikke finnes blant skriptets egne lagrede filer. I gjeldende spillbuild må skriptet også ha tillatelsen for å opprette en fil. Se [Fillagring](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Øvre grense for fillagring, angitt i byte. |
| `HttpApiAllowed` | `false` | Spillet lagrer verdien og sender den ut, men gjeldende spillbuild har ingen vertsbinding for HTTP. |
| `HttpAllowedDomains` | ingen | Hvis en oppføring ikke begynner med `https://`, kaster forespørselen et unntak med meldingen «only https protocol is allowed in http api». |

Verten starter med andre verdier enn gjesten. Hvis det ikke finnes en lagret tillatelsesfil for verdenen, bruker verten en ny `WasmWorldPermissions` med alle flagg slått av og en lagringskvote på 0 fram til brukeren godkjenner valgene i en forespørsel.

## Behandling av en forespørsel [#request-flow]

1. Start med å laste inn en brukerskapt verden. Ved `CVRGameEventSystem.World.OnWorldLoad` leser `WorldPermissionsManager` tillatelsene fra `WasmPermissions.json` eller bruker det tomme standardoppsettet. Deretter utløser den `OnPermissionsChanged` og nullstiller flagget som angir om spillet allerede har vist en forespørsel i økten. De virtuelle maskinene i verdenen får gjeldende tillatelser hvis de definerer `OnWorldPermissionsChanged`.
2. Be om tillatelser fra skriptet med `WorldPermissions.Request(permissions)`. Kallet går til vertsfunksjonen `WorldPermissions_fn_Request_1(structPtr)` i modulen `CVR`. Funksjonen har bare binding i verdenslenkeren og leser en `WorldPermissionsMarshalStruct` fra gjesteminnet før den konverterer strukturen.
3. Se etter om tillatelsessiden åpnes. `RequestNewPermissions` åpner den bare hvis spillet ennå ikke har vist en forespørsel i økten og skriptet ber om andre tillatelser enn de gjeldende (`IsContentsSame`). En verden kan dermed få spillet til å vise høyst én forespørsel per innlasting.
4. Gå gjennom forespørselen på `WasmPermissionsPage`, der hvert flagg har sin egen av/på-bryter og lagringskvoten har en glidebryter. Siden viser domenene skriptet ber om, som skrivebeskyttet tekst og har en knapp som åpner lagringsmappen, i tillegg til knappen Apply.
5. Velg Apply for å lagre. `AcceptPermissions` skriver valgene til `WasmPermissions.json`. Hvis valgene gjelder verdenen som er lastet inn, utløser metoden `OnPermissionsChanged` og erstatter `CurrentPermissions`.
6. Følg endringen videre til skriptkomponentene. Når den virtuelle maskinen kaller gjesteeksporten `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`, sender gjesten hendelsen videre til alle skriptkomponentene som definerer `OnWorldPermissionsChanged`. Bare virtuelle maskiner for verdener abonnerer på hendelsen.

## Innstilling av lagringskvoten [#storage-slider]

Glidebryteren i `WasmPermissionsPage` lar brukeren velge mellom 46 faste verdier for lagringskvoten, fra 1 KB til 16 GB (`17179869184` byte).

## Fillagring på disk [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` viser til den publiserte verdenens ID. Du finner en beskrivelse av mappestrukturen i [Fillagring](file-storage.md).

## Samspill med øvrig tilgangskontroll [#relation-to-access-checks]

Verdenstillatelsene kommer i tillegg til skillet mellom lenkerne og kontrollene av eierkontekst og tilgangsområde i [Tillatelser og tilgangskontroll](permissions.md). Selv med en tillatelse kan verken propper eller avatarer bruke fillagring, fordi proplenkeren ikke har noen `FileStorage`-funksjoner.

## Gjeldende tillatelser i skriptet [#reading-the-current-state]

Gjeste-API-et gir tilgang til gjeldende tillatelser gjennom `WorldPermissions.CurrentPermissions`. La som regel skriptet be om tillatelsene én gang og håndtere endringer i `OnWorldPermissionsChanged`. Hendelsen utløses også én gang ved innlasting, slik at skriptet kan ta i bruk de lagrede tillatelsene.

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
| `WasmWorldPermissions` | Samler tillatelsene på vertssiden. |
| `WorldPermissionsManager` | Laster inn og lagrer tillatelsene og begrenser visningen til én forespørsel per økt. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struktur for overføring mellom gjest og vert, med kontroll av prefikset `https://`. |
| `WasmPermissionsPage` | Tillatelsessiden med de faste trinnene på glidebryteren. |
| `WasmScripting.WorldPermissions` | API-et for tillatelser på gjestesiden. |

## Relatert dokumentasjon [#related]

Kontrollene som alltid gjelder, er beskrevet i [Tillatelser og tilgangskontroll](permissions.md), mens [Fillagring](file-storage.md) tar for seg API-et som blir tilgjengelig når brukeren gir tillatelse. [Nettverk](networking.md) innenfor samme instans krever ingen verdenstillatelse.
