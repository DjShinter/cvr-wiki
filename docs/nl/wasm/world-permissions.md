---
title: Wereldrechten
description: Extra rechten die een CVR-wereldscript kan aanvragen voor onder meer gebruikersidentiteit, bestandsopslag, een opslagquotum en HTTP-domeinen.
tags: [wasm, permissions, world]
source: "WasmScripting.WorldPermissionsManager (Assembly-CSharp.dll)"
sourceHash: "8ccc267f9785"
---

Een wereldscript mag bepaalde handelingen pas uitvoeren nadat de gebruiker toestemming heeft gegeven. Via `WorldPermissions.Request(...)` kan het script vragen om toegang tot de werkelijke gebruikers-ID, om bestandsopslag met een opgegeven opslagquotum, om leestoegang tot ruwe bestanden of om toegang tot een lijst met HTTPS-domeinen. De gebruiker beoordeelt de aanvraag op de pagina voor wereldrechten, waarna het spel de keuzes per wereld bewaart in `ChilloutVR/WorldData/{worldId}/WasmPermissions.json` onder de map voor lokale toepassingsgegevens. De API is alleen beschikbaar via de wereldlinker, waardoor props en avatars die niet kunnen gebruiken.

## Beschikbare wereldrechten [#the-permission-set]

De gastmodule gebruikt het type `WasmScripting.WorldPermissions` voor de set wereldrechten. Op de host komt `WasmScripting.WorldPermissions` overeen met `WasmWorldPermissions`.

| Veld | Standaardwaarde in de gastmodule | Effect |
| --- | --- | --- |
| `AccessUserIdentity` | `false` | Zolang dit recht ontbreekt, geeft `Player.GetUserId()` de waarde `Guid.Empty` terug als tekenreeks. `GetUsername()` is ook zonder dit recht beschikbaar. |
| `FileStorageApiAllowed` | `false` | Elke aanroep van `FileStorage` geeft een uitzondering zolang dit recht ontbreekt. |
| `FileStorageReadRawFiles` | `false` | Bij het lezen mag het spel met dit recht terugvallen op gewone bestanden die de gebruiker in de map `LocalStorage` van de wereld heeft geplaatst. In de huidige build is dit recht ook vereist om een nieuw bestand aan te maken. Zie [Bestandsopslag](file-storage.md#differences-in-the-current-game-build). |
| `FileStorageStorageLimit` | `4194304` (4 MB) | Het opslagquotum, uitgedrukt in bytes. |
| `HttpApiAllowed` | `false` | De host slaat de instelling op en verspreidt de waarde via een broadcast. Deze build bevat geen HTTP-hostbinding. |
| `HttpAllowedDomains` | geen | Begint een vermelding niet met `https://`, dan leidt de aanvraag tot de uitzondering "only https protocol is allowed in http api". |

De tabel geeft de standaardwaarden van de gastmodule weer, terwijl de host voor een wereld zonder opgeslagen rechtenbestand een nieuwe `WasmWorldPermissions` gebruikt. Daarin zijn alle vlaggen uitgeschakeld en blijft het opslagquotum 0 totdat de gebruiker de aangevraagde rechten toepast.

## Verloop van een aanvraag [#request-flow]

1. Laad bij `CVRGameEventSystem.World.OnWorldLoad` voor een door een gebruiker gemaakte wereld via `WorldPermissionsManager` het bestand `WasmPermissions.json`, of gebruik de lege standaardset als er geen bestand is. Activeer vervolgens `OnPermissionsChanged` en zet de vlag terug die bijhoudt of er deze sessie al een aanvraag is getoond. Wereld-VM's met een definitie voor `OnWorldPermissionsChanged` ontvangen de huidige rechten.
2. Roep vanuit het script `WorldPermissions.Request(permissions)` aan. De aanroep komt uit bij de hostfunctie `WorldPermissions_fn_Request_1(structPtr)` in module `CVR`, die alleen in de wereldlinker is gebonden. De functie leest een `WorldPermissionsMarshalStruct` uit het gastgeheugen en zet de gegevens om voor de host.
3. Open de rechtenpagina via `RequestNewPermissions` alleen als er tijdens deze sessie nog geen aanvraag is getoond en de aangevraagde rechten afwijken van de huidige set (`IsContentsSame`). Zo kan een wereld telkens na het laden hooguit één aanvraag laten zien.
4. Beoordeel de aanvraag op `WasmPermissionsPage`. De pagina toont een schakelaar per vlag, een schuifregelaar voor het opslagquotum, de aangevraagde domeinen als alleen-lezen tekst, een knop om de opslagmap te openen en de knop Apply.
5. Bevestig de keuzes met Apply, waarna `AcceptPermissions` het bestand `WasmPermissions.json` schrijft. Als de opgeslagen rechten voor de huidige wereld gelden, activeert de functie `OnPermissionsChanged` en vervangt die `CurrentPermissions`.
6. Geef de rechten vanuit de VM door via de gastexport `CVR_WorldPermissions_OnWorldPermissionsChanged(structPtr)`. De gastmodule stuurt de gebeurtenis vervolgens door naar elke scriptinstantie die `OnWorldPermissionsChanged` definieert. Alleen wereld-VM's abonneren zich op de gebeurtenis.

## Schuifregelaar voor het opslagquotum [#storage-slider]

In `WasmPermissionsPage` springt de schuifregelaar tussen 46 vaste waarden, van 1 KB tot 16 GB (`17179869184` bytes).

## Bestanden op schijf [#files-on-disk]

```text
<LocalApplicationData>/ChilloutVR/WorldData/{worldId}/
  WasmPermissions.json      permission decisions
  LocalStorage/             FileStorage data (*.wasmdata) and raw user files
```

`{worldId}` staat voor het ID van de gepubliceerde wereld. De indeling van de opslag staat beschreven in [Bestandsopslag](file-storage.md).

## Verband met toegangscontroles [#relation-to-access-checks]

Wereldrechten vormen een aanvulling op de scheiding tussen de linkers en de controles op eigenaarscontext en scope die [Rechten](permissions.md) beschrijft. Omdat de proplinker geen `FileStorage`-functies bevat, kunnen de wereldrechten bestandsopslag voor props en avatars niet beschikbaar maken.

## Huidige rechten in de gastmodule [#reading-the-current-state]

De API van de gastmodule maakt de huidige rechten beschikbaar via `WorldPermissions.CurrentPermissions`. Vraag de rechten doorgaans één keer aan en reageer in `OnWorldPermissionsChanged`. Die gebeurtenis wordt ook één keer geactiveerd bij het laden, wanneer de opgeslagen rechten beschikbaar zijn.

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

## Bron [#source]

| Type | Rol |
|------|------|
| `WasmWorldPermissions` | Bevat de set wereldrechten op de host. |
| `WorldPermissionsManager` | Laadt de rechten, slaat ze op en toont per sessie hooguit één aanvraag. |
| `WorldPermissionsBindings` | `WorldPermissions_fn_Request_1`. |
| `WorldPermissionsMarshalStruct` | Struct voor de uitwisseling tussen gastmodule en host, met controle op `https://`. |
| `WasmPermissionsPage` | Rechtenpagina met de vaste standen van de schuifregelaar. |
| `WasmScripting.WorldPermissions` | API voor wereldrechten in de gastmodule. |

## Verwante onderwerpen [#related]

[Rechten](permissions.md) beschrijft de toegangscontroles die altijd gelden, terwijl [Bestandsopslag](file-storage.md) ingaat op de API die met deze wereldrechten beschikbaar komt. [Netwerkcommunicatie](networking.md) binnen dezelfde instantie vereist geen wereldrechten.
