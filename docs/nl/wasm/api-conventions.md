---
title: API-conventies
description: "Opzet van de ChilloutVR WASM-API: Get- en Set-methoden van CVR-typen, eigenschappen van Unity-typen, te importeren naamruimten en kopieën van lijsten."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

De CVR-typen in de WASM-API gebruiken `Get`- en `Set`-methoden, terwijl Unity-typen hun gebruikelijke eigenschappen behouden. Deze pagina behandelt die opzet, de benodigde naamruimten, verschillen met gewone Unity-code en namen die in recente CCK-releases zijn gewijzigd. De API verandert nog tijdens de besloten testfase. Raadpleeg deze pagina wanneer een aanroep die eerder compileerde nu een compilatiefout oplevert.

## Methoden van CVR-typen [#methods-on-cvr-types]

Bij de CVR-typen (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` en de overige typen) verloopt het opvragen van spelgegevens vrijwel altijd via een methode. Zo is in de code herkenbaar dat elke aanroep gegevens bij het spel opvraagt. Lees een waarde eenmaal per frame uit en bewaar deze in een lokale variabele om herhaalde aanroepen van dezelfde getter in een lus te voorkomen.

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

Dit werkt in wereld- en propscripts. In een avatarscript leiden `GetUsername()` en `root.position` tot een uitzondering (zie [Avatarscripts](permissions.md#avatar-scripts)).

Enkele eigenschappen zijn behouden. `LocalPlayer.PlayerObject` en `Networking.Ping` vragen bij elke leesactie een waarde op bij het spel. `Portal` heeft nog de eigenschappen `Spawner`, `RootObject` en `RootTransform`, naast de methoden `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` en `IsAnchored()`. Bij `World` zijn er `World.GetCurrentWorld()` en de eigenschappen `Name` en `ContentId`. In de huidige spelbuild mislukken alle drie in wereldscripts. Het spel genereert een `NotImplementedException`, die het script bereikt als een `WasmRemoteException` met de melding `The method or operation is not implemented.`

## Eigenschappen van Unity-typen [#properties-on-unity-types]

Gebonden Unity-typen behouden hun eigenschappen en methoden, zoals `transform.position`, `rigidbody.mass`, `light.color` en `text.text` op een `TextMeshProUGUI`. Elke lees- of schrijfactie leidt nog steeds tot een aanroep van het spel. Setters werken alleen op objecten binnen de eigen content (zie [Toegang tot objecten vanuit scripts](permissions.md#reading-and-changing)). Raadpleeg het [typenoverzicht](/wasm/api/types/) voordat een API-element wordt gebruikt, omdat niet de volledige Unity-API gebonden is.

Waardetypen zoals `Vector3`, `Quaternion`, `Color`, `Matrix4x4` en `Mathf` werken volledig binnen de module. Berekeningen ermee vereisen dus geen aanroep van het spel.

## Benodigde naamruimten [#namespaces-to-import]

Begin elk script met zowel `using CVR;` als `using WasmScripting;` en verwijs naar API-typen zonder naamruimteprefix. Sommige typen, bijvoorbeeld `Networking` en `SendType`, staan in de Unity-editor in een andere naamruimte dan in de module. Een volledig gekwalificeerde naam die op de ene plaats werkt, compileert daardoor op de andere plaats niet.

| Type | Functie |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` en dezelfde methode met een `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` en de delegate `OnReceiveMessage`. In de huidige spelbuild geeft `GetServerStartTime()` 0 terug, zodat `GetServerUptime()` eenvoudigweg de huidige Unix-tijd in milliseconden teruggeeft. `GetInstanceOwner()` geeft geen daadwerkelijke speler terug. Zie [Netwerkcommunicatie](networking.md). |
| `BufferWriter`, `BufferReader` | Netwerkberichten inpakken en uitpakken. Zie [BufferReader en BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Alleen voor wereldscripts, nadat de speler toestemming geeft. Zie [Bestandsopslag](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` en `CurrentPermissions`. Alleen voor wereldscripts. Zie [Wereldrechten](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Alleen voor wereldscripts. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` en `GetObjectContext()`, dat zonder aanroep van het spel het contenttype teruggeeft waarvoor de module is gebouwd. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Beweging, zwaartekracht, springen, teleportatie en snelheid van de lokale speler. Zie [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Invoer van de lokale speler en het overschrijven van invoer in werelden. Zie [CVR Input](api/cvr-input.md). |

`Avatar` bestaat zowel als `CVR.Avatar` als `UnityEngine.Avatar`. Wanneer beide naamruimten zijn geïmporteerd, levert alleen de naam `Avatar` een compilatiefout op (`CS0104`). Voeg `using Avatar = CVR.Avatar;` toe, zoals in het voorbeeld hierboven.

## Kopieën van lijsten en arrays [#lists-and-arrays-are-copies]

Wanneer een gebonden API-element een lijst of array teruggeeft, zoals `Dropdown.options`, `Mesh.vertices` of `Renderer.materials`, ontvangt het script telkens een nieuwe kopie. Wijzigingen aan de kopie, bijvoorbeeld met `dropdown.options.Add(...)` of `mesh.vertices[0] = ...`, hebben geen effect in het spel. Bewaar de waarde in een variabele, wijzig deze en wijs de waarde opnieuw toe (`renderer.materials = mats;`), of gebruik een methode van het type zelf voor de wijziging (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Voor de objecten in zo'n lijst geldt iets anders. Een element zoals `Dropdown.OptionData` verwijst rechtstreeks naar het oorspronkelijke object, zodat wijzigingen aan dat element wel effect hebben.

## Aanroepen zonder effect [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` en `Debug.DrawRay` compileren, maar tekenen niets. Aanroepen die alleen voor werelden beschikbaar zijn, compileren in prop- en avatarscripts en geven daar standaardwaarden terug (zie [Uitvoering van scripts](architecture.md#what-only-world-scripts-can-call)). Sommige API-elementen zijn wel gedeclareerd in de WASM-module van de CCK, maar hebben geen binding in het spel, zoals alle API-elementen van `CVR.CVRClone`. Die staan vermeld onder [Niet beschikbaar](api/not-exposed.md).

## Verplaatste en gewijzigde API-elementen [#names-that-have-moved]

`BufferReaderWriter` is verdwenen. Gebruik `BufferWriter` voor schrijven en `BufferReader` voor lezen. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` en de overige aanroepen voor beweging zijn verplaatst naar `LocalPlayer.CharacterController`. Spelergegevens die voorheen via eigenschappen zoals `player.Username` beschikbaar waren, zijn nu op te vragen met methoden zoals `player.GetUsername()`.

Voor de gebruikersnaam is geen recht vereist. Alleen `GetUserId()` is afhankelijk van het wereldrecht `AccessUserIdentity`. Zonder dat recht bestaat het teruggegeven ID volledig uit nullen.

Als een aanroep die eerder compileerde nu een foutmelding zoals `error CS1061: 'Player' does not contain a definition for 'Username'` geeft, zoek dan eerst naar de methodevariant van de naam (`GetUsername()`). Raadpleeg vervolgens de pagina van het type in het [typenoverzicht](/wasm/api/types/) of plak het script in de [Scriptvalidator](validator.mdx), die de bestaande API-elementen toont en het meest overeenkomende element voorstelt.

## Verwante onderwerpen [#related]

De [CVR-API](api/cvr-bindings.md) bevat alle CVR-aanroepen met de bijbehorende regels. [Ontwikkeling van WASM-scripts](authoring.md) behandelt de regels voor scriptklassen en [Toegang tot objecten vanuit scripts](permissions.md) beschrijft waarom een aanroep tot een uitzondering kan leiden.
