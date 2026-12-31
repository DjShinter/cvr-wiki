---
title: Zugriffsrechte von Skripten
description: "Lese- und Schreibzugriffe von ChilloutVR-WASM-Skripten in Welten, Props und Avataren, Aufruf mit Besitzerbeschränkung und Ausnahme bei Verweigerung."
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "e08ab2fd2623"
---

Ein Skript darf die meisten Objekte lesen, auf die es eine Referenz erhält. Änderungen sind jedoch auf Objekte innerhalb des eigenen Inhalts beschränkt. Ein Aufruf, `Prop.Destroy()`, ist außerdem dem Client des Besitzers vorbehalten. Diese Seite beschreibt, welche Objekte in Welten, Props und Avataren als eigener Inhalt gelten, was bei verweigerten Aufrufen geschieht und wie sich die Zugriffsregeln im Code einhalten lassen.

Davon unabhängig sind die [Weltberechtigungen](world-permissions.md), bei denen der Spieler einer Welt per Berechtigungsabfrage den Zugriff auf Dateispeicher, seine Benutzer-ID oder Webanfragen gestattet.

## Zugriffsregeln im Überblick [#the-rules-at-a-glance]

| | Weltskript | Prop-Skript | Avatarskript (aktueller Spiel-Build) |
| --- | --- | --- | --- |
| Verfügbare API | Vollständiger Umfang | Keine Objekterstellung, globalen Einstellungen, Eingaben oder Weltdienste (siehe [Nur für Weltskripte verfügbare Aufrufe](architecture.md#what-only-world-scripts-can-call)) | Wie bei einem Prop |
| Änderbare Objekte | Alle Objekte in der Weltszene | Objekte des eigenen Props | Keine |
| Lesbare Objekte | Alle erreichbaren Objekte außer Prefab-Assets | Wie bei einer Welt | Nur über CVR-Getter ohne Zugriffsprüfung |
| `Prop.Destroy()`, einziger Aufruf mit Besitzerbeschränkung | Auf jedem Client zulässig | Nur auf dem Client des Spielers, der das Prop gespawnt hat | Nie |
| `WasmUtils.GetOwnerContext()` | `Any` | `Self` für den Spieler, der das Prop gespawnt hat, `Other` auf anderen Clients | `None` |

## Eigene Inhalte [#what-counts-as-your-own-content]

Für ein Weltskript zählen alle Objekte in der Weltszene zum eigenen Inhalt. Spieler, ihre Avatare, Props, Portale sowie die vom Spiel für seine Menüs und Systeme hinzugefügten Objekte gehören auch dann nicht zur Weltszene, wenn sie sich in der Welt befinden. Ein Weltskript darf sie daher lesen, aber nicht ändern.

Bei einem Prop-Skript zählen das Objekt mit der Komponente CVR Spawnable und alle untergeordneten Objekte zum eigenen Inhalt. Die Welt, andere Props, Spieler und Avatare gehören zu fremden Inhalten.

Assets, die Feldern im Inspector zugewiesen werden, etwa Materialien, Meshes, Texturen und Audioclips, gelten als eigene Inhalte. Prefab-Assets aus dem Projekt gehören keinem Inhalt an. Jeder Aufruf mit Zugriffsprüfung schlägt bei ihnen fehl, sodass sie sich weder lesen noch mit `Instantiate` instanziieren lassen. Das zu kopierende Objekt kann stattdessen in der Szene oder im Prop platziert und dort referenziert werden. Es darf inaktiv bleiben. Mit `Instantiate` erzeugte Kopien gehören zum selben Inhalt wie das Original.

Das Spiel legt beim ersten Referenzieren eines Objekts durch das Skript fest, ob es zum eigenen Inhalt gehört. Diese Zuordnung bleibt auch bei einer späteren Änderung des übergeordneten Objekts erhalten. `WasmUtils.GetScopeContext(obj)` gibt die Zuordnung zurück: `CVRScriptScopeContext.Self` für eigene Objekte, `ExternalContent` für alle übrigen erreichbaren Objekte und `None` für Prefab-Assets.

## Lese- und Schreibzugriffe [#reading-and-changing]

Die meisten Getter von Unity-Objekten, etwa `transform.position`, `renderer.enabled` oder `light.color`, funktionieren sowohl auf eigenen als auch auf allen anderen erreichbaren Objekten. Schreibzugriffe über Setter und verändernde Methoden, etwa das Setzen von `transform.position`, `SetActive`, `Destroy` oder `AudioSource.Play`, sind auf eigene Objekte beschränkt. Für einzelne API-Elemente gelten abweichende Regeln, die auf der jeweiligen Seite der [Typreferenz](/wasm/api/types/) beschrieben sind.

Die meisten CVR-Getter (`Player`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, die Getter von `LocalPlayer.CharacterController`) und die Aufrufe von `Networking` kommen ohne Zugriffsprüfung aus. Einige CVR-Aufrufe akzeptieren beliebige Ziele unabhängig von deren Besitzer: `LocalPlayer.Respawn()`, die Bewegungsmethoden von `LocalPlayer.CharacterController`, `Portal.SetPosition` und `SetRotation` sowie die Methoden für Kollisions-Layer von `Avatar` und `Prop` funktionieren in Welt- und Prop-Skripten auf jedem Client. Ein Prop-Skript läuft auf jedem Client, der das Prop geladen hat und dessen Skripte zulässt (standardmäßig auf dem Client des Spielers, der das Prop gespawnt hat, und den Clients seiner Freunde). Ein Aufruf von `LocalPlayer.CharacterController.MoveTo(...)` ohne entsprechende Einschränkung bewegt deshalb auf jedem dieser Clients den lokalen Spieler. Solche Aufrufe sollten nur auf dem vorgesehenen Client ausgeführt werden, beispielsweise über einen Schaltflächendruck, der nur beim betätigenden Spieler verarbeitet wird, oder nach einer Prüfung mit `WasmUtils.GetOwnerContext()`.

## Verweigerte Aufrufe [#when-a-call-is-refused]

Ein verweigerter Aufruf löst eine Ausnahme aus. Zunächst schreibt das Spiel folgende Meldung ins Log:

```text
Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.
```

Anschließend löst es eine Ausnahme im Skript aus. Im aktuellen Spiel-Build ist der Ausnahmetyp `WasmScripting.WasmRemoteException` (statt `WasmAccessDeniedException`). Die Ausnahme lässt sich daher mit `Exception` abfangen und ihre Meldung auslesen. Diese nennt den Aufruf und die Regel, die ihn verhindert hat:

| Meldung | Bedeutung |
| --- | --- |
| `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` | Das Skript versucht, ein Objekt außerhalb seines eigenen Inhalts zu ändern. |
| `Transform_get_position_1 requires Self or ExternalContent scope, the target object is None.` | Das Objekt ist ein Prefab-Asset, auf das kein Zugriff zulässig ist. |
| `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.` | Der Aufruf ist nur auf dem Client des Besitzers möglich, hier des Spielers, der das Prop gespawnt hat. |
| `Transform_get_position_1 requires Any owner context, this script runs as None.` | Ein Avatarskript ist bei einer Zugriffsprüfung gescheitert (siehe unten). |

Das erste Wort jeder Meldung enthält die Bezeichnung des aufgerufenen API-Elements im Spiel und am Ende eine Nummer zur Unterscheidung der Überladungen. `Transform_set_position_1` bezeichnet den Setter von `transform.position`, `Transform_get_position_1` dessen Getter und `Prop_fn_Destroy_1` die Methode `Prop.Destroy()`.

Wird die Ausnahme nicht abgefangen, entfällt die restliche Verarbeitung des Ereignisses und das Modul protokolliert die Ausnahme erneut als Fehler (siehe [Skriptausführung](architecture.md#when-your-script-throws)). Für die Spieler erscheint keine Meldung.

Ist ein Aufruf für den Inhaltstyp nicht verfügbar, etwa `FileStorage.WriteFile` oder das Setzen von `RenderSettings.fog` in einem Prop, bleibt er ohne Wirkung, ohne Ausnahme und ohne Logeintrag. Aufrufe mit Rückgabewert liefern einen Standardwert. Daher sollte bereits vor solchen Aufrufen der Inhaltstyp geprüft werden, anstatt anschließend den Rückgabewert zu prüfen.

## Avatarskripte [#avatar-scripts]

Im aktuellen Spiel-Build laufen Avatarskripte auf allen Clients einschließlich des Clients des Avatarträgers ohne Besitzer. Dieser Zustand besteht keine Zugriffsprüfung, sodass jedes API-Element mit einer solchen Prüfung eine Ausnahme auslöst. Das betrifft nahezu alle Unity-API-Elemente, einschließlich Getter wie `transform.position` und `Time.deltaTime`, sowie `Player.GetUsername()`. Getter schlagen mit `... requires Any owner context, this script runs as None.` fehl. Änderungen an den Objekten des eigenen Avatars schlagen mit `... requires Self scope, the target object is ExternalContent.` fehl, weil auch diese Objekte nicht als eigener Inhalt gelten. Der CCK-Testmodus im Editor bildet dieses Verhalten nicht ab, weshalb ein dort funktionierendes Avatarskript im Spiel fehlschlagen kann.

Weiterhin funktionieren `Debug.Log` und die verwandten Methoden, `Object.ToString` und `Object.GetHashCode`, die CVR-Getter ohne Zugriffsprüfung (`Player.GetAllPlayers`, `Player.GetNetworkId`, `Player.GetViewPoint`, die Getter von `Avatar`, `AvatarPoint`, `Prop` und `Portal`, `LocalPlayer.PlayerObject`), `WasmUtils.GetOwnerContext()`, Aufrufe von `Networking` sowie reine C#-Berechnungen mit `Vector3`, `Quaternion` und `Mathf`. Für sichtbare Änderungen oder Funktionen mit Netzwerksynchronisierung sollte die Logik in einem Prop liegen, das der Avatarträger spawnt oder befestigt (siehe [Umschalten von Avatar-Zubehör](/wasm/examples/avatar/accessory-toggle/)).

Das folgende Avatarskript verwendet ausschließlich funktionierende Aufrufe:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;
using Avatar = CVR.Avatar;

// Avatar script: only CVR getters without an access check work in the current game build.
public partial class AvatarReader : WasmBehaviour
{
    private int frames;

    void Update()
    {
        if (++frames % 600 != 0) return;   // counting frames needs no game call

        Avatar avatar = Avatar.GetCurrentAvatar();
        Player wearer = avatar.GetWearer();
        Vector3 head = wearer.GetViewPoint().GetPointPosition();
        Debug.Log("[AvatarReader] " + avatar.GetName() + " worn by " + wearer.GetNetworkId() + ", head at " + head);

        // transform.position, SetActive, Time.deltaTime and GetUsername throw here.
    }
}
```

## Anwendungsbeispiele [#worked-examples]

### Bewegung eigener Prop-Objekte [#a-prop-moving-its-own-parts]

Ein Prop darf seine untergeordneten Objekte bewegen und andere Objekte lesen. Dieses Prop-Skript prüft vor dem Schreibzugriff, ob das Objekt zum eigenen Inhalt gehört, und fängt die Ausnahme dennoch ab, falls die Prüfung ein falsches Ergebnis geliefert hat:

```csharp
using System;
using UnityEngine;
using WasmScripting;

public partial class PropMover : WasmBehaviour
{
    public Transform lid;           // a child of this prop
    public Transform somethingElse; // any object, maybe outside the prop

    void Start()
    {
        lid.localPosition += Vector3.up * 0.1f;   // allowed: inside your own content

        Vector3 seen = somethingElse.position;     // reading works on any object you can reach
        if (WasmUtils.GetScopeContext(somethingElse) != CVRScriptScopeContext.Self)
        {
            Debug.Log("[Mover] not ours, only reading it at " + seen);
            return;
        }

        try
        {
            somethingElse.position = seen + Vector3.forward;
        }
        catch (Exception e)
        {
            Debug.LogWarning("[Mover] " + e.GetBaseException().Message);
        }
    }
}
```

### Aufrufe mit Besitzerbeschränkung [#owner-only-calls]

`Prop.Destroy()` ist der einzige Aufruf mit Besitzerbeschränkung. Nur die Skriptkopie auf dem Client des Spielers, der das Prop gespawnt hat, oder ein Weltskript darf ihn ausführen. Auf dem Client dieses Spielers wird das Prop für alle entfernt. Auf einem anderen Client, etwa bei einem Weltskript, das auf einen Schaltflächendruck eines Spielers reagiert, wird das Prop nur lokal ausgeblendet. Durch vorheriges Prüfen des Besitzers lassen sich Ausnahmen auf den anderen Clients vermeiden:

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PropCleaner : WasmBehaviour
{
    [ExternallyVisible]
    public void DeleteThisProp()
    {
        // Only the spawner's copy may delete the prop. Other clients would throw.
        if (WasmUtils.GetOwnerContext() != CVRScriptOwnerContext.Self) return;

        Prop.GetCurrentProp().Destroy();
    }
}
```

### Spieler lesen und eigene Weltobjekte bewegen [#a-world-reading-players-and-moving-its-own-objects]

Ein Weltskript darf alle Spieler lesen, aber nur Objekte der Welt bewegen. Das folgende Skript markiert den Spieler mit der höchsten Position durch einen Pfeil:

```csharp
using System.Collections.Generic;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PlayerTracker : WasmBehaviour
{
    public Transform pointer;   // an object in this world
    private readonly List<Player> players = new List<Player>();

    void Start()
    {
        // In a world, OnPlayerJoined also reports the players who were already in the
        // instance when you joined, so OnPlayerJoined skips anyone already in the list.
        players.AddRange(Player.GetAllPlayers());
    }

    void OnPlayerJoined(Player player) { if (!players.Contains(player)) players.Add(player); }
    void OnPlayerLeft(Player player)   { players.Remove(player); }

    void Update()
    {
        Player highest = null;
        float best = float.MinValue;
        foreach (Player p in players)
        {
            if (p == null) continue;
            float y = p.GetViewPoint().GetPointPosition().y;   // reading another player is allowed
            if (y > best) { best = y; highest = p; }
        }

        if (highest != null)
            pointer.position = highest.GetViewPoint().GetPointPosition() + Vector3.up * 0.5f;   // writing your own object
    }
}
```

## Fehlerbehebung [#rules-of-thumb]

| Symptom | Ursache und Abhilfe |
| --- | --- |
| `requires Self scope, the target object is ExternalContent` | Das Skript hat ein Objekt außerhalb des eigenen Inhalts geändert. Ein untergeordnetes Objekt der eigenen Welt oder des eigenen Props referenzieren oder den Besitzer über das Netzwerk um die Änderung bitten. |
| `the target object is None` | Die Referenz verweist auf ein Prefab-Asset. Ein Objekt in der Szene oder im Prop referenzieren. |
| `requires Self owner context, this script runs as Other` | Der Aufruf funktioniert nur auf dem Client des Spielers, der das Prop gespawnt hat. Zuerst `WasmUtils.GetOwnerContext()` prüfen oder eine Nachricht an diesen Spieler senden. |
| `this script runs as None` | Ein Avatarskript ist bei einer Zugriffsprüfung gescheitert. Nur die unter [Avatarskripte](#avatar-scripts) genannten Aufrufe verwenden oder die Logik in ein Prop verlagern. |
| Keine Ausnahme, keine Wirkung | Der Aufruf ist nur in Welten verfügbar, das Skript läuft aber in einem Prop oder Avatar. `#if CVR_SCRIPTING_CONTEXT_WORLD` verwenden (siehe [Erstellung eines WASM-Skripts](authoring.md#compile-defines)). |
| Funktioniert im Editor, aber nicht im Spiel | Im Editor-Testmodus läuft jedes Skript als Besitzer mit uneingeschränktem Zugriff. Tests im Spiel durchführen. Code mit Besitzerbeschränkung anhand eines hochgeladenen Builds und eines zweiten Clients testen, da Build & Test den Inhalt nur auf dem lokalen Client bereitstellt. |

## Verwandte Themen [#related]

[Skriptausführung](architecture.md) erläutert Inhaltstypen und Objektreferenzen, [Weltberechtigungen](world-permissions.md) die vom Spieler gewährten Berechtigungen und [CVR-API](api/cvr-bindings.md) die Regeln für die einzelnen CVR-Aufrufe.
