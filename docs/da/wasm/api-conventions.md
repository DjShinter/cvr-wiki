---
title: API-konventioner
description: Opbygningen af ChilloutVR's WASM-API, Get- og Set-metoder på CVR-typer, egenskaber på Unity-typer, import af navnerum, kopier af lister og flyttede API-medlemmer.
tags: [wasm, api, conventions]
sourceHash: "2fd8e211de19"
---

CVR-typerne i WASM-API'et bruger `Get`- og `Set`-metoder, mens Unity-typerne beholder de velkendte egenskaber fra Unity. Siden gennemgår de to former, de navnerum, du skal importere, forskelle fra almindelig Unity-kode og de navne, der er ændret i de seneste CCK-versioner. API'et ændrer sig stadig under den lukkede test, så brug denne side, hvis et kald, der tidligere kunne kompileres, nu giver en kompileringsfejl.

## Metoder på CVR-typer [#methods-on-cvr-types]

Næsten alle medlemmer, der returnerer data fra spillet på CVR-typerne (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` m.fl.), er metoder. Derfor fremgår det af koden, at hvert kald henter et svar fra spillet. Læs værdien én gang pr. billede, og gem den i en lokal variabel, så scriptet undgår at kalde den samme læsemetode i en løkke.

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

Eksemplet virker i verdensscripts og propscripts. I et avatarscript kaster `GetUsername()` og `root.position` en undtagelse (se [Avatarscripts](permissions.md#avatar-scripts)).

Der er enkelte egenskaber tilbage. `LocalPlayer.PlayerObject` og `Networking.Ping` henter data fra spillet ved hver læsning. `Portal` har stadig egenskaberne `Spawner`, `RootObject` og `RootTransform` sammen med metoderne `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` og `IsAnchored()`. `World` har metoden `World.GetCurrentWorld()` og egenskaberne `Name` og `ContentId`, men i det aktuelle spilbuild fejler alle tre i verdensscripts. Spillet kaster `NotImplementedException`, som når scriptet i form af en `WasmRemoteException` med meddelelsen `The method or operation is not implemented.`

## Egenskaber på Unity-typer [#properties-on-unity-types]

De bundne Unity-typer beholder deres egenskaber og metoder, f.eks. `transform.position`, `rigidbody.mass`, `light.color` og `text.text` på en `TextMeshProUGUI`. Hver adgang er stadig et kald til spillet, og skrivemetoder virker kun på objekter i scriptets eget indhold (se [Tilladelser og adgangskontrol](permissions.md#reading-and-changing)). Kun nogle af Unitys medlemmer har bindinger. Kontrollér [typereferencen](/wasm/api/types/), inden du bruger et bestemt medlem.

Værdityper som `Vector3`, `Quaternion`, `Color`, `Matrix4x4` og `Mathf` kører udelukkende i modulet, så beregninger med dem ikke kræver kald til spillet.

## Import af navnerum [#namespaces-to-import]

Indled hvert script med både `using CVR;` og `using WasmScripting;`, og brug API-typernes navne uden navnerumspræfiks. Nogle typer, f.eks. `Networking` og `SendType`, ligger i et andet navnerum i Unity-editoren end i modulet. Et fuldt kvalificeret navn, der virker det ene sted, kan derfor give en kompileringsfejl det andet sted.

| Type | Anvendelse |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` og samme metode med en `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` og delegaten `OnReceiveMessage`. I det aktuelle spilbuild returnerer `GetServerStartTime()` 0, så `GetServerUptime()` blot returnerer den aktuelle Unix-tid i millisekunder, og `GetInstanceOwner()` returnerer ingen faktisk spiller. Se [Netværk](networking.md). |
| `BufferWriter`, `BufferReader` | Pakning og udpakning af netværksbeskeder. Se [BufferReader og BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Kun i verdensscripts, når spilleren har givet tilladelse. Se [Fillager](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` og `CurrentPermissions`. Kun i verdensscripts. Se [Verdenstilladelser](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Kun i verdensscripts. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` og `GetObjectContext()`, som returnerer den indholdstype, scriptet er bygget til, uden at spørge spillet. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Den lokale spillers bevægelse, tyngdekraft, hop, teleportering og hastighed. Se [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Den lokale spillers input og mulighed for at tilsidesætte det i verdener. Se [CVR-input](api/cvr-input.md). |

`Avatar` findes både som `CVR.Avatar` og som `UnityEngine.Avatar`. Hvis begge navnerum er importeret, giver navnet `Avatar` alene derfor en kompileringsfejl (`CS0104`). Tilføj `using Avatar = CVR.Avatar;` som i eksemplet ovenfor.

## Kopier af lister og arrays [#lists-and-arrays-are-copies]

Et bundet medlem, der returnerer en liste eller et array, f.eks. `Dropdown.options`, `Mesh.vertices` eller `Renderer.materials`, giver scriptet en ny kopi hver gang. Ændringer i kopien som `dropdown.options.Add(...)` eller `mesh.vertices[0] = ...` har ingen virkning i spillet. Læs værdien ind i en variabel, ret den, og tildel den igen (`renderer.materials = mats;`), eller brug typens egen metode til ændringen (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Objekterne i listen fungerer anderledes. Et element som en `Dropdown.OptionData` er en reference til det faktiske objekt, så ændringer af selve elementet virker.

## Kald uden virkning [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` og `Debug.DrawRay` kan kompileres, men tegner ingenting. Kald forbeholdt verdener kan kompileres i propscripts og avatarscripts, hvor de returnerer standardværdier (se [Sådan kører scripts](architecture.md#what-only-world-scripts-can-call)). Nogle medlemmer er erklæret i CCK's WASM-modul, men mangler bindinger i spillet. Det gælder f.eks. alle medlemmer af `CVR.CVRClone`. Se listen over [API'er uden bindinger](api/not-exposed.md).

## Flyttede medlemmer [#names-that-have-moved]

`BufferReaderWriter` er fjernet. Brug `BufferWriter` til at skrive og `BufferReader` til at læse. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` og de øvrige bevægelseskald er flyttet til `LocalPlayer.CharacterController`. Spillerdata, der tidligere var egenskaber som `player.Username`, kan nu læses med metoder som `player.GetUsername()`.

Brugernavnet kræver ingen tilladelse. Kun `GetUserId()` afhænger af verdenstilladelsen `AccessUserIdentity`. Uden den returnerer metoden et id, der udelukkende består af nuller.

Hvis et kald, der tidligere kunne kompileres, nu giver en fejl som `error CS1061: 'Player' does not contain a definition for 'Username'`, så se først efter navnet i metodeform (`GetUsername()`). Slå derefter typen op i [typereferencen](/wasm/api/types/), eller indsæt scriptet i [scriptvalidatoren](validator.mdx), som viser de medlemmer, der findes, og foreslår det medlem, der ligner mest.

## Relaterede sider [#related]

[CVR-API'et](api/cvr-bindings.md) viser alle CVR-kald og reglerne for dem, [Udvikling af et WASM-script](authoring.md) gennemgår reglerne for scriptklasser, og [Tilladelser og adgangskontrol](permissions.md) forklarer, hvorfor et kald kan kaste en undtagelse.
