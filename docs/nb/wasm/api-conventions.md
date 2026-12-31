---
title: API-konvensjoner
description: "WASM-API-et i ChilloutVR: Get- og Set-metoder på CVR-typer, egenskaper på Unity-typer, navnerom som må importeres, og lister som er kopier."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

CVR-typene i WASM-API-et bruker `Get`- og `Set`-metoder, mens Unity-typene beholder egenskapene du kjenner fra Unity. Denne siden forklarer oppbygningen, hvilke navnerom du må importere, enkelte forskjeller fra vanlig Unity-kode og navneendringer i de siste CCK-utgivelsene. API-et endres fortsatt under den lukkede testingen, så se her hvis et kall som tidligere kunne kompileres, gir kompileringsfeil.

## Metoder på CVR-typer [#methods-on-cvr-types]

Nesten alle medlemmer på CVR-typene (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` og de øvrige) som returnerer spilldata, er metoder. Dermed fremgår det av koden at hvert kall ber spillet om en verdi. Les verdien én gang per bilde og lagre den i en lokal variabel, slik at du slipper å kalle samme lesemetode i en løkke.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;   // UnityEngine also has an Avatar type

public partial class ApiShapes : WasmBehaviour
{
    void Start()
    {
        Player player = LocalPlayer.PlayerObject;
        string name    = player.GetUsername();
        short netId    = player.GetNetworkId();
        AvatarPoint view = player.GetViewPoint();
        Avatar avatar  = player.GetWornAvatar();
        Prop[] props   = player.GetSpawnedProps();

        Player wearer  = avatar.GetWearer();
        string avatarId = avatar.GetContentId();
        Transform root = avatar.GetRootTransform();

        foreach (Prop prop in props)
        {
            Player spawner = prop.GetSpawner();
            Debug.Log("[Api] " + prop.GetName() + " by " + spawner.GetNetworkId());
        }

        Debug.Log("[Api] " + name + " " + netId + " " + avatarId + " " + root.position + " " + view.GetPointPosition() + " " + wearer.GetNetworkId());
    }

    void OnPortalCreated(Portal created)
    {
        Player spawner = created.Spawner;         // still a property
        Vector3 where  = created.GetPosition();   // a method
        bool anchored  = created.IsAnchored();
        Debug.Log("[Api] portal by " + spawner.GetNetworkId() + " at " + where + " anchored " + anchored);
    }
}
```

Eksempelet fungerer i verdens- og propskript. I et avatarskript kaster `GetUsername()` og `root.position` unntak (se [Avatarskript](permissions.md#avatar-scripts)).

Noen få egenskaper finnes fortsatt. `LocalPlayer.PlayerObject` og `Networking.Ping` er egenskaper som henter en verdi fra spillet hver gang de leses. `Portal` har fortsatt egenskapene `Spawner`, `RootObject` og `RootTransform` ved siden av metodene `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` og `IsAnchored()`. `World` har `World.GetCurrentWorld()` og egenskapene `Name` og `ContentId`, men i gjeldende spillbuild feiler alle tre i verdensskript. Spillet kaster `NotImplementedException`, og skriptet mottar en `WasmRemoteException` med meldingen `The method or operation is not implemented.`

## Egenskaper på Unity-typer [#properties-on-unity-types]

Unity-typer med binding beholder egenskapene og metodene sine, for eksempel `transform.position`, `rigidbody.mass`, `light.color` og `text.text` på en `TextMeshProUGUI`. Hver tilgang medfører fortsatt et kall til spillet, og settere fungerer bare på objekter som tilhører ditt eget innhold (se [Hva et skript har tilgang til](permissions.md#reading-and-changing)). Ikke alle Unity-medlemmer har binding. Sjekk [Typereferansen](/wasm/api/types/) før du tar et medlem i bruk.

Verdityper som `Vector3`, `Quaternion`, `Color`, `Matrix4x4` og `Mathf` behandles i sin helhet i modulen, så beregninger med dem krever ingen kall til spillet.

## Navnerom som må importeres [#namespaces-to-import]

Innled hvert skript med både `using CVR;` og `using WasmScripting;`, og bruk API-typenes navn uten navneromsprefiks. Noen typer ligger i forskjellige navnerom i Unity-editoren og i modulen, blant annet `Networking` og `SendType`. Et fullstendig kvalifisert navn som fungerer ett sted, kan derfor gi kompileringsfeil det andre.

| Type | Bruksområde |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` og samme metode med en `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` og delegaten `OnReceiveMessage`. I gjeldende spillbuild returnerer `GetServerStartTime()` 0, så `GetServerUptime()` returnerer bare gjeldende Unix-tid i millisekunder, og `GetInstanceOwner()` returnerer ingen faktisk spiller. Se [Nettverk](networking.md). |
| `BufferWriter`, `BufferReader` | Pakking og utpakking av nettverksmeldinger. Se [BufferReader og BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Bare i verdensskript, etter at spilleren har gitt tillatelse. Se [Fillagring](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` og `CurrentPermissions`. Bare i verdensskript. Se [Verdenstillatelser](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Bare i verdensskript. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` og `GetObjectContext()`, som returnerer innholdstypen skriptet ble bygd for, uten kall til spillet. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Forflytning, tyngdekraft, hopping, teleportering og hastighet for den lokale spilleren. Se [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Den lokale spillerens inndata og overstyring av inndata i verdener. Se [CVR Input](api/cvr-input.md). |

`Avatar` finnes både som `CVR.Avatar` og `UnityEngine.Avatar`. Når begge navnerommene er importert, gir bruk av `Avatar` alene en kompileringsfeil (`CS0104`). Legg til `using Avatar = CVR.Avatar;` som i eksempelet ovenfor.

## Kopier av lister og tabeller [#lists-and-arrays-are-copies]

Et medlem med binding som returnerer en liste eller tabell, som `Dropdown.options`, `Mesh.vertices` eller `Renderer.materials`, gir skriptet en ny kopi hver gang. Endringer i kopien, som `dropdown.options.Add(...)` eller `mesh.vertices[0] = ...`, har ingen virkning i spillet. Les verdien inn i en variabel, endre den og tilordne den tilbake (`renderer.materials = mats;`), eller bruk typens egen metode for endringen (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Objektene i slike lister har andre egenskaper. Et element som en `Dropdown.OptionData` er en referanse til det faktiske objektet, så det fungerer å endre objektet direkte.

## Kall som kompilerer uten virkning [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` og `Debug.DrawRay` kompilerer, men tegner ingenting. Kall som bare gjelder verdener, kompilerer i prop- og avatarskript og returnerer standardverdier der (se [Kjøring av skript](architecture.md#what-only-world-scripts-can-call)). Enkelte medlemmer er deklarert i CCKs WASM-modul uten at spillet har bindinger for dem, blant annet alle medlemmene på `CVR.CVRClone`. Se listen på [Utilgjengelige API-er](api/not-exposed.md).

## Navneendringer [#names-that-have-moved]

`BufferReaderWriter` er fjernet. Bruk `BufferWriter` til skriving og `BufferReader` til lesing. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` og de øvrige kallene for forflytning er flyttet til `LocalPlayer.CharacterController`. Spillerdata som før var tilgjengelige som egenskaper, for eksempel `player.Username`, hentes nå med metoder som `player.GetUsername()`.

Brukernavnet kan hentes uten tillatelse. Bare `GetUserId()` avhenger av verdenstillatelsen `AccessUserIdentity`, og uten denne returnerer metoden en ID som bare består av nuller.

Hvis et kall som tidligere kunne kompileres, gir en feil som `error CS1061: 'Player' does not contain a definition for 'Username'`, se først etter navnet i metodeform (`GetUsername()`). Sjekk deretter typens side i [Typereferansen](/wasm/api/types/), eller lim inn skriptet i [Skriptvalidatoren](validator.mdx), som viser hvilke medlemmer som finnes og foreslår det nærmeste treffet.

## Relatert [#related]

[CVR-API-et](api/cvr-bindings.md) beskriver alle CVR-kall og reglene for dem, [Skriptskriving](authoring.md) beskriver reglene for skriptklasser, og [Hva et skript har tilgang til](permissions.md) forklarer hvorfor et kall kan kaste unntak.
