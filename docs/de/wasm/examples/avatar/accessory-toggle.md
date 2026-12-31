---
title: "Umschalten von Avatar-Zubehör"
description: "Zwei Möglichkeiten zum Umschalten von Avatar-Zubehör im aktuellen Spiel-Build: ein Toggle in Advanced Settings ohne Skript oder ein tragbares Prop, dessen Skript die Zubehörteile durchschaltet und die Auswahl für Betrachter synchronisiert, bei denen das Skript läuft."
tags: [wasm, examples, avatar]
source: docs/examples/avatar/AccessoryToggle.cs
sourceHash: "c1fd3da0fdae"
---

Dieses Beispiel blendet Zubehör wie Hüte, Brillen oder einen Schwanz am Avatar ein und aus. Da ein Skript direkt auf dem Avatar dies im aktuellen Spiel-Build nicht leisten kann, kommen zwei Verfahren zum Einsatz. Ein Toggle unter Advanced Settings des Avatars funktioniert ganz ohne Code. Bei der Skriptvariante wird ein Prop am Avatar getragen, dessen Skript die Zubehörteile mit der Sprinttaste durchschaltet und die Auswahl für Betrachter synchronisiert, bei denen das Skript läuft.

## Einschränkungen für Skripte auf Avataren [#why-the-script-is-not-on-the-avatar]

Im aktuellen Spiel-Build scheitert das Umschalten von Zubehör per Avatarskript an drei voneinander unabhängigen Einschränkungen, von denen jede für sich bereits ausreicht.

Erstens schlagen sämtliche Lese- und Schreibzugriffe auf Unity-Objekte in einem Avatarskript fehl, selbst auf untergeordnete Objekte des eigenen Avatars. `GameObject.SetActive`, `Renderer.enabled` und `transform` lösen jeweils eine Ausnahme aus, deren Meldung die Ursache nennt, etwa `requires Self scope, the target object is ExternalContent.` beim Schreibzugriff oder `requires Any owner context, this script runs as None.` beim Lesezugriff.

Zweitens gibt `WasmUtils.GetOwnerContext()` auf jedem Client `None` zurück, sodass sich Avatarträger und Betrachter auf diesem Weg nicht unterscheiden lassen. Der Vergleich von `Avatar.GetCurrentAvatar().GetWearer()` mit `LocalPlayer.PlayerObject` funktioniert dagegen.

Drittens kommen Netzwerknachrichten zwischen der Kopie des Avatars auf dem Client des Trägers und den Kopien auf den übrigen Clients in keiner Richtung an. Die Kopien auf den Clients zweier Betrachter können Nachrichten austauschen. Der Avatarträger, der die Auswahl bestimmen soll, ist davon ausgeschlossen.

Die [Beispiele im Avatarkontext](index.md#what-runs-on-an-avatar-today) führen die weiterhin verfügbaren Aufrufe auf.

## Toggle in Advanced Settings ohne Skript [#without-a-script-advanced-settings-toggle]

Zum Ein- und Ausblenden von Objekten eignet sich ein Toggle. Damit lässt sich beliebig viel Zubehör ohne Code verwalten, auch im Standardbranch des Spiels.

1. Das Wurzelobjekt des Avatars auswählen und die Komponente `CVR Avatar` öffnen.
2. Advanced Settings aufklappen und einen Eintrag hinzufügen. Als Typ Toggle auswählen, einen Namen wie `Hat` vergeben und Default Value deaktiviert lassen, falls der Hut zunächst ausgeblendet sein soll.
3. Unter Autogeneration Options den Hut zu GameObject Targets hinzufügen.
4. Den Vorgang für jedes Zubehörteil wiederholen und anschließend Create Controller auswählen, damit das CCK die Animator-Layer und Parameter erzeugt.

Im Spiel erscheint der Toggle unter Advanced Settings des Avatars im Quick Menu. Das Spiel synchronisiert den Parameter, sodass alle Betrachter einschließlich später beitretender Spieler denselben Zustand sehen. Soll jeweils nur ein Zubehörteil sichtbar sein, eignet sich ein Dropdown-Eintrag mit einer Option pro Zubehörteil.

## Tragbares Zubehör-Prop mit Skript [#with-a-script-a-wearable-accessory-prop]

Ein Skript bietet sich für zusätzliche Logik an, etwa das Durchschalten per Taste oder Timer oder die Reaktion auf andere Spieler. Ein Prop unterstützt alle hierfür benötigten Funktionen. `WasmUtils.GetOwnerContext()` liefert `Self` auf dem Client des Spielers, der das Prop gespawnt hat, und `Other` auf allen übrigen Clients. `SetActive` funktioniert auf jedem Client für die untergeordneten GameObjects des Props, und jede Kopie desselben gespawnten Props empfängt die Nachrichten der anderen Kopien.

Die Auswahl ist nur für Betrachter sichtbar, deren Inhaltsfilter Scripts die Ausführung des Prop-Skripts zulässt. Bei der Standardeinstellung gilt dies für den Spieler selbst und seine Freunde. Auf den übrigen Clients fehlt die Skriptkopie, und das Prop erscheint im ursprünglichen Zustand mit sämtlichen Zubehörteilen deaktiviert. Soll das Zubehör auch für Spieler außerhalb der Freundesliste sichtbar sein, eignet sich der oben beschriebene Toggle in Advanced Settings.

### Szeneneinrichtung (Prop) [#scene-setup-prop]

1. Ein leeres GameObject als Wurzelobjekt des Props anlegen und eine Komponente `CVR Spawnable` hinzufügen.
2. Die Zubehörteile als untergeordnete GameObjects anlegen und deaktiviert lassen. Das Skript aktiviert das jeweils ausgewählte Teil.
3. Dem Wurzelobjekt eine Komponente `CVR Attachment` hinzufügen. Attachment Type auf Bone und Bone Type auf Head (oder den für das Zubehör vorgesehenen Knochen) setzen und einen kleinen Wert für Max Attachment Distance wählen, damit sich das Prop nur in unmittelbarer Nähe des Knochens befestigen lässt.
4. Dem Wurzelobjekt einen Collider und ein `CVR Pickup Object` hinzufügen, damit sich das Prop greifen lässt.
5. Ein `CVR Interactable` mit einer Aktion für den Trigger `OnPickupDrop` hinzufügen, deren Operation Method Call die Methode `CVRAttachment.Attach` aufruft, sowie eine Aktion für `OnPickupGrab`, die `CVRAttachment.DeAttach` aufruft. [CVR Attachment](/cck/components/cvr-attachment) erläutert die Felder.
6. Die Komponente `AccessoryToggle` zum Wurzelobjekt hinzufügen und die Zubehörteile in `Accessories` ziehen. `Active Index` bestimmt das beim Spawnen sichtbare Zubehörteil, bei `-1` ist keines sichtbar.

Nach dem Spawnen lässt sich das Prop greifen, an den Kopf halten und loslassen. Anschließend folgt es dem Avatar auf jedem Client.

### Codeausschnitt [#code-highlights]

```csharp
void Update()
{
    if (!_isSpawner) return;
    // Detect the press from this frame and the last, see the note below.
    bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
    if (down && !_wasDown) Cycle();
    _wasDown = down;
}

private void HandleMessage(Player sender, Span<byte> message)
{
    if (message.Length < 1 || sender == null) return;
    var r = new BufferReader(message);
    r.Read(out byte tag);
    if (tag == MSG_REQUEST)
    {
        if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
        return;
    }
    if (tag != MSG_SET_INDEX) return;
    Player spawner = GetSpawner();
    if (spawner == null || sender != spawner) return;
    r.Read(out int idx);
    Apply(idx);
}
```

### Erkennung des Tastendrucks im Skript [#why-the-press-is-detected-by-hand]

`CVRInput.GetButtonDown` liefert so lange true, wie die Taste gedrückt bleibt, während Unitys `Input.GetButtonDown` nur im Frame des Drückens true liefert. Im aktuellen CCK-Modul liefern `CVRInput.WasPressedThisFrame` und `WasReleasedThisFrame` bei jedem Wechsel des Tastenzustands true, sowohl beim Drücken als auch beim Loslassen. Ein kurzer Tastendruck würde deshalb zweimal zum nächsten Zubehörteil wechseln. Das Skript speichert den Zustand des vorigen Frames in `_wasDown` und reagiert nur im Frame des Drückens. `CVRInput.GetButtonDown(CVRButton.Sprint) && !CVRInput.WasButtonDown(CVRButton.Sprint)` erzielt denselben Effekt ohne zusätzliches Feld. Die [Besonderheiten von CVR Input](/wasm/api/cvr-input/#caveats-in-module-0086) erläutern dieses Verhalten ausführlicher.

### Eingabeverarbeitung beim Spieler, der das Prop gespawnt hat [#why-only-the-spawner-reads-input]

`CVRInput` enthält stets die Eingaben des lokalen Spielers des jeweiligen Clients. Auf dem Client eines Betrachters stammt der Druck auf die Sprinttaste daher vom Betrachter selbst. `Update` beendet die Verarbeitung vorzeitig, wenn das Skript auf einem anderen Client als dem des Spielers läuft, der das Prop gespawnt hat. So bleibt die Auswahl des Zubehörs allein bei diesem Spieler.

### Absenderprüfung [#why-verify-the-sender]

Jeder Client kann `MSG_SET_INDEX` senden. Jede Kopie akzeptiert die Nachricht ausschließlich von `Prop.GetCurrentProp().GetSpawner()`, damit andere Spieler das Zubehör nicht umschalten können.

### Zustandsabfrage durch Betrachter [#why-viewers-ask-for-the-state]

Ein später beitretender Spieler lädt das Prop erst nach dem letzten Versand an alle Clients und hat die Nachricht daher verpasst. Statt den Zeitpunkt der Empfangsbereitschaft schätzen zu müssen, sendet seine Kopie eine Anfrage mit `MSG_REQUEST` aus `Start` an den Spieler, der das Prop gespawnt hat. Dieser antwortet ausschließlich dem anfragenden Spieler. Weil die Anfrage von der Kopie des Betrachters selbst ausgeht, kann sie erst ankommen, wenn diese Kopie läuft und die Antwort empfangen kann.

## Test im Spiel [#test-it]

Im aktuellen Spiel-Build spawnt Build & Test keine Props (ChilloutVR zeigt "Loading local test prop" an, ohne dass etwas erscheint). Das Prop muss daher hochgeladen werden. Zum Prüfen, ob die Sprinttaste die Zubehörteile durchschaltet, genügt es, das Prop auf dem eigenen Client zu spawnen und zu befestigen. Für den Test der Synchronisierung werden zwei Clients in derselben Instanz benötigt, etwa ein weiterer Spieler oder ein zweites Konto. Das Prop wird auf dem ersten Client gespawnt und befestigt. Damit das Prop-Skript auch auf dem zweiten Client läuft, muss der zweite Spieler mit dem ersten befreundet sein oder den Filter Scripts für Props auf Show einstellen.

1. Auf dem Client des Spielers, der das Prop gespawnt hat, die Sprinttaste drücken. Das Zubehör wechselt auf beiden Clients.
2. Auf dem zweiten Client die Sprinttaste drücken. Das Zubehör bleibt unverändert, weil nur die Eingaben des Spielers zählen, der das Prop gespawnt hat.
3. Mit dem zweiten Client die Instanz verlassen und erneut beitreten. Seine Kopie fragt das aktuelle Zubehörteil ab und zeigt es an.

Falls das Skript keine Wirkung zeigt, lassen sich im Spiellog (siehe [Spiellogs](/logs/)) die vom Skript ausgelösten Ausnahmen nachschlagen.

## Hinweise zur Umsetzung und häufige Fehler [#tips-and-common-mistakes]

Der Besitzerkontext sollte einmalig in `Start` abgefragt werden und bestimmen, ob Eingaben verarbeitet werden. Für Nachrichten empfiehlt sich `Reliable`, weil eine verlorene Änderung am Zubehör schnell auffällt und sich mit geringem Aufwand erneut senden lässt. Bei jeder Nachricht vom Typ `MSG_SET_INDEX` sollte der Absender geprüft und der Index vor der Verwendung auf den gültigen Bereich begrenzt werden. Das Attribut `[WasmSerialized]` an `activeIndex` übernimmt das im Inspector gewählte Zubehörteil als Startzustand ins Spiel. Da `Cycle` mit `[ExternallyVisible]` markiert ist, lässt sich die Methode auch über ein `CVR Interactable` oder eine Schaltfläche am Prop aufrufen. Wirksam ist nur der Aufruf auf dem Client des Spielers, der das Prop gespawnt hat.

Im aktuellen Spiel-Build muss das Skript auf dem Prop bleiben. Am Wurzelobjekt des Avatars löst `SetActive` eine Ausnahme aus, die Besitzerprüfung schlägt stets fehl und die Nachrichten des Avatarträgers erreichen keinen anderen Client. Auch das Umschalten von Objekten außerhalb des Props schlägt fehl, weil ein Prop-Skript nur Objekte im eigenen Prop ändern kann. Nachrichten sollten sparsam gesendet werden (das Skript sendet nur aus `Cycle` und als Antwort auf eine Anfrage, nie bei jedem `Update`). In Code, der in jedem Frame ausgeführt wird, sollte `Debug.Log` vermieden werden.

## Prüfung im Skriptvalidator [#validator]

Das Skript lässt sich im [Skriptvalidator](../../validator.mdx) im Kontext Prop prüfen, weil es keine Aufrufe verwendet, die Welten vorbehalten sind. Im Kontext Avatar meldet der Validator, dass `GameObject.SetActive` eine Ausnahme auslöst. Aus diesem Grund befindet sich das Skript auf einem Prop.

## Erweiterungen des Beispiels [#extending-it]

Für benannte Outfits lässt sich `int activeIndex` durch eine Outfit-Nummer ersetzen, die jeweils einer Gruppe untergeordneter GameObjects zugeordnet ist. Zum Umschalten per Handgeste lassen sich `CVRInput.GripLeft` und `CVRInput.GripRight` abfragen und `Cycle` bei einer frei wählbaren Kombination aufrufen. Für einen eigenen Ton je Zubehörteil lässt sich über eine untergeordnete `AudioSource` in `Apply` ein einmaliges Geräusch abspielen.

## Vollständiger Quellcode [#full-source]

Das Skript ist für ein Prop vorgesehen und steht auch unter [/assets/examples/avatar/AccessoryToggle.cs](/assets/examples/avatar/AccessoryToggle.cs) zum Download bereit.

```csharp
using System;
using UnityEngine;
using WasmScripting;
using CVR;

public partial class AccessoryToggle : WasmBehaviour
{
    public GameObject[] accessories;

    [WasmSerialized] private int activeIndex = -1;

    private const byte MSG_SET_INDEX = 1;
    private const byte MSG_REQUEST = 2;

    private bool _isSpawner;
    private bool _wasDown;

    void Start()
    {
        // Self on the spawner's client, Other on every viewer.
        _isSpawner = WasmUtils.GetOwnerContext() == CVRScriptOwnerContext.Self;
        Networking.OnReceiveMessage += HandleMessage;
        Apply(activeIndex);
        // A viewer whose copy of the prop just loaded asks the spawner for the current accessory.
        if (!_isSpawner) RequestState();
    }

    void OnDestroy()
    {
        Networking.OnReceiveMessage -= HandleMessage;
    }

    void Update()
    {
        if (!_isSpawner) return;
        // WasPressedThisFrame also fires on release in the current module, so detect the press here.
        bool down = CVRInput.GetButtonDown(CVRButton.Sprint);
        if (down && !_wasDown) Cycle();
        _wasDown = down;
    }

    [ExternallyVisible]
    public void Cycle()
    {
        if (!_isSpawner || accessories == null || accessories.Length == 0) return;
        int next = activeIndex + 1;
        if (next >= accessories.Length) next = -1; // -1 means nothing is shown
        Apply(next);
        SendIndex(next, null);
    }

    private void Apply(int idx)
    {
        if (accessories == null) return;
        if (idx < -1 || idx >= accessories.Length) return;
        activeIndex = idx;
        for (int i = 0; i < accessories.Length; i++)
        {
            if (accessories[i] != null) accessories[i].SetActive(i == idx);
        }
    }

    private void SendIndex(int idx, short[] targets)
    {
        using var w = new BufferWriter(8);
        w.Write(MSG_SET_INDEX);
        w.Write(idx);
        Networking.SendMessage(w, targets, SendType.Reliable);
    }

    private void RequestState()
    {
        Player spawner = GetSpawner();
        if (spawner == null) return;
        using var w = new BufferWriter(4);
        w.Write(MSG_REQUEST);
        Networking.SendMessage(w, new short[] { spawner.GetNetworkId() }, SendType.Reliable);
    }

    private void HandleMessage(Player sender, Span<byte> message)
    {
        if (message.Length < 1 || sender == null) return;
        var r = new BufferReader(message);
        r.Read(out byte tag);

        if (tag == MSG_REQUEST)
        {
            // Only the spawner answers, and only to the player who asked.
            if (_isSpawner) SendIndex(activeIndex, new short[] { sender.GetNetworkId() });
            return;
        }

        if (tag != MSG_SET_INDEX) return;

        // Accept changes only from the prop's spawner.
        Player spawner = GetSpawner();
        if (spawner == null || sender != spawner) return;

        r.Read(out int idx);
        Apply(idx);
    }

    private static Player GetSpawner()
    {
        Prop current = Prop.GetCurrentProp();
        return current != null ? current.GetSpawner() : null;
    }
}
```

## Verwandte Themen [#related]

Die [Beispiele im Avatarkontext](/wasm/examples/avatar/) führen die derzeit verfügbaren Aufrufe für Avatarskripte auf. Der [Leitfaden zum Prop-Skripting](/wasm/prop-scripting/) behandelt Eingaben und Besitzverhältnisse bei Props. Das [Würfelbeispiel](/wasm/examples/prop/dice-roller/) nutzt dieselbe Synchronisierung auf Anfrage. Die Seite [CVR Input](../../api/cvr-input.md) beschreibt die Regeln für Lese- und Schreibzugriffe auf Eingaben, die Seite [Berechtigungen](../../permissions.md) erläutert das Zugriffsmodell.
