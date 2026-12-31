---
title: API-Referenz
description: "ChilloutVR-WASM-API: Aufrufe, Angaben zu Welt-, Prop- und Avatar-Verfügbarkeit in der Typreferenz, erlaubte Objektänderungen und verweigerte Aufrufe."
tags: [wasm, api, reference]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "39eabaf4caf3"
---

Neben gewöhnlichem C# können Skripte auf Basis von `WasmBehaviour` die ChilloutVR-API, die Hilfsfunktionen in `WasmScripting` und einen großen Teil der Unity-API nutzen. Diese Seite beschreibt ihren Umfang, die Angaben zur Verfügbarkeit in der Typreferenz, die zulässigen Objektänderungen und das Verhalten bei Aufrufen, die im jeweiligen Inhaltstyp nicht funktionieren.

Die Referenz bezieht sich auf CCK 4.0.3-Preview.2-WASM (WASM-Modul 0.0.86 des CCK) und den Spiel-Build public-scripting vom 31. Dezember 2026 (Build 27800895).

## Verfügbare Aufrufe [#what-you-can-call]

| Bereich | Namensräume | Umfang | Referenz |
| --- | --- | --- | --- |
| ChilloutVR-API | `CVR` | `Player`, `LocalPlayer`, `LocalPlayer.CharacterController`, `Avatar`, `AvatarPoint`, `Prop`, `Portal`, `World`, `WorldSettings`, `CVRInput` sowie `Networking` und `SendType` (im Build unter `CVR` und in Unity unter `WasmScripting`, daher beide Namensräume importieren) | [CVR-API](cvr-bindings.md) |
| Hilfsfunktionen für Skripte | `WasmScripting` | `WasmBehaviour`, `FileStorage`, `WorldPermissions`, `WasmUtils`, `BufferWriter`, `BufferReader` sowie Serialisierungs- und Ereignisattribute | [CVR-API](cvr-bindings.md), [BufferReader und BufferWriter](buffer-reader-writer.md), [Verfügbare Attribute](available-attributes.md) |
| Unity-API | `UnityEngine`, `UnityEngine.UI`, `TMPro`, `UnityEngine.AI`, `Unity.AI.Navigation`, `UnityEngine.Animations`, `UnityEngine.Rendering`, `UnityEngine.Playables`, `UnityEngine.EventSystems` | Rund 320 Typen für Transforms, Physik, Rendering, Audio, Animation, Benutzeroberflächen, Text und Navigation | [Umfang der UnityEngine-API](unity-surface.md), [Typreferenz](/wasm/api/types/), [Übersicht der API-Bindungen](bindings-surface.mdx) |
| Gewöhnliches C# | `System` und die übrigen .NET-Bibliotheken | Mathematik, Zeichenketten, Collections, LINQ und Unity-Werttypen wie `Vector3`, `Quaternion` und `Color` | Läuft ohne Aufruf des Spiels innerhalb des Skripts und funktioniert daher in allen Inhaltstypen |

Andere APIs wie `Application`, `PlayerPrefs` oder Coroutinen fehlen vollständig. Unter [Nicht verfügbare APIs](not-exposed.md) sind häufige Einschränkungen und Alternativen aufgeführt.

## Kompilierbarer Code in Unity und im Build [#write-code-that-compiles-in-unity-and-in-the-build]

Ein Skript wird zweimal kompiliert. Unity kompiliert es gegen die API des CCK, damit es sich bearbeiten lässt und seine Felder im Inspector belegt werden können. Beim Erstellen des Builds kompiliert das CCK es erneut gegen die API, die das Spiel ausführt, das WASM-Modul 0.0.86 des CCK. Maßgeblich ist die zweite Kompilierung, da die beiden APIs nicht vollständig übereinstimmen.

| In Unity | Im Build | Vorgehen |
| --- | --- | --- |
| Unity-API-Elemente ohne Bindung wie `StartCoroutine`, `Invoke`, `Application`, `PlayerPrefs`, `Resources`, `[TextArea]`, `[ContextMenu]` | Fehlen. Der Build scheitert meist mit CS0103, CS0117, CS0246 oder CS1061 | Auf diese Elemente verzichten und Attribute, die nur Unity betreffen, innerhalb von `#if !CVR_SCRIPTING_ENVIRONMENT` verwenden |
| `Networking` und `SendType` liegen in `WasmScripting` | Liegen in `CVR` | `using CVR;` und `using WasmScripting;` angeben und die unqualifizierten Namen verwenden |
| `WasmAccessDeniedException` existiert | Existiert unter diesem Namen nicht | `Exception` abfangen, siehe [Abfangbare Fehler](#errors-you-can-catch) |
| `CVRFile.Bytes` ist ein `byte[]` | Ist ein `Span<byte>` | Als Span verwenden |
| `CVR.CVRCamera` existiert | Fehlt | Nicht verwenden, siehe [CVR-Kameras](cvr-camera.md) |
| `CVR.CVRClone`, `CVR.CVRUtils`, `CVR.WasmVM` fehlen | Existieren | Den betreffenden Code innerhalb von `#if CVR_SCRIPTING_ENVIRONMENT` verwenden. Nur `CVRUtils.CrashVM()` hat eine Wirkung, siehe [Grenzwerte](../limits.md#what-a-call-that-runs-over-does) |
| `CVRLayers` liegt in `ABI_RC.Core` | Heißt `CVR.CVRLayers` | Die Layer-Nummern aus [Layer](/cck/layers#the-layer-table) verwenden |

Ein Namenskonflikt tritt bei beiden Kompilierungen auf. Wenn `using CVR;` und `using UnityEngine;` gemeinsam verwendet werden, ist `Avatar` mehrdeutig, da sowohl `CVR.Avatar` als auch `UnityEngine.Avatar` gemeint sein können. Ohne die Angabe `CVR.Avatar` scheitert die Kompilierung mit CS0104.

Der Build definiert je nach Inhaltstyp eines der Präprozessorsymbole `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` oder `CVR_SCRIPTING_CONTEXT_AVATAR`. Mit `#if CVR_SCRIPTING_CONTEXT_WORLD` lässt sich somit Code, der nur für Welten bestimmt ist, vom Prop-Build ausschließen. Unity definiert keines dieser Symbole. Zur Laufzeit lässt sich der Inhaltstyp über `WasmUtils.GetObjectContext()` ermitteln.

`CVR_SCRIPTING_ENVIRONMENT` ist in jedem Build definiert und in Unity nie. Mit `#if CVR_SCRIPTING_ENVIRONMENT` lassen sich daher Namen, die ausschließlich im Build existieren, vor Unity verbergen. `#if !CVR_SCRIPTING_ENVIRONMENT` schließt Code aus dem Build aus, der nur Unity betrifft (siehe [Präprozessorsymbole](../authoring.md#compile-defines)).

## Angaben auf den Typseiten [#reading-a-type-page]

Für jeden gebundenen Typ gibt es eine Seite in der [Typreferenz](/wasm/api/types/). Jedes API-Element trägt drei Kennzeichnungen, je eine für Welt-, Prop- und Avatarskripte.

| Kennzeichnung | Bedeutung |
| --- | --- |
| Works | Der Aufruf wird ausgeführt. Die Spalte Access gibt an, welche Objekte zulässig sind |
| Limited | Nur bestimmte Überladungen, nur der Lesezugriff oder nur der Schreibzugriff funktionieren hier |
| Does nothing | Das API-Element ist nur in Welten verfügbar. In Props und Avataren lässt es sich kompilieren, bleibt aber ohne Wirkung und liefert einen Standardwert |
| Throws | Der Aufruf löst hier eine Ausnahme aus. In Avataren betrifft dies jedes API-Element mit Zugriffsprüfung |

| Access | Bedeutung |
| --- | --- |
| none | Keine Prüfung, daher auch in Avatarskripten verfügbar |
| any target | Beliebige Objekte zulässig. In Welten und Props löst die Prüfung keine Ausnahme aus, in Avataren immer |
| own or other content | Eigene und fremde Inhalte in der Szene sind zulässig. Ein Prefab-Asset führt zu einer Ausnahme |
| own content only | Eine Ausnahme wird ausgelöst, wenn das Objekt nicht zum eigenen Inhalt gehört |
| spawner's copy only | Bei einem Prop darf nur die Skriptkopie des Spielers, der es gespawnt hat, den Aufruf ausführen. Weltskripte erfüllen diese Bedingung immer |

Für Lese- und Schreibzugriffe auf dieselbe Eigenschaft gelten häufig unterschiedliche Regeln. `Transform.position` lässt sich auch bei fremden Inhalten lesen, aber nur bei eigenen Inhalten setzen. Die [Übersicht der API-Bindungen](bindings-surface.mdx) bietet dieselben Angaben zu allen API-Elementen in einer gemeinsamen Suche und zeigt außerdem, welche Komponententypen das Spiel auf Avataren, Props und Welten beibehält.

## Eigene Inhalte [#your-own-content]

Bei den meisten Aufrufen, die auf ein Objekt zugreifen, wird zunächst geprüft, zu welchem Inhalt das Objekt gehört.

| Skript auf | Eigene Inhalte |
| --- | --- |
| Einer Welt | Alle Objekte in der Szene der Welt, einschließlich der dort per Skript erstellten Objekte |
| Einem Prop | Das Wurzelobjekt des Props und alle untergeordneten Objekte |
| Einem Avatar | Im aktuellen Spiel-Build keine nutzbaren Objekte, siehe unten |

Alle übrigen Objekte zählen zu den fremden Inhalten, darunter Spieler und ihre Avatare, andere Props, Portale und spielinterne Objekte. Fremde Inhalte lassen sich meist lesen, während Änderungen eine Ausnahme auslösen. Bei Prefab-Assets, die sich in keiner Szene befinden, werden sämtliche Aufrufe einschließlich Lesezugriffen und `Instantiate` verweigert. Um Kopien in einer Welt zu spawnen, lässt sich stattdessen ein deaktiviertes Vorlagenobjekt in der Szene platzieren und instanziieren. Statische API-Elemente wie `Physics.Raycast` oder `Time.time` haben kein Zielobjekt, sodass ihre Verfügbarkeit ausschließlich vom Inhaltstyp des Skripts abhängt.

Prop-Skripte laufen auf jedem Client, der das Prop geladen hat und dessen Inhaltsfilter Scripts die Ausführung zulässt (standardmäßig die Clients des Spielers, der das Prop gespawnt hat, und seiner Freunde). Als Besitzer gilt die Kopie auf dem Computer des Spielers, der es gespawnt hat. Einige Aufrufe wie `Prop.Destroy()` sind dieser Kopie vorbehalten. Der Besitzerkontext der jeweiligen Skriptkopie lässt sich über `WasmUtils.GetOwnerContext()` ermitteln. Weltskripte laufen ebenfalls auf jedem Client und erfüllen sämtliche Bedingungen zum Besitzerkontext.

Avatarskripte werden geladen und ausgeführt, erhalten im aktuellen Spiel-Build jedoch keinen Besitzerkontext, sodass jeder Aufruf mit Zugriffsprüfung eine Ausnahme auslöst. Das betrifft alle Unity-API-Elemente außer `Debug.Log`, `Debug.LogWarning`, `Debug.LogError`, `Object.ToString` und `Object.GetHashCode` sowie sämtliche CVR-Aufrufe, die Änderungen vornehmen. Gewöhnliches C#, die meisten CVR-Getter (mit Ausnahme von `Player.GetUserId()` und `GetUsername()`), `Networking`, `CVRInput` und Prüfungen mit `== null` funktionieren weiterhin. Die Typreferenz kennzeichnet jedes API-Element entsprechend.

Vor einer Objektänderung lässt sich der Geltungsbereich mit `WasmUtils.GetScopeContext(obj)` prüfen. Für eigene Inhalte liefert die Methode `Self`, für fremde Inhalte `ExternalContent` und für Prefab-Assets `None`. Das folgende Welt- oder Prop-Skript dreht das zugewiesene Objekt nur dann, wenn es zur selben Welt oder zum selben Prop gehört.

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SafeRotator : WasmBehaviour
{
    public Transform target;   // any object, set in the inspector

    void Update()
    {
        if (target == null) return;   // never set, or destroyed since

        // Only change objects that belong to this world or prop.
        if (WasmUtils.GetScopeContext(target) != CVRScriptScopeContext.Self) return;

        try
        {
            target.Rotate(0f, 45f * Time.deltaTime, 0f);
        }
        catch (Exception e)
        {
            Exception cause = e.GetBaseException();   // debug builds wrap the error, see below
            Debug.LogWarning("SafeRotator stopped: " + cause.Message);
            target = null;
        }
    }
}
```

Der Play Mode von Unity prüft diese Einschränkungen nicht. Im Editor behandelt das CCK jedes Objekt als eigenen Inhalt und jedes Skript als Besitzer, sodass Aufrufe dort funktionieren können, obwohl sie im Spiel eine Ausnahme auslösen. Weltskripte lassen sich mit Build & Test im Spiel prüfen. Da Build & Test im aktuellen Spiel-Build keine Props spawnt, muss ein Prop hochgeladen, gespawnt und anschließend zusätzlich von einem zweiten Client geprüft werden, der es nicht gespawnt hat. Dieser Client führt das Prop-Skript nur aus, wenn der Spieler mit dem Besitzer befreundet ist oder den Filter Scripts für Props auf Show gesetzt hat.

## Verhalten bei nicht verfügbaren Aufrufen [#when-a-call-does-not-work-where-you-are]

Es gibt vier mögliche Fehlerfälle, von denen nur der erste bereits beim Build erkennbar ist.

| Verhalten | Bedingung | Auswirkung |
| --- | --- | --- |
| Der Build scheitert | Das API-Element fehlt in der API des Builds | Ein C#-Fehler in der Build-Ausgabe des CCK, meist CS0103, CS0117, CS0246 oder CS1061, obwohl Unity das Skript kompiliert hat |
| Der Aufruf bleibt ohne Wirkung | Ein nur in Welten verfügbares API-Element wird aus einem Prop- oder Avatarskript aufgerufen | Keine Fehlermeldung. Zahlen liefern 0, `bool` liefert false und Structs sind mit Nullen initialisiert. Zeichenketten und Arrays aus Unity-API-Elementen liefern `null`, während CVR-API-Elemente wie `FileStorage` leere Werte liefern. Ein Aufruf mit Objektrückgabewert liefert `null` oder ein Objekt, das zwar nicht `null` ist, aber keinem gültigen Objekt entspricht. Bei dessen Verwendung wird `Handle resolves to ..., expected ...` ausgelöst oder ein anderes Objekt des eigenen Inhalts angesprochen |
| Der Aufruf löst eine Ausnahme aus | Eine Zugriffsprüfung scheitert, ein Grenzwert wird erreicht oder das API-Element ist nicht implementiert | Eine Ausnahme mit der Meldung des Spiels, siehe unten |
| Die Skriptausführung wird abgebrochen | Ein Aufruf überschreitet sein Zeitbudget | Siehe [Grenzwerte](../limits.md) |

Gemeinsam genutzter Code, der auch in Props zum Einsatz kommen kann, sollte vor einem Aufruf, der nur in Welten verfügbar ist, den Inhaltstyp über `WasmUtils.GetObjectContext()` prüfen. Andernfalls ist im Nachhinein nicht erkennbar, dass der Aufruf ohne Wirkung blieb.

### Abfangbare Fehler [#errors-you-can-catch]

Die folgenden Meldungen treten besonders häufig auf.

| Meldung | Ursache |
| --- | --- |
| `... requires Self scope, the target object is ExternalContent.` | Das Skript hat versucht, fremde Inhalte zu ändern |
| `... requires Self or ExternalContent scope, the target object is None.` | Das Objekt ist ein Prefab-Asset |
| `... requires Any owner context, this script runs as None.` | Ein Avatarskript hat ein API-Element mit Zugriffsprüfung aufgerufen |
| `... requires Self owner context, this script runs as Other.` | Eine Prop-Skriptkopie auf einem anderen Client als dem des Spielers, der das Prop gespawnt hat, hat ein dem Besitzer vorbehaltenes API-Element aufgerufen |
| `The method or operation is not implemented.` | Das API-Element existiert, ist aber noch ohne Funktion (`World`, `Player.SetOriginPosition`) |
| `Texture dimensions are out of range ...`, `Physics.gravity magnitude is capped at 1000.` und weitere | Ein Sicherheitslimit, siehe [Grenzwerte und Sicherheitsregeln](unity-surface.md#limits-and-safety-rules) |
| `File Storage API is currently not permitted. ...` | Der Spieler hat keine Berechtigung zur Dateispeicherung erteilt |

Das erste Wort einer Meldung zur Zugriffsprüfung bezeichnet das API-Element in der Schreibweise des Spiels, beispielsweise `Transform_set_position_1` für den Setter von `Transform.position`.

Welche Ausnahme in `catch` ankommt, hängt von der Art des Builds ab. In einem normalen Build (Build & Test, Upload) erreicht jeder vom Spiel gemeldete Fehler das Skript als `WasmScripting.WasmRemoteException` mit der oben aufgeführten Meldung. Da dieser Typ nur im Build existiert, kann Unity keinen darauf zugeschnittenen `catch` kompilieren. In einem Debug-Build (Play Mode von Unity oder bei aktiviertem Debugging im `CCKWasmProjectDescriptor`) verpackt das CCK jede innerhalb von `try` ausgelöste Ausnahme vor der Übergabe an `catch`, auch Fehler aus dem eigenen Code. `e.Message` enthält dann nicht die eigentliche Meldung. Der Wrapper hat keine eigene Meldung und ohne aktivierte Reflection erscheint ein Text wie `Exception_WasThrown, ...`. Die eigentliche Ausnahme befindet sich in `e.InnerException`. Daher sollte generell `Exception` abgefangen und die Meldung wie im obigen Beispiel über `e.GetBaseException().Message` ausgelesen werden. Ein typisierter `catch` wie `catch (IndexOutOfRangeException)` greift in einem normalen Build, in einem Debug-Build jedoch nie.

Das Spiel schreibt außerdem unabhängig vom Abfangen der Ausnahme eine Zeile wie `Transform_set_position_1 threw WasmAccessDeniedException, dispatching to the wasm module to handle.` zusammen mit der vollständigen Ausnahme in sein Log. Eine nicht abgefangene Ausnahme wird ebenfalls protokolliert (bei `OnWorldPermissionsChanged` erscheint sie als `TrapException`, siehe [Weltberechtigungen](../world-permissions.md#when-your-script-learns-the-answer)). Bei einem Ereignis, das gemeinsam an alle Skripte des Inhalts geht, etwa `Update`, beendet sie außerdem das Ereignis für die übrigen Skripte. Behaviours derselben Welt oder desselben Props, für die `Update` noch aussteht, erhalten es in diesem Frame nicht.

### Gespeicherte Objektreferenzen [#objects-you-hold]

Von der API gelieferte Objekte sind Referenzen auf Spielobjekte, die für das Skript in einer Tabelle auf dem jeweiligen Client vorgehalten werden. Mit `== null` lässt sich beim Spiel prüfen, ob das Objekt noch existiert. `is null`, `?.` und `??` prüfen hingegen nur die C#-Variable. Bei einem zerstörten Objekt ergibt der Vergleich mit `null` Gleichheit, und Aufrufe auf dem Objekt lösen Ausnahmen aus.

Eine Referenz ist nur innerhalb des Skripts auf dem jeweiligen Client aussagekräftig und darf daher weder im Dateispeicher abgelegt noch in einer Netzwerknachricht versendet werden. Stattdessen lassen sich stabile Werte wie `Player.GetNetworkId()` oder der Index eines Objekts in einem eigenen Array übertragen. Über Aufrufe wie `Player.GetAllPlayers()` oder `GetComponents<T>()` zurückgegebene Arrays sind Kopien zum Zeitpunkt des Aufrufs. Bei Bedarf an aktuellen Daten muss der Aufruf wiederholt werden. Bereits abgefragte Daten sollten in Feldern gespeichert werden, damit nicht in jedem Frame erneut abgefragt werden muss (siehe [Performance](../performance.md)).

Der gesamte Code läuft auf dem Hauptthread des Spiels innerhalb des aufrufenden Ereignisses. Reflection ist standardmäßig deaktiviert und lässt sich im `CCKWasmProjectDescriptor` aktivieren, wodurch das Modul deutlich größer wird.

## Referenz nach Themen [#where-to-find-each-area]

| Aufgabe | Seite |
| --- | --- |
| Spieler, Props, Avatare und Portale finden | [CVR-API](cvr-bindings.md) |
| Den lokalen Spieler bewegen, Geschwindigkeit, Sprünge oder Schwerkraft ändern | [LocalPlayer.CharacterController](character-controller.md) |
| Spielereingaben abfragen oder überschreiben | [CVR-Eingabe](cvr-input.md) |
| Props oder andere Spieler ausblenden | [Welteinstellungen](world-settings.md) |
| Die Kamera des Spielers oder eigene Kameras verwenden | [CVR-Kameras](cvr-camera.md) |
| Daten an andere Spieler senden | [Netzwerk](../networking.md) und [BufferReader und BufferWriter](buffer-reader-writer.md) |
| Daten über einzelne Besuche hinaus speichern | [Dateispeicher](../file-storage.md) und [Weltberechtigungen](../world-permissions.md) |
| Felder im Inspector belegen, Methoden über Schaltflächen aufrufen | [Verfügbare Attribute](available-attributes.md) und [Serialisierung](../serialization.md) |
| Auf beitretende Spieler, Trigger und Eingaben reagieren | [Ereignisse](../events.md) |
| Unity-Typen verwenden und ihre Einschränkungen ermitteln | [Umfang der UnityEngine-API](unity-surface.md) |
| Ursache für fehlende APIs ermitteln | [Nicht verfügbare APIs](not-exposed.md) |
| Einzelne API-Elemente nachschlagen | [Typreferenz](/wasm/api/types/) oder [Übersicht der API-Bindungen](bindings-surface.mdx) |
