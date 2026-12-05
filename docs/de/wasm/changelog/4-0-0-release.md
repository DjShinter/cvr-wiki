---
title: Release-Builds von 4.0.0
description: WASM-Builds des CCK von 4.0.0 Release-WASM.28 bis Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Hier findest du die `Release-WASM.N`-Builds des CCK 4.0.0. Die größte Änderung in dieser Reihe brachte Release-WASM.32 mit der Überarbeitung des Serializers.

## 4.0.0-Release-WASM.28

Erster Build, der als `CCK_4.0.0_Release-WASM.28.unitypackage` erschien. Das Präfix `Preview.N` entfiel. Die Ankündigung nannte weder Branch noch Build-ID.

**Entwicklerbeitrag.** Ausnahmen sollten jetzt verständlicher sein. Alle Ausnahmen werden in eine `ScriptException` mit aussagekräftigerer `ToString`-Ausgabe verpackt. Die Ausgabe enthält jetzt den Pfad zur Quelldatei, die Zeilennummer, die betroffene Quellcodezeile und Details zu jedem Frame des Stacktraces.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[Bestätigt]** Der Vergleich von `CCK_4.0.0_Preview.27-WASM.27.unitypackage` mit `CCK_4.0.0_Release-WASM.28.unitypackage` zeigt nur eine relevante Änderung am CCK-Quellcode. Sie liegt in `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

Das CCK legt lediglich die neue Version des Laufzeitmoduls fest. Der Code, der Ausnahmen verpackt, steckt im automatisch heruntergeladenen WASM-Modul (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`). Im Quellcode des CCK-Pakets findest du daher keine `ScriptException`.

Alle anderen abweichenden Hashwerte (rund 194 `*Links`-Dateien sowie `RegisterLinks.TMPro`) stammen aus dem erneuten Lauf des Binders. Der Inhalt ist zeilenweise identisch mit WASM.27. Geändert haben sich nur die Dateimetadaten. Beide Pakete haben 1135 Einträge. Es kam keine Datei hinzu und es wurde keine entfernt.

**[Nicht angekündigt]** Der Paketname wechselte von `CCK_4.0.0_Preview.27-WASM.27.unitypackage` zu `CCK_4.0.0_Release-WASM.28.unitypackage`. Die Entwicklerankündigung erwähnte den Wechsel nicht. Im Archiv ist dies der erste Build ohne das Präfix `Preview.N`.

## 4.0.0-Release-WASM.29

Von Exterrata am 12.05.2026 veröffentlicht. Branch und Build-ID wurden nicht angegeben.

**Entwicklerbeitrag.** Die Ausnahmebehandlung funktioniert jetzt auch bei Projekten mit viel Code.

Der Build knüpft an die `ScriptException`-Änderungen aus WASM.28 an. Dort konnte der neue Wrapper für Ausnahmen bei großen Gastmodulen versagen.

**[Bestätigt]** Beim Vergleich von `CCK_4.0.0_Release-WASM.28.unitypackage` mit `CCK_4.0.0_Release-WASM.29.unitypackage` ändert sich nur `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Diesmal wurde **keine** `*Links`-Datei neu generiert. Die Bindungen sind bytegenau mit WASM.28 identisch. Beispielsweise ist der Hashwert von `AnimatorLinks` unverändert. Beide Pakete haben 1135 Einträge. Es kam keine Datei hinzu und es wurde keine entfernt. Die Korrektur steckt vollständig im Laufzeitmodul `0.0.67`, auf das das CCK jetzt festgelegt ist.

## 4.0.0-Release-WASM.30

Von Exterrata am 12.05.2026 veröffentlicht (rund drei Stunden nach WASM.29). Branch und Build-ID wurden nicht angegeben.

**Entwicklerbeitrag.** Mehrere Fehler in den mathematischen Typen von Unity wurden behoben.

Betroffen sind die Typen aus `Unity.Mathematics` (etwa `float3` und `quaternion`), die mit Preview.16-WASM.19 ins Modul kamen. Bei ihnen war das Marshalling zwischen Gast und Host nach einer Änderung fehlerhaft.

**[Bestätigt]** Der Vergleich von `CCK_4.0.0_Release-WASM.29.unitypackage` mit `CCK_4.0.0_Release-WASM.30.unitypackage` ergibt dasselbe Bild wie der Wechsel von .28 auf .29. Nur `WasmBuildUtility` ändert sich.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Der Binder hat keine Dateien neu generiert. Es kamen keine Dateien hinzu und es wurden keine entfernt. Es bleibt bei 1135 Einträgen. Die Korrektur steckt im Laufzeitmodul `0.0.68`.

**[Beobachtet]** WASM.28, .29 und .30 heben jeweils nur die Version des Laufzeitmoduls an (von `0.0.66` über `0.0.67` auf `0.0.68`). Abgesehen von dieser einen Zeile ändert sich das Verhalten des CCK-Pakets in den drei Builds nicht. Die [Bindungsübersicht](/wasm/api/bindings-surface/) für WASM.28 gilt daher auch für .29 und .30. Erst WASM.31 ändert den Umfang der Bindungen wieder.

## 4.0.0-Release-WASM.31

Branch `feature_wasm`, Build-ID **23402374**. Veröffentlicht von NotAKid.

**Entwicklerbeitrag.** Die Typen `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` und `UnityEngine.WheelCollider` sowie das Attribut `UnityEngine.RequireComponent` wurden angebunden. Beim Umleiten von Unity-Ereignissen werden jetzt auch Eigenschaften korrekt behandelt, die direkt auf dem Ziel-`Behaviour` liegen. In der Praxis betraf das vor allem `enabled`. Mehrere nicht unterstützte Ereignisse bleiben jetzt wirkungslos, statt durch die Umleitung in einen fehlerhaften Zustand zu geraten.

**[Bestätigt]** Beim Vergleich von `CCK_4.0.0_Release-WASM.30.unitypackage` mit `CCK_4.0.0_Release-WASM.31.unitypackage` kommen **3 Dateien hinzu**.

| Datei | Hinweise |
| --- | --- |
| `JointSpringLinks` | Automatisch erzeugt. Die Registrierung läuft über `JointSpringLink.BindFunctions` in `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Von Hand geschrieben. Hier ist auch `WheelFrictionCurve` angebunden, weshalb es keine eigene Datei für `WheelFrictionCurve` gibt. |
| `WheelHitLinksManual` | Von Hand geschrieben. `WheelCollider.GetGroundHit` gibt diesen Struct zurück. Er wurde mit ausgeliefert, **fehlt aber im Entwicklerbeitrag**. |

Damit kommen **4** gebundene Typen hinzu (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`). Die [Bindungsübersicht](/wasm/api/bindings-surface/) wächst von 285 auf 289 Typen.

**Relevante Quellcodeänderungen** neben den neu generierten Dateien betreffen `WasmBuildProcessor` (Umleitung von Ereignissen), `BindingManager`, `TypeMap` und `WasmAccessManager` (Registrierung und Zugriff für die neuen Typen und das Attribut `RequireComponent`) sowie `RegisterLinks.UnityEngine` und `RegisterLinks.CVR`. Dazu kommt die neue CCK-Komponente `ABI.CCK.Components.CVRWheelController` in `Assembly-CSharp.dll`, die `WheelFrictionCurve` verwendet.

126 `*Links`-Dateien wurden neu generiert. Beim Einfügen neuer Typen verschieben sich die Typ-IDs, also erzeugt der Binder die Dateien erneut. Es wurde keine Datei entfernt. Die Anzahl der Einträge steigt von 1135 auf 1138. Die festgelegte Version des Laufzeitmoduls steigt von `0.0.68` auf **`0.0.71`**. Die internen Zwischenversionen `0.0.69` und `0.0.70` wurden übersprungen.

**[Beobachtet]** `WheelCollider` und `WheelHit` sind über **von Hand geschriebene** Shims (`*LinksManual`) angebunden. Das gilt auch für `Debug`, `GameObject`, `GraphicsBuffer` und `Object`. Der Quellcodegenerator kann diese Typen nicht automatisch anbinden. WheelCollider enthält zum Beispiel überladene Methoden oder Methoden mit `out`-Parametern wie `GetGroundHit(out WheelHit)`. `RequireComponent` ist ein Attribut und erscheint daher nicht in der Liste der aufrufbaren Typen. Der Build berücksichtigt es jetzt bei der Prüfung auf benötigte Komponenten.

## 4.0.0-Release-WASM.32

Die Ankündigung nannte keine `Build ID`. Der genaue Wortlaut des Entwicklerbeitrags ist nicht erhalten. Dieser Abschnitt basiert auf dem Paketvergleich mit WASM.31.

**Beobachtete Änderungen** (vollständige Liste aus dem Vergleich von `CCK_4.0.0_Release-WASM.31.unitypackage` mit `CCK_4.0.0_Release-WASM.32.unitypackage`).

**Die Basisversion des CCK steigt von `4.0.0` auf `4.0.1`.** Die Änderung steht in `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

An die Stelle der alten statischen Eigenschaft `CCK_UNITYPACKAGE_NAME` tritt die Methode `GetUnityPackageName(bool isWasm = false)`. Bei einem Aufruf durch die WASM-Tools hängt sie `_WASM` an. Das Suffix `.<PreviewNumber>` kommt beim Releasetyp `Preview` hinzu. Der **nächste Preview-Build** könnte damit als `CCK_WASM_4.0.1_Preview.1.unitypackage` erscheinen. Das bisherige Muster war `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Für die aktuellen `Release`-Builds bleibt das Muster `CCK_4.0.0_Release-WASM.<n>.unitypackage` erhalten, weil bei `ReleaseType == Release` keine Preview-Nummer angehängt wird.

**`WasmSerializer` wurde umgeschrieben**, damit die Nullprüfung die Regeln von Unity berücksichtigt. Felder mit Objekttyp werden jetzt so verarbeitet.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

Achte auf das `return`. WASM.33 ersetzt es durch `continue`. Die alte Implementierung castete direkt nach `UnityEngine.Object` und prüfte `obj == null`. Dadurch gelangte Unitys spezieller Wert für zerstörte, aber nicht tatsächlich auf null gesetzte Objekte unbemerkt in die Serialisierung.

**`WasmSerializedObject` wurde umgebaut** (rund 40 geänderte Zeilen). Referenzen stecken jetzt in Wrappern. Das ist an der folgenden Änderung im Build-Prozessor zu sehen.

**`WasmBuildProcessor` leitet Referenzen anders um.** Die Einträge im Array, auf die der Code mit `serializedObject.references[i]` zugreift, sind jetzt Wrapper mit einer Eigenschaft `.Value`. Der Code zum Umleiten sieht so aus.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Der Typ der Referenz wird zu `object` verallgemeinert. Die Instanz-ID stammt aus dem aufgelösten `WasmBehaviour b`, und die Zuweisung läuft über `.Value`. Auch beim späteren Lesen des Felds, etwa wenn die Laufzeit das serialisierte Objekt lädt, geht der Zugriff über `.Value`.

**Menüeintrag für `CVRLineRendererHelper` korrigiert.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Der falsche Eintrag war in einer früheren Version durch Kopieren aus `CVRLeg` entstanden.

**`WasmSourceGenerator.dll`** wurde aktualisiert. Die Binärdatei lässt sich nicht zeilenweise vergleichen. Vermutlich übernimmt sie die Änderungen am Wrapper mit `.Value` und am Serializer.

Diese Dateien haben andere Hashwerte, sind aber zeilenweise identisch. Die Neugenerierung hat ihren Code nicht geändert. Betroffen sind `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` und `CCK_CVRParameterStreamEditorEntries`.

Die festgelegte Version des Laufzeitmoduls steigt von `0.0.71` auf **`0.0.72`**, diesmal ohne ausgelassene Zwischenversion. 127 `*Links`-Dateien wurden neu generiert. Es kam keine Datei hinzu und es wurde keine entfernt. Es bleibt bei 1138 Einträgen.

**[Beobachtet]** Die Bindungen haben sich seit WASM.31 nicht geändert. Es kamen keine `*Links`-Dateien hinzu und es wurden keine entfernt. Die [Bindungsübersicht](/wasm/api/bindings-surface/) für WASM.31 mit 289 Typen gilt weiterhin.

## 4.0.0-Release-WASM.33

Hotfix für WASM.32. Es wurde keine `Build ID` veröffentlicht. Der genaue Wortlaut des Entwicklerbeitrags ist nicht erhalten.

**Beobachtete Änderungen** (zwei Dateien, zeilenweiser Vergleich).

**In `WasmSerializer` wurde `return` durch `continue` ersetzt.** Die Nullprüfung aus WASM.32 verwendete `return` innerhalb der Schleifen, die die Elemente von Arrays und Listen serialisieren.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Mit `return` brach das erste Null-Element in einer Liste die *gesamte* Serialisierung ab. Alle folgenden Elemente wurden stillschweigend ausgelassen. Speicherdaten mit einem Null-Element in einem Array wurden an dieser Stelle abgeschnitten. `continue` überspringt nur dieses eine Element. **Das ist die Änderung aus .32 und .33, die sich für dich am deutlichsten bemerkbar macht.** Wenn nach dem Update auf .32 Einträge in deinen Speicherdaten fehlten, war das die Ursache.

**`WasmBuildProcessor` serialisiert alle Behaviours einmal vorab und liest die Ergebnisse bei Bedarf aus.** Zuvor stand diese Zeile direkt bei jedem Ziel.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Jetzt sieht der Code so aus.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Jedes Behaviour wird genau einmal serialisiert. Das Ergebnis wird wiederverwendet. Dadurch entfällt doppelte Arbeit, und alle Ziele erhalten dieselben Daten, auch wenn der Zustand des Serializers zu unterschiedlichen Ergebnissen führen könnte.

**[Bestätigt]** Das Laufzeitmodul **bleibt bei `0.0.72`**. `WasmBuildUtility` wurde nicht geändert. WASM.33 betrifft nur den Editor-Teil des CCK. Die Korrekturen brauchen keinen neuen Laufzeitbuild.

**[Beobachtet]** Der Umfang der Bindungen entspricht weiterhin WASM.31 und .32. Die Bindungsübersicht gilt weiterhin.

## 4.0.0-Release-WASM.34

Von Exterrata am 13.06.2026 veröffentlicht, ohne Build-ID.

**Entwicklerbeitrag.** Die Serialisierung von `UnityEngine.AnimationCurve` ist jetzt korrigiert. Das ist eine inkompatible Änderung. Du musst alle WASM-Inhalte neu bauen.

Zwei Dateien wurden geändert.

**[Bestätigt]** **Referenzen auf `AnimationCurve` und `Gradient` werden korrekt serialisiert.** `WasmSerializedObject.ReferenceEntry` erhält eigene `[SerializeField]`-Felder für `AnimationCurve` und `Gradient` sowie zwei neue Werte für `ReferenceKind`. Zuvor landeten diese Werte im Feld für verwaltete Objekte mit `[SerializeReference]`. Unity speichert diese Typen darüber nicht. Der Quellcodekommentar nennt das „yet more unity edge cases“. Wenn Kurven- oder Farbverlaufsfelder in deinem `WasmBehaviour` zur Laufzeit leer waren, behebt dieser Build das Problem.

Die festgelegte Version des Laufzeitmoduls steigt von `0.0.72` auf **`0.0.73`**.
