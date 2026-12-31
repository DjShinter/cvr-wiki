---
title: Lebenszyklus eines Skripts
description: "Start von ChilloutVR-WASM-Skripten: Reihenfolge von Konstruktor, Awake, OnEnable und Start, Ausführung pro Frame, Verhalten beim Entfernen oder Neuladen."
tags: [wasm, lifecycle]
source: "WasmScripting.WasmRuntimeBehaviour (Assembly-CSharp.dll)"
sourceHash: "1db24a98b7f5"
---

Ein WASM-Skript folgt der aus Unity bekannten Reihenfolge (`Awake`, `OnEnable`, `Start`, anschließend die Frame-Ereignisse). Zuvor werden in einigen zusätzlichen Schritten die Inspector-Werte übernommen. Weltskripte laufen auf allen Clients, Avatar- und Prop-Skripte jedoch nur auf Clients, deren Inhaltsfilter Scripts die Ausführung erlaubt. Der folgende Ablauf beschreibt den Lebenszyklus eines Skripts vom Laden bis zum Entfernen sowie die Testmöglichkeiten.

## Start der Skripte [#when-your-scripts-start]

| Inhalt | Start des Moduls |
| --- | --- |
| Welt | Beim Laden der Weltszene, bevor `Awake` an einem Objekt in der Szene ausgeführt wird. |
| Prop | Beim Laden des Props, bevor es erscheint. |
| Avatar | Beim Laden des Avatars für einen Spieler, bevor er erscheint. |

Beim ersten Laden eines Moduls kompiliert der Client es und legt eine kompilierte Kopie im Cache ab, sodass sich derselbe Inhalt später schneller laden lässt.

Beim Start des Moduls erstellt das Spiel zunächst alle Skripte des Inhalts, sowohl an aktiven als auch an inaktiven Objekten. Sobald die Objekte aktiv sind, folgen die üblichen Unity-Callbacks:

1. Das Spiel erstellt jedes Skriptobjekt mit `new` und führt dabei den Konstruktor und die Feldinitialisierer aus. Die Inspector-Werte liegen zu diesem Zeitpunkt noch nicht vor.
2. Das Spiel übernimmt nacheinander die beim Build gespeicherten Inspector-Werte für jedes Skript und ruft unmittelbar nach der Übernahme jeweils dessen `OnAfterDeserialize` auf. Bei anderen Skripten können die Werte zu diesem Zeitpunkt noch fehlen. Daher dürfen in `OnAfterDeserialize` keine Felder anderer Skripte gelesen werden.
3. Für jedes aktive Objekt wird `Awake` ausgeführt, gefolgt von `OnEnable`, sofern die Komponente aktiviert ist.
4. Bei aktivierter Komponente läuft `Start` vor dem ersten `Update` des Skripts.
5. Die Frame-Ereignisse beginnen.

Da die Schritte 1 und 2 für alle Skripte vor dem ersten Aufruf von `Awake` abgeschlossen sind, lassen sich in `Awake` Verweise auf andere Skripte sicher verwenden. Deren Felder enthalten bereits die Inspector-Werte. Bei einem Skript an einem inaktiven Objekt finden die Schritte 1 und 2 beim Laden statt, während `Awake` erst bei der ersten Aktivierung des Objekts läuft. Auch bei einer deaktivierten Komponente an einem aktiven Objekt wird `Awake` ausgeführt. `OnEnable` und `Start` folgen erst bei der Aktivierung der Komponente. Beim Deaktivieren und erneuten Aktivieren werden `OnDisable` und `OnEnable` aufgerufen, `Awake` und `Start` hingegen nur einmal.

Konstruktor, Feldinitialisierer und `OnAfterDeserialize` erfordern besondere Sorgfalt, da eine Ausnahme an dieser Stelle das gesamte Modul stoppt (siehe [Skriptausführung](architecture.md#when-your-script-throws)). Sie sollten daher nur einfache Initialisierungen enthalten. Die eigentliche Logik gehört in `Awake` oder `Start`.

Das folgende Skript protokolliert jeden Schritt, sodass sich die Reihenfolge im Spiellog nachvollziehen lässt:

```csharp
using UnityEngine;
using WasmScripting;

public partial class LifecycleLogger : WasmBehaviour
{
    public string label = "A";
    private int frames;

    public LifecycleLogger()  { Debug.Log("[Life] constructor, label is still the default"); }
    void OnAfterDeserialize() { Debug.Log("[Life] OnAfterDeserialize, label = " + label); }
    void Awake()              { Debug.Log("[Life] Awake " + label); }
    void OnEnable()           { Debug.Log("[Life] OnEnable " + label); }
    void Start()              { Debug.Log("[Life] Start " + label); }

    void Update()
    {
        if (frames++ < 2) Debug.Log("[Life] Update " + label);
    }

    void OnDisable()          { Debug.Log("[Life] OnDisable " + label); }
    void OnDestroy()          { Debug.Log("[Life] OnDestroy " + label); }
}
```

## Ereignisse pro Frame [#every-frame]

Jedes aktivierte Skript an einem aktiven Objekt erhält die von ihm definierten Frame-Ereignisse.

| Ereignis | Zeitpunkt |
| --- | --- |
| `FixedUpdate` | Nullmal oder mehrmals pro Frame beim Physikschritt. Da die Schrittdauer von der eingestellten Framerate des Spielers bzw. der Bildwiederholrate des Headsets abhängt, sollte `Time.fixedDeltaTime` ausgelesen werden, anstatt von 0,02 s auszugehen. |
| `PostFixedUpdate` | Nach jedem Physikschritt, sobald das Spiel und alle anderen Skripte ihr `FixedUpdate` abgeschlossen haben. |
| `Update` | Einmal pro Frame. |
| `PostUpdate` | Nachdem das Spiel und alle anderen Skripte `Update` abgeschlossen haben. |
| `LateUpdate` | Einmal pro Frame nach der Animation. |
| `PostLateUpdate` | Nach `LateUpdate`, sobald das Spiel die Pose aller Spieler für den aktuellen Frame festgelegt hat. Hier lassen sich die endgültigen Knochen- und Blickpositionen auslesen. |
| `OnInputReady` | Einmal pro Frame, sobald das Spiel die Eingaben für diesen Frame erfasst hat. |

Spielereignisse wie `OnPlayerJoined`, `OnPropSpawned` oder eine Netzwerknachricht treffen zwischen diesen Ereignissen ein, sobald das Spiel sie auslöst. Frame-Ereignisse und die meisten Spielereignisse erreichen nur aktivierte Skripte an aktiven Objekten. `OnWorldPermissionsChanged` erreicht dagegen alle Skripte einer Welt. Trigger- und Kollisionsereignisse erreichen wie in Unity auch deaktivierte Skripte. Die Seite [Ereignisse](events.md) enthält alle Ereignisse mit ihrem Auslösezeitpunkt.

Innerhalb eines Ereignisses laufen die Skripte in keiner festgelegten Reihenfolge. `[DefaultExecutionOrder]` lässt sich zwar kompilieren, hat im aktuellen CCK aber keine Wirkung (siehe [Ausführungsreihenfolge](events.md#execution-order)).

## Ausführende Clients [#who-runs-your-code]

Jeder Client in der Instanz lädt die Welt sowie alle Props und Avatare, die durch die Filter seines Spielers nicht blockiert werden. Weltskripte laufen auf jedem Client. Avatar- und Prop-Skripte werden nur ausgeführt, wenn der Inhaltsfilter Scripts des Spielers dies zulässt. Er lässt sich unter Settings im Tab Content Filters getrennt für Avatare und Props einstellen. Standardmäßig dürfen Skripte des eigenen Avatars und der eigenen Props sowie der Inhalte von Freunden ausgeführt werden. Ist ein Spieler mit dem Avatarträger bzw. dem Spieler, der das Prop gespawnt hat nicht befreundet, erhält sein Client keine Kopie des betreffenden Skripts. Wird die Anzeige eines Avatars über Self Moderation erzwungen, laufen dessen Skripte auf dem Client dieses Spielers unabhängig vom Filter. Bei Props gilt diese Ausnahme nicht. Welten unterliegen keinem solchen Filter.

Beim Entfernen eines Skripts erhalten weder die Ersteller des Inhalts noch der Spieler eine Benachrichtigung. Der Avatar oder das Prop funktioniert auf diesem Client ohne das Skript, empfängt dessen Netzwerknachrichten nicht und sendet auch keine. Aussehen und Funktion des Inhalts sollten daher auch ohne Skript akzeptabel sein. Ist Enable Verbose Logging unter Content Filter (Experimental settings) aktiviert, erscheinen im Log dieses Spielers Meldungen wie `Destroying WasmRuntimeBehaviour on <name>.` und `Destroying WasmVMAnchor on <name>.`

Änderungen an der Skriptkopie eines Clients erreichen andere Clients ausschließlich durch eine Übertragung über das [Netzwerk](networking.md). Mit `WasmUtils.GetOwnerContext()` lässt sich der Besitzerkontext einer Kopie ermitteln:

| Inhalt | `GetOwnerContext()` auf dem Client des Besitzers | Auf allen anderen Clients |
| --- | --- | --- |
| Welt | `Any` | `Any` |
| Prop | `Self` auf dem Client des Spielers, der das Prop gespawnt hat | `Other` |
| Avatar | `None` im aktuellen Spiel-Build, auch beim Avatarträger | `None` |

Bei einem Prop sollte die Skriptkopie des Spielers, der es gespawnt hat, Entscheidungen treffen und die anderen Clients darüber informieren. Da in einer Welt alle Clients dasselbe Skript ausführen, muss ein zuständiger Spieler festgelegt werden. Üblicherweise wird der Spieler mit der niedrigsten Netzwerk-ID gewählt, da alle Clients so unabhängig zum selben Ergebnis kommen (siehe [Auswahl des zuständigen Spielers](networking.md#authority-patterns)). `Networking.GetInstanceOwner()` liefert im aktuellen Spiel-Build keinen gültigen Spieler und eignet sich daher nicht als Grundlage für diese Auswahl.

Bei einem später beitretenden Spieler wird der Inhalt neu geladen. Seine Kopie beginnt mit Schritt 1 des obigen Ablaufs und den Inspector-Werten, unabhängig vom bereits erreichten Zustand der anderen Clients. Später beitretende Clients sollten daher den aktuellen Zustand beim zuständigen Spieler anfragen. In einer Welt wird `OnPlayerJoined` auch für jeden bereits anwesenden Spieler ausgelöst, weil der Client die Welt vor der Verbindung mit der Instanz lädt. Props und Avatare werden erst geladen, wenn diese Spieler bereits vorhanden sind, und erhalten für sie kein `OnPlayerJoined`. Ihre erste Spielerliste sollte daher aus `Player.GetAllPlayers()` in `Start` aufgebaut werden. In beiden Fällen sind bereits erfasste Spieler zu überspringen.

## Zur Laufzeit erstellte Skripte [#scripts-created-while-running]

Ein Weltskript kann mit `Instantiate` Objekte kopieren. Jedes Skript an der Kopie wird neu erstellt und erhält die beim Build gespeicherten Inspector-Werte anstelle der aktuellen Feldwerte des Originals. Anschließend laufen wie bei jedem anderen Skript `Awake`, `OnEnable` und `Start`. Als Vorlage eignet sich ausschließlich ein Objekt im Inhalt selbst, da sich Prefab-Assets aus dem Projekt nicht verwenden lassen.

`gameObject.AddComponent<MyScript>()` mit einer eigenen Skriptklasse löst im aktuellen Spiel-Build in Welt- und Prop-Skripten eine Ausnahme aus (der Aufruf funktioniert nur im Testmodus des CCK im Editor). Stattdessen lässt sich das Skript in Unity als deaktivierte Komponente am Objekt hinzufügen und bei Bedarf aktivieren. Dann läuft `OnEnable`, gefolgt von `Start` vor dem nächsten `Update`.

## Ende der Skriptausführung [#when-scripts-stop]

`SetActive(false)` an einem Objekt oder `enabled = false` an einem Skript ruft `OnDisable` auf. Bis zur erneuten Aktivierung erhält das Skript keine Frame-Ereignisse mehr. `Destroy` an einem Objekt des eigenen Inhalts (in Welt- und Prop-Skripten) ruft am Ende des Frames `OnDisable` und `OnDestroy` an dessen Skripten auf.

In folgenden Fällen wird der gesamte Inhalt entfernt:

| Inhalt | Zeitpunkt der Entfernung |
| --- | --- |
| Prop | Wenn der Spieler, der das Prop gespawnt hat, es löscht, ein Skript `Prop.Destroy()` aufruft oder das Spiel es entfernt, sowie beim Verlassen der Instanz. |
| Avatar | Wenn der Avatarträger den Avatar wechselt oder die Instanz verlässt. Auf dem Client eines Betrachters auch dann, wenn der Avatar aufgrund der Entfernung oder der Begrenzung angezeigter Avatare für 60 Sekunden (Standardwert) ausgeblendet war. Bei erneuter Anzeige beginnt der Ladevorgang wieder mit Schritt 1. |
| Welt | Wenn der Spieler die Welt verlässt, einer anderen Instanz beitritt oder die Welt neu lädt. |

Unity zerstört daraufhin die Objekte des Inhalts, während das Spiel im selben Schritt das Modul entfernt. Zu diesem Zeitpunkt eignen sich `OnDisable` und `OnDestroy` für Aufräumarbeiten innerhalb des eigenen Moduls. Nachrichten, die beim Entfernen des Moduls noch in der Sendewarteschlange liegen, werden verworfen. Wichtige Informationen müssen daher früher an andere Spieler gesendet werden. Feldwerte und `static`-Felder gehen mit dem Modul verloren. Soll ein Weltskript Daten bis zum nächsten Besuch erhalten, muss es diese im [Dateispeicher](file-storage.md) speichern.

Beim Entladen einer Welt setzt das Spiel auch globale Einstellungen zurück, die Weltskripte geändert haben können, etwa `Time.timeScale`, Schwerkraft, Schatteneinstellungen, globale Shader-Werte und NavMesh-Daten (siehe [Grenzwerte](limits.md#guards)). Beim erneuten Laden der Welt beginnt das Modul wie beim ersten Besuch mit Schritt 1 und den Inspector-Werten. Die Auswahl des Spielers bei der Berechtigungsabfrage der Welt bleibt über mehrere Besuche hinweg erhalten (siehe [Weltberechtigungen](world-permissions.md)).

## Test des Lebenszyklus [#testing-the-lifecycle]

Über Build & Test im CCK Control Panel lässt sich eine Welt oder ein Avatar erstellen und auf dem eigenen Client in ChilloutVR laden, wo die tatsächlichen Regeln des Spiels gelten. Da Build & Test im aktuellen Spiel-Build keine Props spawnt, muss ein Prop zum Testen seines Skripts hochgeladen und gespawnt werden. Auch der Testmodus des CCK im Unity-Editor führt die Skripte aus. Er lässt sich im Tab Builder des CCK Control Panels über die kleine Pfeilschaltfläche rechts neben dem Auswahlfeld Selected Content und den Menüpunkt Test in PlayMode starten. Exit PlayMode im selben Menü beendet ihn. Die Ausgaben von `Debug.Log` erscheinen in der Unity-Konsole. Dort laufen jedoch alle Skripte im Besitzerkontext mit vollständigem Zugriff, sodass Zugriffsfehler oder Ausnahmen, die ein Avatarskript im Spiel auslöst, im Editor nicht sichtbar werden.

Über Build & Test erstellte Inhalte existieren nur auf dem eigenen Client. Eine Testwelt wird in eine lokale Testinstanz ohne weitere Spieler geladen, und ein Testavatar wird anderen Spielern nicht angezeigt. Für alle Tests, die vom ausführenden Client abhängen, muss der Inhalt hochgeladen und dieselbe Instanz über einen zweiten Client betreten werden, beispielsweise mit einem zweiten Konto oder gemeinsam mit einem Freund. Bei einem selbst gespawnten Prop liefert der eigene Client `Self` und der andere `Other`. Erst auf dem zweiten Client lässt sich die Sicht eines später beitretenden Spielers prüfen. Mit der Standardeinstellung des Filters Scripts führt der Client eines Freundes die Avatar- und Prop-Skripte aus, der eines fremden Spielers dagegen nicht. Weitere Skriptkopien lassen sich auf dem Client eines Freundes (oder bei der Einstellung Show für Scripts) testen. Die Darstellung für alle übrigen Spieler lässt sich auf dem Client eines Spielers prüfen, der nicht mit dem Avatarträger oder dem Spieler, der das Prop gespawnt hat, befreundet ist, oder indem dort Scripts auf Hide eingestellt wird.

Das Spiellog muss vor dem Neustart des Spiels gesichert werden, da es bei jedem Start ersetzt wird. Die Seite [Compilerfehler und Debugging](errors-and-debugging.md) beschreibt den Speicherort und die relevanten Logzeilen.

## Verwandte Themen [#related]

Die Seite [Ereignisse](events.md) enthält alle Ereignisse mit ihren Signaturen. Die Seite [Skriptausführung](architecture.md) erklärt, welche Daten die Skripte gemeinsam nutzen und wie sich Ausnahmen auswirken. Die [Serialisierung](serialization.md) beschreibt, welche Inspector-Werte in die Felder gelangen, und die Seite [Netzwerk](networking.md) erläutert die Synchronisierung zwischen Clients.
