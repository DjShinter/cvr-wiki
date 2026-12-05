---
title: Wereldrechten
description: Welke extra rechten een CVR-wereldscript kan vragen, bijvoorbeeld voor de gebruikersidentiteit, bestandsopslag, een opslagquotum of HTTP-domeinen.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Een wereldscript heeft voor sommige handelingen toestemming van de gebruiker nodig. Met `WorldPermissions.Request(...)` vraagt het script toegang tot de echte gebruikers-ID, bestandsopslag met een opslagquotum, het lezen van ruwe bestanden of een lijst met HTTPS-domeinen. De gebruiker beoordeelt de aanvraag op een pagina voor wereldrechten. Het spel bewaart de keuzes per wereld in `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` in de map voor lokale toepassingsgegevens. De API zit alleen in de wereldlinker. Daardoor kunnen props en avatars hem niet gebruiken.

## De set wereldrechten

In de gastmodule is de set `WasmScripting.WorldPermissions` (`WasmScripting.WorldPermissions`), op de host is het `WasmWorldPermissions`.

| Veld | Standaardwaarde in de gastmodule | Effect |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Zonder dit recht geeft `Player.GetUserId()` de waarde `Guid.Empty` terug als tekenreeks. Voor `GetUsername()` is geen toestemming nodig. |
| `FileStorageApiAllowed` | `false` | Zonder dit recht leidt elke aanroep van `FileStorage` tot een uitzondering. |
| `FileStorageReadRawFiles` | `false` | Bij het lezen kan het spel terugvallen op gewone bestanden die de gebruiker in de map `LocalStorage` van de wereld heeft gezet. In de huidige build heb je dit recht ook nodig om een nieuw bestand aan te maken. Zie [Bestandsopslag](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Opslagquotum in bytes. |
| `HttpApiAllowed` | `false` | De host slaat deze instelling op en geeft hem door via een broadcast. Deze build heeft geen HTTP-hostbinding. |
| `HttpAllowedDomains` | geen | Elke vermelding moet beginnen met `https://`. Anders geeft de aanvraag de uitzondering "only https protocol is allowed in http api". |

De waarden in de tabel zijn de standaardwaarden van de gastmodule. Voor een wereld zonder opgeslagen rechtenbestand begint de host met een nieuwe `WasmWorldPermissions`. Daarin staan alle vlaggen uit en is het opslagquotum 0 totdat de gebruiker een aanvraag toepast.

## Verloop van een aanvraag

1. Wereld laden. Bij `CVRGameEventSystem.World.OnWorldLoad` voor een wereld die door een gebruiker is gemaakt, laadt `WorldPermissionsManager` het bestand `WasmPermissions.json` of gebruikt hij de lege standaardset. Daarna activeert hij `OnPermissionsChanged` en zet hij de vlag terug die bijhoudt of deze sessie al een aanvraag is getoond. Wereld-VM's die `OnWorldPermissionsChanged` definiëren, krijgen de huidige toestand.
2. Aanvragen. Het script roept `WorldPermissions.Request(permissions)` aan. Dit is de hostfunctie `WorldPermissions_fn_Request_1(structPtr)` in module `CVR`, die alleen in de wereldlinker is gebonden. De functie leest een `WorldPermissionsMarshalStruct` uit het gastgeheugen en zet die om.
3. Vergelijken. `RequestNewPermissions` opent de pagina alleen als er in deze sessie nog geen aanvraag is getoond en de gevraagde set afwijkt van de huidige set (`IsContentsSame`). Per keer dat je een wereld laadt, kan die dus hooguit één aanvraag tonen.
4. Beoordelen. `WasmPermissionsPage` toont voor elke vlag een schakelaar, een schuifregelaar voor het opslagquotum, de gevraagde domeinen als tekst die je niet kunt bewerken, een knop die de opslagmap opent en de knop Apply.
5. Opslaan. Wanneer je op Apply klikt, schrijft `AcceptPermissions` het bestand `WasmPermissions.json`. Als de opgeslagen rechten bij de huidige wereld horen, activeert de functie `OnPermissionsChanged` en vervangt ze `CurrentPermissions`.
6. Doorgeven. De VM roept de gastexport `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)` aan. De gastmodule geeft de gebeurtenis door aan elke behaviour die `OnWorldPermissionsChanged` definieert. Alleen wereld-VM's abonneren zich op de gebeurtenis.

## Schuifregelaar voor het opslagquotum

De schuifregelaar in `WasmPermissionsPage` heeft 46 vaste standen van 1 KB tot 16 GB (`17179869184` bytes).

## Bestanden op schijf

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` is de ID van de gepubliceerde wereld. In [Bestandsopslag](file-storage.md) lees je hoe de opslag is ingedeeld.

## Verband met toegangscontroles

Wereldrechten komen boven op de scheiding tussen de linkers en de controles op eigenaar en scope die in [Rechten](permissions.md) staan beschreven. Een prop of avatar kan via deze rechten geen bestandsopslag krijgen, want de proplinker heeft geen `FileStorage`-functies.

## De huidige rechten uitlezen

In de gastmodule lees je de huidige set uit met `WorldPermissions.CurrentPermissions`. Vraag de rechten doorgaans één keer aan en reageer in `OnWorldPermissionsChanged`. Die gebeurtenis gaat ook één keer af bij het laden en geeft dan de opgeslagen toestand door.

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

## Bron

| Type | Rol |
|------|------|
| `WasmWorldPermissions` | Set wereldrechten op de host. |
| `WorldPermissionsManager` | Laadt en bewaart de rechten en toont hooguit één aanvraag per sessie. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struct voor gegevensuitwisseling tussen gastmodule en host, met de controle op `https://`. |
| `WasmPermissionsPage` | De interface en de vaste standen van de schuifregelaar. |
| `WasmScripting.WorldPermissions` | API van de gastmodule. |

## Zie ook

[Rechten](permissions.md) behandelt de controles die altijd gelden. [Bestandsopslag](file-storage.md) beschrijft de API die je met deze wereldrechten beschikbaar maakt. Voor [Netwerkcommunicatie](networking.md) binnen een instantie heb je geen wereldrechten nodig.
