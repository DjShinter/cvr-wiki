---
title: WASM-Release-Builds von CCK 4.0.0
description: Änderungen in den WASM-Builds des CCK von 4.0.0 Release-WASM.28 bis Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

In der Build-Reihe `Release-WASM.N` des CCK 4.0.0 brachte Release-WASM.32 die umfangreichste Änderung. In diesem Build wurde der Serializer grundlegend überarbeitet.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

Dies war der erste Build mit dem Paketnamen `CCK_4.0.0_Release-WASM.28.unitypackage`, in dem das Präfix `Preview.N` entfiel. Branch und Build-ID gingen aus der Ankündigung nicht hervor.

**Laut Entwicklerbeitrag** sollen Ausnahmen jetzt leichter verständlich sein. Dazu werden alle Ausnahmen in eine `ScriptException` mit aussagekräftigerer `ToString`-Ausgabe eingebettet. Die Ausgabe nennt den Pfad zur Quelldatei, die Zeilennummer und die betroffene Quellcodezeile und enthält die Aufrufliste mit den einzelnen Frames.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[Bestätigt]** Der Vergleich von `CCK_4.0.0_Preview.27-WASM.27.unitypackage` und `CCK_4.0.0_Release-WASM.28.unitypackage` ergibt eine einzige funktionale Änderung am CCK-Quellcode, und zwar in `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

Das CCK legt hier lediglich die neue Version des Laufzeitmoduls fest. Weil der Code zum Einbetten der Ausnahmen im automatisch heruntergeladenen WASM-Modul (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`) liegt, enthält der Quellcode des CCK-Pakets keine `ScriptException`.

Die übrigen abweichenden Inhalts-Hashes betreffen rund 194 `*Links`-Dateien sowie `RegisterLinks.TMPro` und gehen auf die erneute Generierung durch den Binder zurück. Gegenüber WASM.27 haben sich lediglich die Dateimetadaten geändert. Der Inhalt ist zeilenweise identisch, und da keine Dateien hinzukamen oder entfielen, enthalten beide Pakete 1135 Einträge.

**[Nicht angekündigt]** Der Paketname änderte sich von `CCK_4.0.0_Preview.27-WASM.27.unitypackage` zu `CCK_4.0.0_Release-WASM.28.unitypackage`. Die Ankündigung erwähnte die Umbenennung nicht. Im Archiv ist dies der erste Build ohne das Präfix `Preview.N`.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata veröffentlichte den Build am 12. Mai 2026 ohne Angabe von Branch oder Build-ID.

**Laut Entwicklerbeitrag** funktioniert die Ausnahmebehandlung jetzt auch in Projekten mit umfangreichem Code.

Der Build korrigiert die mit WASM.28 eingeführte Behandlung von Ausnahmen über `ScriptException`, die bei großen Gastmodulen versagen konnte.

**[Bestätigt]** Im Vergleich von `CCK_4.0.0_Release-WASM.28.unitypackage` und `CCK_4.0.0_Release-WASM.29.unitypackage` weist allein `WasmBuildUtility` eine Änderung auf.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Der Binder hat diesmal **keine** `*Links`-Dateien neu erzeugt. Die Bindungen sind bytegenau mit WASM.28 identisch, was sich etwa am unveränderten Hash von `AnimatorLinks` zeigt. Da keine Dateien hinzugekommen oder entfallen sind, enthalten beide Pakete weiterhin 1135 Einträge. Die Korrektur liegt vollständig im Laufzeitmodul `0.0.67`, das das CCK jetzt fest vorgibt.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata veröffentlichte den Build am 12. Mai 2026, rund drei Stunden nach WASM.29. Die Ankündigung enthielt weder einen Branch noch eine Build-ID.

**Laut Entwicklerbeitrag** wurden zahlreiche Fehler bei mathematischen Typen von Unity behoben.

Die Korrektur betrifft die mit Preview.16-WASM.19 eingeführten Typen aus `Unity.Mathematics` wie `float3` und `quaternion`, bei denen das zuvor funktionierende Marshalling zwischen Gast und Host fehlerhaft geworden war.

**[Bestätigt]** Wie schon beim Wechsel von .28 auf .29 zeigt der Vergleich von `CCK_4.0.0_Release-WASM.29.unitypackage` und `CCK_4.0.0_Release-WASM.30.unitypackage` nur eine Änderung an `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Der Binder hat keine Dateien neu erzeugt. Da auch keine Dateien hinzugekommen oder entfallen sind, bleibt es bei 1135 Einträgen. Die Korrektur liegt im Laufzeitmodul `0.0.68`.

**[Beobachtet]** In WASM.28, .29 und .30 steigt jeweils nur die fest vorgegebene Version des Laufzeitmoduls, von `0.0.66` über `0.0.67` auf `0.0.68`. Weil sich im Quellcode des CCK-Pakets funktional nur diese eine Zeile ändert, gilt die [Übersicht der API-Bindungen](/wasm/api/bindings-surface/) für WASM.28 auch für .29 und .30. Erst WASM.31 ändert den Umfang der API-Bindungen wieder.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid veröffentlichte den Build mit der ID **23402374** im Branch `feature_wasm`.

**Laut Entwicklerbeitrag** stehen nun Bindungen für die Typen `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` und `UnityEngine.WheelCollider` sowie das Attribut `UnityEngine.RequireComponent` bereit. Die überarbeitete Umleitung von Unity-Ereignissen berücksichtigt jetzt auch Eigenschaften, die direkt im Ziel-`Behaviour` liegen. Das war vor allem bei Zugriffen auf `enabled` relevant. Mehrere nicht unterstützte Ereignisse werden nun ohne Wirkung übersprungen, sodass die Umleitung keinen fehlerhaften Zustand mehr verursacht.

**[Bestätigt]** Der Vergleich von `CCK_4.0.0_Release-WASM.30.unitypackage` und `CCK_4.0.0_Release-WASM.31.unitypackage` ergibt **drei neue Dateien**.

| Datei | Inhalt und Registrierung |
| --- | --- |
| `JointSpringLinks` | Automatisch generierte Datei, die über `JointSpringLink.BindFunctions` in `RegisterLinks.UnityEngine` registriert wird. |
| `WheelColliderLinksManual` | Manuell geschriebene Datei, die auch `WheelFrictionCurve` anbindet. Daher gibt es keine eigene Datei für `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Manuell geschriebene Datei für das Struct, das `WheelCollider.GetGroundHit` zurückgibt. Die Datei wurde mit ausgeliefert, blieb im Entwicklerbeitrag aber unerwähnt. |

Insgesamt kommen damit **vier** gebundene Typen hinzu (`JointSpring`, `WheelCollider`, `WheelFrictionCurve` und `WheelHit`), wodurch die [Übersicht der API-Bindungen](/wasm/api/bindings-surface/) von 285 auf 289 Typen wächst.

Über die Neugenerierung hinaus ändern sich `WasmBuildProcessor` (Umleitung von Unity-Ereignissen), `BindingManager`, `TypeMap` und `WasmAccessManager` (Registrierung und Zugriff für die neuen Typen und das Attribut `RequireComponent`) sowie `RegisterLinks.UnityEngine` und `RegisterLinks.CVR`. Hinzu kommt die CCK-Komponente `ABI.CCK.Components.CVRWheelController` in `Assembly-CSharp.dll`, die `WheelFrictionCurve` verwendet.

Weil sich beim Einfügen neuer Typen die Typ-IDs verschieben, hat der Binder 126 `*Links`-Dateien neu erzeugt. Die Zahl der Einträge steigt von 1135 auf 1138, ohne dass eine Datei entfällt. Die fest vorgegebene Version des Laufzeitmoduls wechselt von `0.0.68` auf **`0.0.71`** und überspringt dabei die internen Zwischenversionen `0.0.69` und `0.0.70`.

**[Beobachtet]** `WheelCollider` und `WheelHit` sind über manuell geschriebene Shims (`*LinksManual`) angebunden, ebenso wie `Debug`, `GameObject`, `GraphicsBuffer` und `Object`. Der Quellcodegenerator kann diese Typen nicht automatisch anbinden. Bei WheelCollider betrifft das etwa überladene Methoden und Methoden mit `out`-Parametern wie `GetGroundHit(out WheelHit)`. Weil `RequireComponent` ein Attribut ist, erscheint es nicht in der Liste der aufrufbaren Typen. Der Build berücksichtigt es jetzt bei der Prüfung erforderlicher Komponenten.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

Die Ankündigung enthielt keine `Build ID`. Da der Entwicklerbeitrag nicht im Wortlaut erhalten ist, beruht dieser Abschnitt auf dem Paketvergleich mit WASM.31.

Der Vergleich von `CCK_4.0.0_Release-WASM.31.unitypackage` und `CCK_4.0.0_Release-WASM.32.unitypackage` ergibt die folgenden Änderungen.

Die Basisversion des CCK steigt von `4.0.0` auf `4.0.1`. Die Änderung steht in `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Die bisherige statische Eigenschaft `CCK_UNITYPACKAGE_NAME` wird durch die Methode `GetUnityPackageName(bool isWasm = false)` ersetzt. Bei einem Aufruf durch die WASM-Tools ergänzt die Methode das Suffix `_WASM`. Das Suffix `.<PreviewNumber>` ergänzt sie beim Releasetyp `Preview`. Der nächste Preview-Build könnte daher unter dem Namen `CCK_WASM_4.0.1_Preview.1.unitypackage` erscheinen, während bisher das Muster `CCK_4.0.0_Preview.N-WASM.M.unitypackage` galt. Für die aktuellen `Release`-Builds bleibt der Dateiname `CCK_4.0.0_Release-WASM.<n>.unitypackage` erhalten, da bei `ReleaseType == Release` keine Preview-Nummer angehängt wird.

Die neue Implementierung von `WasmSerializer` folgt den Regeln von Unity für den Vergleich mit null. Bei Feldern mit Objekttyp sieht die Verarbeitung jetzt so aus.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

Das hier verwendete `return` wird in WASM.33 durch `continue` ersetzt. Die frühere Implementierung konvertierte den Wert direkt zu `UnityEngine.Object` und prüfte `obj == null`. Dabei gelangte der spezielle Wert, den Unity für zerstörte, aber nicht tatsächlich auf null gesetzte Objekte verwendet, unbemerkt in die Serialisierung.

In `WasmSerializedObject` wurden rund 40 Zeilen umgebaut. Referenzen stehen jetzt in Wrappern, wie die folgende Änderung am Build-Prozessor zeigt.

Beim Umleiten von Referenzen greift `WasmBuildProcessor` über `serializedObject.references[i]` jetzt auf einen Wrapper mit der Eigenschaft `.Value` zu. Der entsprechende Code ändert sich wie folgt.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Die Referenz wird in den allgemeineren Typ `object` konvertiert, die Instanz-ID stammt aus dem aufgelösten `WasmBehaviour b` und die Zuweisung erfolgt über `.Value`. Auch nachgelagerter Code muss dieses Feld über `.Value` lesen, etwa wenn die Laufzeitumgebung das serialisierte Objekt lädt.

Der Menüeintrag für `CVRLineRendererHelper` wurde korrigiert.

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Die falsche Bezeichnung war in einer früheren Version beim Kopieren des Eintrags aus `CVRLeg` entstanden.

Auch die Binärdatei `WasmSourceGenerator.dll` wurde aktualisiert. Ein zeilenweiser Vergleich ist daher nicht möglich. Vermutlich berücksichtigt die neue Version die Wrapper mit `.Value` und die Änderungen am Serializer.

Bei `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` und `CCK_CVRParameterStreamEditorEntries` hat sich durch die Neugenerierung der Hash geändert, obwohl der Code zeilenweise identisch geblieben ist.

Die fest vorgegebene Version des Laufzeitmoduls wechselt von `0.0.71` auf **`0.0.72`**, diesmal ohne eine Zwischenversion zu überspringen. Zwar wurden 127 `*Links`-Dateien neu erzeugt, doch weder kamen Dateien hinzu noch entfielen welche. Die Gesamtzahl bleibt bei 1138 Einträgen.

**[Beobachtet]** Seit WASM.31 sind keine `*Links`-Dateien hinzugekommen oder entfallen, sodass der Umfang der API-Bindungen unverändert bleibt. Die [Übersicht der API-Bindungen](/wasm/api/bindings-surface/) für WASM.31 mit 289 Typen gilt weiterhin.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

Dieser Hotfix baut auf WASM.32 auf. Es wurde keine `Build ID` veröffentlicht, und der genaue Wortlaut des Entwicklerbeitrags ist nicht erhalten.

Der zeilenweise Vergleich zeigt Änderungen in zwei Dateien.

In `WasmSerializer` behebt der Wechsel von `return` zu `continue` einen Fehler bei der Nullprüfung. WASM.32 verwendete `return` in den Schleifen, die die einzelnen Elemente von Arrays und Listen serialisieren.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Mit `return` brach das erste Null-Element einer Liste die gesamte Serialisierung ab, sodass nachfolgende Elemente ohne Meldung fehlten und Speicherdaten mit einem Null-Element im Array an dieser Stelle abgeschnitten wurden. `continue` überspringt nur das betreffende Element. Das ist die für Anwender am deutlichsten spürbare Änderung in .32 und .33. Fehlende Einträge in Speicherdaten nach einem Update auf .32 gingen auf diesen Fehler zurück.

`WasmBuildProcessor` serialisiert jetzt alle Behaviours vorab und verwendet anschließend die gespeicherten Ergebnisse. Zuvor wurde die folgende Anweisung für jedes Ziel einzeln ausgeführt.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Die neue Fassung greift auf die vorab serialisierten Daten zu.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Da der Build-Prozessor jedes Behaviour genau einmal serialisiert und das Ergebnis wiederverwendet, entfallen doppelte Arbeit und mögliche Abweichungen zwischen den Zielen, falls der Zustand des Serializers zu unterschiedlichen Ergebnissen führen könnte.

**[Bestätigt]** Die Vorgabe für das Laufzeitmodul **bleibt bei `0.0.72`**, weil `WasmBuildUtility` unverändert ist. Der Hotfix betrifft allein den Editor-Teil des CCK, sodass die Korrekturen keinen neuen Laufzeit-Build erfordern.

**[Beobachtet]** Der Umfang der API-Bindungen entspricht weiterhin WASM.31 und .32, sodass auch die Übersicht der API-Bindungen gültig bleibt.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata veröffentlichte den Build am 13. Juni 2026 ohne Angabe einer Build-ID.

**Laut Entwicklerbeitrag** ist die Serialisierung von `UnityEngine.AnimationCurve` nun korrigiert. Da die Änderung inkompatibel ist, müssen sämtliche WASM-Inhalte neu erstellt werden.

Die Korrektur betrifft zwei Dateien.

**[Bestätigt]** Referenzen auf `AnimationCurve` und `Gradient` werden jetzt korrekt serialisiert. Dazu erhält `WasmSerializedObject.ReferenceEntry` eigene `[SerializeField]`-Felder für `AnimationCurve` und `Gradient` sowie zwei neue Werte für `ReferenceKind`. Zuvor landeten diese Werte im Feld für verwaltete Objekte mit `[SerializeReference]`, über das Unity diese Typen nicht speichert. Der Quellcodekommentar bezeichnet das als „yet more unity edge cases“. Die Korrektur behebt das Problem, dass Kurven- oder Farbverlaufsfelder eines `WasmBehaviour` zur Laufzeit leer blieben.

Das CCK setzt die Vorgabe für das Laufzeitmodul von `0.0.72` auf `0.0.73` herauf.
