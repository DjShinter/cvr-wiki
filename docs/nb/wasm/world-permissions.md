---
title: Verdenstillatelser
description: Ekstra tillatelser et verdensskript i CVR kan be brukeren om, for eksempel tilgang til brukeridentitet, fillagring, en lagringskvote og HTTP-domener.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Et verdensskript trenger brukerens samtykke for å få tilgang til den faktiske bruker-ID-en, fillagring med en lagringskvote, lesing av råfiler eller en liste over HTTPS-domener. Skriptet ber om tilgang med `WorldPermissions.Request(...)`, og brukeren går gjennom forespørselen på en tillatelsesside. Valgene lagres per verden i `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` under mappen med lokale programdata. API-et finnes bare i verdenslenkeren, så rekvisitter og avatarer kan ikke bruke det.

## Tillatelsesfeltene

Hos gjesten ligger tillatelsene i `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`), og hos verten ligger de i `WasmWorldPermissions`.

| Felt | Standardverdi hos gjesten | Virkning |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Uten tillatelsen returnerer `Player.GetUserId()` verdien `Guid.Empty` som en tekststreng. `GetUsername()` krever ingen tillatelse. |
| `FileStorageApiAllowed` | `false` | Uten tillatelsen kaster alle kall til `FileStorage` et unntak. |
| `FileStorageReadRawFiles` | `false` | Ved lesing kan skriptet også finne vanlige filer som brukeren har lagt i verdens `LocalStorage`-mappe. I det gjeldende spillbygget trengs tillatelsen også for å opprette en ny fil. Se [Fillagring](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Lagringskvote i byte. |
| `HttpApiAllowed` | `false` | Verdien lagres og sendes videre. Dette spillbygget har ingen vertsbinding for HTTP. |
| `HttpAllowedDomains` | ingen | Hver oppføring må begynne med `https://`. Ellers kaster forespørselen et unntak med meldingen "only https protocol is allowed in http api". |

Verten har egne startverdier. Hvis verdenen mangler en lagret fil, bruker verten en ny `WasmWorldPermissions` der alle flagg er av og lagringskvoten er 0 fram til brukeren tar i bruk valgene i forespørselen.

## Slik behandles en forespørsel

1. Når en brukerskapt verden lastes inn, utløses `CVRGameEventSystem.World.OnWorldLoad`. `WorldPermissionsManager` leser `WasmPermissions.json` eller bruker de tomme standardverdiene, utløser `OnPermissionsChanged` og nullstiller flagget som begrenser forespørselen til én gang per økt. De virtuelle maskinene i verdenen som definerer `OnWorldPermissionsChanged`, får gjeldende tilstand.
2. Skriptet kaller `WorldPermissions.Request(permissions)`. Kallet går til vertsfunksjonen `WorldPermissions_fn_Request_1(structPtr)` i modulen `CVR`, som bare har en binding i verdenslenkeren. Funksjonen leser en `WorldPermissionsMarshalStruct` fra gjesteminnet og konverterer den.
3. `RequestNewPermissions` åpner tillatelsessiden bare hvis ingen forespørsel er vist i denne økten og de forespurte tillatelsene avviker fra de gjeldende (`IsContentsSame`). En verden kan dermed vise høyst én forespørsel hver gang den lastes inn.
4. `WasmPermissionsPage` viser en av/på-bryter for hvert flagg, en glidebryter for lagringskvoten, de forespurte domenene som skrivebeskyttet tekst, en knapp som åpner lagringsmappen, og Apply-knappen.
5. Når brukeren trykker på Apply, skriver `AcceptPermissions` til `WasmPermissions.json`. Hvis tillatelsene ble lagret for verdenen som er lastet inn, utløser metoden `OnPermissionsChanged` og erstatter `CurrentPermissions`.
6. Den virtuelle maskinen kaller gjesteeksporten `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. Gjesten sender hendelsen videre til hver skriptkomponent som definerer `OnWorldPermissionsChanged`. Bare virtuelle maskiner for verdener abonnerer.

## Glidebryteren for lagringskvoten

Glidebryteren i `WasmPermissionsPage` har 46 faste trinn fra 1 KB til 16 GB (`17179869184` byte).

## Filer på disken

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` er ID-en til den publiserte verdenen. [Fillagring](file-storage.md) beskriver hvordan filene er organisert.

## Forholdet til tilgangskontroll

Verdenstillatelser kommer i tillegg til skillet mellom lenkerne og sjekkene av eierkontekst og tilgangsområde som er beskrevet i [Tillatelser og tilgangskontroll](permissions.md). Tillatelsene kan ikke gi en rekvisitt eller avatar tilgang til fillagring, fordi rekvisittlenkeren mangler alle `FileStorage`-funksjonene.

## Les gjeldende tillatelser

I gjestens API finner du gjeldende tillatelser i `WorldPermissions.CurrentPermissions`. Vanligvis ber du om tillatelsene én gang og håndterer svaret i `OnWorldPermissionsChanged`. Hendelsen utløses også én gang ved innlasting, med de lagrede tillatelsene.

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
| `WasmWorldPermissions` | Tillatelsene hos verten. |
| `WorldPermissionsManager` | Leser og lagrer tillatelsene og viser høyst én forespørsel per økt. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struktur som sendes mellom gjest og vert, med kontroll av `https://`. |
| `WasmPermissionsPage` | Grensesnittet og trinnene på glidebryteren. |
| `WasmScripting.WorldPermissions` | Gjeste-API. |

## Se også

[Tillatelser og tilgangskontroll](permissions.md) beskriver kontrollene som alltid gjelder. [Fillagring](file-storage.md) beskriver API-et disse tillatelsene gir tilgang til. [Nettverkstrafikk](networking.md) innenfor samme instans krever ingen verdenstillatelse.
