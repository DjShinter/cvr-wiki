---
title: API-Konventionen
description: "Aufbau der ChilloutVR-WASM-API: Get- und Set-Methoden bei CVR-Typen, Eigenschaften bei Unity-Typen, einzubindende Namensräume und Kopien von Listen."
tags: [wasm, api, conventions]
sourceHash: "e685847facf2"
---

Die CVR-Typen der WASM-API verwenden `Get`- und `Set`-Methoden, während die Unity-Typen ihre aus Unity bekannten Eigenschaften behalten. Diese Seite beschreibt die Aufrufkonventionen, die erforderlichen Namensräume, einige Unterschiede zu gewöhnlichem Unity-Code und die Bezeichner, die sich in neueren CCK-Versionen geändert haben. Da sich die API während der geschlossenen Testphase weiterhin ändert, kann die Seite bei der Suche nach der Ursache für Kompilierfehler in bisher funktionsfähigen Aufrufen helfen.

## Methoden an CVR-Typen [#methods-on-cvr-types]

Bei den CVR-Typen (`Player`, `Avatar`, `Prop`, `AvatarPoint`, `LocalPlayer` und weiteren) sind fast alle Zugriffe auf Spieldaten als Methoden implementiert. Dadurch ist im Code erkennbar, dass jeder Aufruf eine Abfrage beim Spiel auslöst. Ein Wert sollte einmal pro Frame gelesen und in einer lokalen Variablen gespeichert werden, um wiederholte Aufrufe desselben Getters in einer Schleife zu vermeiden.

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

Das Beispiel funktioniert in Welt- und Prop-Skripten. In einem Avatarskript lösen `GetUsername()` und `root.position` Ausnahmen aus (siehe [Avatarskripte](permissions.md#avatar-scripts)).

Einige Eigenschaften sind weiterhin vorhanden. `LocalPlayer.PlayerObject` und `Networking.Ping` fragen das Spiel bei jedem Lesezugriff ab. `Portal` besitzt neben den Eigenschaften `Spawner`, `RootObject` und `RootTransform` die Methoden `GetPosition()`, `GetRotation()`, `SetPosition()`, `SetRotation()` und `IsAnchored()`. Bei `World` gibt es `World.GetCurrentWorld()` und die Eigenschaften `Name` und `ContentId`. Im aktuellen Spiel-Build schlagen jedoch alle drei Zugriffe in Weltskripten fehl. Das Spiel löst eine `NotImplementedException` aus, die im Skript als `WasmRemoteException` mit der Meldung `The method or operation is not implemented.` ankommt.

## Eigenschaften an Unity-Typen [#properties-on-unity-types]

Gebundene Unity-Typen behalten ihre Eigenschaften und Methoden, etwa `transform.position`, `rigidbody.mass`, `light.color` und `text.text` an einem `TextMeshProUGUI`. Jeder Zugriff ist weiterhin ein Aufruf an das Spiel. Setter funktionieren nur bei Objekten innerhalb des eigenen Inhalts (siehe [Zugriffsrechte von Skripten](permissions.md#reading-and-changing)). Da nicht alle API-Elemente von Unity gebunden sind, lässt sich ihre Verfügbarkeit vor der Verwendung in der [Typreferenz](/wasm/api/types/) prüfen.

Werttypen wie `Vector3`, `Quaternion`, `Color`, `Matrix4x4` und `Mathf` werden vollständig innerhalb des Moduls verarbeitet. Berechnungen damit erfordern daher keinen Aufruf an das Spiel.

## Einzubindende Namensräume [#namespaces-to-import]

Jedes Skript sollte mit `using CVR;` und `using WasmScripting;` beginnen und die API-Typen ohne vorangestellten Namensraum verwenden. Einige Typen, etwa `Networking` und `SendType`, liegen im Unity-Editor in einem anderen Namensraum als im Modul. Ein voll qualifizierter Name, der sich in einem der beiden Kontexte kompilieren lässt, schlägt daher im anderen fehl.

| Typ | Verwendungszweck |
| --- | --- |
| `Networking` | `SendMessage(BufferWriter writer, short[] playerIds = null, SendType sendType = SendType.Unreliable, bool loopback = false)` und die entsprechende Überladung mit einem `Span<byte>`, `WillMessageBeDropped(int)`, `NetworkCloggedPercentage()`, `Ping`, `GetServerStartTime()`, `GetServerUptime()`, `GetInstanceOwner()` sowie der Delegat `OnReceiveMessage`. Im aktuellen Spiel-Build gibt `GetServerStartTime()` den Wert 0 zurück. Daher liefert `GetServerUptime()` lediglich die aktuelle Unix-Zeit in Millisekunden. `GetInstanceOwner()` liefert keinen tatsächlichen Spieler. Siehe [Netzwerk](networking.md). |
| `BufferWriter`, `BufferReader` | Packen und Entpacken von Netzwerknachrichten. Siehe [BufferReader und BufferWriter](api/buffer-reader-writer.md). |
| `FileStorage` | `ReadFile`, `WriteFile`, `DeleteFile`, `RenameFile`, `FileExists`, `GetFiles`, `GetFileSize`, `GetTotalSize`, `GetTotalCapacity`. Nur in Weltskripten nach Zustimmung des Spielers verfügbar. Siehe [Dateispeicher](file-storage.md). |
| `WorldPermissions` | `Request(WorldPermissions)` und `CurrentPermissions`. Nur in Weltskripten verfügbar. Siehe [Weltberechtigungen](world-permissions.md). |
| `WorldSettings` | `SetPropVisibility(bool)`, `SetPlayerVisibility(bool)`. Nur in Weltskripten verfügbar. |
| `WasmUtils` | `GetOwnerContext()`, `GetScopeContext(UnityEngine.Object)` sowie `GetObjectContext()`, das den beim Build festgelegten Inhaltstyp ohne Abfrage beim Spiel zurückgibt. |
| `LocalPlayer` | `PlayerObject`, `GetPlaySpaceScale()`, `GetPlaySpaceOffset()`, `SetHeadHiddenCamera(Camera, bool)`, `Respawn()`. |
| `LocalPlayer.CharacterController` | Bewegung, Schwerkraft, Sprünge, Teleportation und Geschwindigkeit des lokalen Spielers. Siehe [LocalPlayer.CharacterController](api/character-controller.md). |
| `CVRInput` | Eingaben des lokalen Spielers und Überschreiben von Eingaben in Welten. Siehe [CVR-Eingabe](api/cvr-input.md). |

`Avatar` existiert sowohl als `CVR.Avatar` als auch als `UnityEngine.Avatar`. Sind beide Namensräume eingebunden, führt der alleinstehende Name `Avatar` zu einem Kompilierfehler (`CS0104`). Mit `using Avatar = CVR.Avatar;` lässt sich der gewünschte Typ wie im Beispiel oben eindeutig festlegen.

## Kopien von Listen und Arrays [#lists-and-arrays-are-copies]

Gibt ein gebundenes API-Element eine Liste oder ein Array zurück, etwa `Dropdown.options`, `Mesh.vertices` oder `Renderer.materials`, erhält das Skript bei jedem Zugriff eine neue Kopie. Änderungen an dieser Kopie, beispielsweise durch `dropdown.options.Add(...)` oder `mesh.vertices[0] = ...`, bleiben im Spiel wirkungslos. Damit die Änderung wirksam wird, lässt sich der Wert in eine Variable einlesen, dort ändern und wieder zuweisen (`renderer.materials = mats;`). Alternativ kann die Änderung über eine Methode des jeweiligen Typs erfolgen (`dropdown.AddOptions(...)`, `mesh.SetVertices(...)`). Bei den Objekten innerhalb solcher Listen verhält es sich anders. Ein Element wie `Dropdown.OptionData` verweist auf das tatsächliche Objekt und lässt sich daher direkt ändern.

## Kompilierbare Aufrufe ohne Wirkung [#calls-that-compile-but-do-nothing]

`Debug.DrawLine` und `Debug.DrawRay` lassen sich kompilieren, zeichnen jedoch nichts. Aufrufe, die nur in Welten verfügbar sind, lassen sich auch in Prop- und Avatarskripten kompilieren, geben dort aber Standardwerte zurück (siehe [Skriptausführung](architecture.md#what-only-world-scripts-can-call)). Einige API-Elemente sind im WASM-Modul des CCK deklariert, aber vom Spiel nicht gebunden, darunter sämtliche API-Elemente von `CVR.CVRClone`. Die Seite [Nicht verfügbare APIs](api/not-exposed.md) führt diese auf.

## Geänderte API-Bezeichner [#names-that-have-moved]

`BufferReaderWriter` wurde entfernt. Zum Schreiben dient jetzt `BufferWriter`, zum Lesen `BufferReader`. `LocalPlayer.SetPosition`, `SetVelocity`, `SetRotation` und die übrigen Methoden zur Bewegungssteuerung gehören nun zu `LocalPlayer.CharacterController`. Spielerdaten, die bisher über Eigenschaften wie `player.Username` zugänglich waren, werden jetzt über Methoden wie `player.GetUsername()` abgefragt.

Der Benutzername lässt sich ohne Berechtigung lesen. Nur `GetUserId()` ist von der Weltberechtigung `AccessUserIdentity` abhängig und liefert ohne diese eine ID, die ausschließlich aus Nullen besteht.

Schlägt ein bisher gültiger Aufruf mit einem Kompilierfehler wie `error CS1061: 'Player' does not contain a definition for 'Username'` fehl, sollte zunächst nach der Methodenform des Namens gesucht werden (`GetUsername()`). Anschließend lässt sich die Seite des Typs in der [Typreferenz](/wasm/api/types/) prüfen oder das Skript in den [Skriptvalidator](validator.mdx) einfügen. Dieser führt die verfügbaren API-Elemente auf und schlägt das am besten passende vor.

## Verwandte Themen [#related]

Die [CVR-API](api/cvr-bindings.md) führt alle CVR-Aufrufe und ihre Regeln auf. Die [Skripterstellung](authoring.md) beschreibt die Regeln für Skriptklassen. Unter [Zugriffsrechte von Skripten](permissions.md) ist erläutert, warum ein Aufruf eine Ausnahme auslösen kann.
