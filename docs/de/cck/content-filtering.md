---
title: "Inhaltsfilter"
description: "Verarbeitung von Avataren, Props und Welten beim Laden, einschließlich persönlicher Filter, blockierter Inhalte und Ersatzavatar, Shader-Filterung, Umgang mit Non-SPI-Inhalten, Kompatibilitätskorrekturen und Materialinstanzen."
tags: [cck, avatars, props, worlds, content-filter, shaders]
source: "ABI_RC.Core.Util.ContentFiltering.ContentFilter (Assembly-CSharp.dll)"
sourceHash: "2d93472bc03e"
---

Avatare, Props und Welten durchlaufen beim Laden in die Szene den Inhaltsfilter des Spiels. Er entfernt unzulässige und vom Betrachter deaktivierte Komponenten, ersetzt bei Bedarf Shader und legt Materialkopien für geladene Instanzen an. Die Filterregeln erklären, warum etwas im Editor funktioniert und im Spiel fehlt, und welche Anpassungen helfen, die vorgesehene Darstellung zu erhalten.

## Ablauf beim Laden [#the-load-pipeline]

1. Vor dem Download die Sperrgründe für den Avatarträger (Self Moderation, Inhalts-Tags und Sichtbarkeit) sowie die maximale Downloadgröße des Spielers prüfen. Einen Avatar, den niemand in der Instanz anzeigen würde, nicht herunterladen und für den Träger den Ersatzavatar verwenden.
2. Das Bundle einbinden, die Kompatibilitätsversion des Inhalts aus der API lesen und anhand des Bundle-Headers feststellen, ob der Inhalt mit Unity 2019 erstellt wurde. Aus beiden Angaben die nötigen Kompatibilitätskorrekturen bestimmen (siehe unten).
3. Den **Quelldurchlauf** einmal pro Bundle am Prefab ausführen. Alle Komponententypen ohne Regel für diesen Inhaltstyp entfernen (siehe die Positivliste unter [Zulässige Komponenten](/cck/allowed-components)). Unzulässige UnityEvent-Aufrufe deaktivieren, alle GameObject-Tags auf `Untagged` zurücksetzen, Layer korrigieren und lesbare Collider-Meshes vorbereiten.
4. Jede Kopie inaktiv instanziieren und den **Instanzdurchlauf** ausführen. Die Filtereinstellungen des Betrachters anwenden, die Grenzen pro Kopie prüfen, Avatare auf die Spieler-Layer verschieben und Materialien kopieren. Die Arbeit auf mehrere Frames verteilen, wobei alle Ladevorgänge zusammen 3 ms pro Frame erhalten.
5. Bei einer Ausnahme im Instanzdurchlauf den Avatar durch den Ersatzavatar mit der Anzeige `Error` ersetzen. Löst nur eine einzelne Komponente bei der Filterung eine Ausnahme aus, diese Komponente zerstören und den Vorgang fortsetzen.

Bei Welten laufen beide Durchgänge gemeinsam für die Szene und erneut für jedes später instanziierte Prefab. Persönliche Filtereinstellungen greifen bei Welten nicht. Die folgenden Schalter entfernen daher nichts aus einer Welt.

## Filtereinstellungen [#filter-settings]

Die Filter werden pro Spieler getrennt für Avatare und Props eingestellt. Jeder Filter speichert einen von drei ganzzahligen Werten.

| Wert | Bedeutung |
|-------|---------|
| `0` | Wird bei allen entfernt. |
| `1` | Wird entfernt, außer wenn ein Freund den Avatar trägt oder das Prop gespawnt hat. Eigene Avatare und Props werden wie die von Freunden behandelt. |
| `2` | Wird nie entfernt. |

Die Tabelle zeigt, was jeder Filter entfernt, welches Flag unter `Removable` in der Komponentenregel gesetzt wird und welche Standardwerte gelten. Sofern nicht anders angegeben, lauten die Schlüssel für Avatare `ContentFilter<Name>` und für Props `ContentFilterProps<Name>`.

| Filter (`Name`) | Flag unter `Removable` | Entfernt oder deaktiviert | Standard für Avatare | Standard für Props |
|-----------------|------------------|-----------|----------------|--------------|
| `LoudAudio` | `Audio` (1), auch `AudioFilters` | `AudioSource`, [CVR Particle Sound](/cck/components/cvr-particle-sound) und alle Audiofilter | 2 | 2 |
| `AudioFilters` | `AudioFilters` (2) | Unity-Audiofilter (Chorus, Distortion, Echo, High Pass, Low Pass, Reverb) und `SteamAudioSource` | 1 | 1 |
| `LongRangeAudio` | `LongRangeAudio` (4) | Jede `AudioSource` mit Spatial Blend unter `1` | 2 | 2 |
| `ParticleSystems` | `Particles` (8) | `ParticleSystem`, dessen Renderer und Kraftfelder | 2 | 2 |
| `Cameras` | `Cameras` (16) | `Camera`, `Projector`, [CVR Blitter](/cck/components/cvr-blitter), [CVR Blitter Controller](/cck/components/cvr-blitter-controller), [CVR Custom Render Texture Updater](/cck/components/cvr-custom-render-texture-updater), [CVR Material Data Provider](/cck/components/cvr-material-data-provider), [CVR Render Controller](/cck/components/cvr-render-controller), [CVR Texture Property Parser](/cck/components/cvr-texture-property-parser) | 2 | 2 |
| `Lights` | `Lights` (32) | `Light`, außerdem wird das Lights-Modul von Partikelsystemen abgeschaltet | 2 | 2 |
| `Collider` | `Colliders` (64) | Box Collider, Capsule Collider, Sphere Collider und Mesh Collider, an Avataren auch Wheel Collider | 2 | 2 |
| `InteractionPhysicsCollidersEnabled`, `InteractionPropsPhysicsCollidersEnabled` | `PhysicsColliders` (128) | Avatare: alle Collider außer Triggern am eigenen Avatar. Props: feste Collider. Trigger und Wheel Collider bleiben erhalten, kollidieren aber nicht mehr mit dem lokalen Spieler. | 2 | 2 |
| `InteractionPhysicsCollidersSelfEnabled` | `SelfCollision` (256) | Feste Collider am eigenen Avatar | nur eigener Avatar | |
| `InteractionPhysicsCollisionEnabled`, `InteractionPropsPhysicsCollisionEnabled` | `PhysicsCollision` (512) | Partikelkollision mit dem lokalen Spieler-Layer | 2 | 2 |
| `DynamicBone` | `DynamicBones` (1024) | Dynamic Bone sowie Bone Cloth und Bone Spring von Magica Cloth | 2 | 2 |
| `DynamicMesh` | `DynamicMesh` (2048) | Mesh Cloth von Magica Cloth | 2 | 2 |
| `DynamicBoneCollision` | `DynamicsColliders` (4096) | Collider von Dynamic Bone und Magica Cloth | 2 | 2 |
| `InteractionMovementParentEnabled` (gemeinsam) | `MovementParent` (8192) | [CVR Movement Parent](/cck/components/cvr-movement-parent) | 2 | 2 |
| `VideoPlayers` | `VideoPlayer` (16384) | [CVR Video Player](/cck/components/cvr-video-player) | nur Props | 1 |
| `WindZones` | `WindZone` (32768) | Windzonen von Unity und Magica | nur Props | 2 |
| `FluidVolumes` | `FluidVolume` (65536) | [Fluid Volume](/cck/components/fluid-volume) | nur Props | 2 |
| `GravityZones` | `GravityZone` (131072) | [Gravity Zone](/cck/components/gravity-zone) | nur Props | 1 |
| `CustomShaders` | `CustomShaders` (262144) | Ersetzt Shader, ohne Komponenten zu entfernen (siehe unten) | 2 | 2 |
| `Scripts` | `Scripts` (524288) | Verhindert den Start von Lua-Skripten | 1 | 1 |

Wird ein Avatar über **Show** in Self Moderation ausdrücklich angezeigt, bleiben Kameras, Lichter, Dynamic Bones, Dynamic Mesh, Dynamik-Collider und Skripte auch bei entsprechenden Filtereinstellungen erhalten. Die Filter für Audio, Partikel, Collider und Shader greifen weiterhin.

Skripte sind nur in den Skripting-Branches relevant. Im Standard-Branch `public` fehlen Einträge für die Lua- und WASM-Komponenten in der Positivliste. Deshalb werden sie aus allen Avataren, Props und Welten entfernt.

Verbleibende Collider an Avataren erhalten einen kinematischen `Rigidbody` ohne Schwerkraft, sofern noch keiner vorhanden ist. Feste Collider unter dem Hüftknochen des eigenen Avatars werden immer entfernt, damit sie den lokalen Spieler nicht verschieben. Partikel von Avataren und Props kollidieren nie mit Layer 2 (`Ignore Raycast`). Die Kollisionskraft wird auf `1000000` begrenzt.

## Grenzen bei der Filterung [#limits-applied-while-filtering]

Einige Komponenten werden je geladener Kopie gezählt. Überschüssige Komponenten werden entfernt. Pro Avatar oder Prop sind 100 Audioquellen und 100 Audiofilter zulässig, pro Prop außerdem ein Videoplayer. Die übrigen Grenzwerte und die optionalen Grenzen der experimentellen Einstellung Advanced Safety stehen unter [Inhaltsgrenzen](/cck/content-limits).

## Blockierte Inhalte und Ersatzavatar [#blocked-content-and-the-fallback-avatar]

Kann oder darf ein Avatar nicht geladen werden, erscheint an seiner Stelle der Ersatzavatar des Spiels. Er zeigt den Grund als Text an. Die Gründe stammen aus dem Flag-Enum `ABI_RC.Systems.ContentLoading.BlockReasons`.

| Grund | Wert | Text auf dem Ersatzavatar | Ursache |
|--------|-------|-----------------------------|-------|
| `NotLoggedIn` | 1 | Not Logged In | Eigener Avatar im Anmelderaum. |
| `AvatarRemoved` | 2 | Avatar Removed | Der Avatar ist nicht mehr verfügbar. |
| `LoadFailed` | 4 | Failed to load Avatar | Das Spawnen aus dem Bundle ist fehlgeschlagen. |
| `BundleLoadFailed` | 8 | Bundle Load Failure | Das AssetBundle konnte nicht geladen werden. |
| `AsyncError` | 16 | Async Error | Nach dem Filtern ist eine Einrichtungsaufgabe fehlgeschlagen. |
| `FilterError` | 32 | Error | Der Inhaltsfilter hat eine Ausnahme ausgelöst. |
| `Incompatible` | 64 | Content Incompatible | Die API kennzeichnet den Avatar als inkompatibel (falsche Plattform, nicht unterstützte Version oder kein gültiger Schlüssel). |
| `MaxSize` | 128 | Blocked by Max Size | Die Datei überschreitet `ContentFilterMaxDLSize` des Spielers (in MB, `0` bedeutet unbegrenzt). |
| `SelfModeration` | 512 | Avatar Blocked by Self Moderation | Der Betrachter hat den Avatarträger oder diesen Avatar blockiert. |
| `Hidden` | 1024 | Avatar Blocked by Visibility | Der Betrachter hat den Avatar ausdrücklich ausgeblendet. |
| `MatureContent` | 2048 | Avatar Blocked for Mature Content | Der Avatar trägt `Explicit` oder `Gore` und Inhalte für Erwachsene sind beim Betrachter deaktiviert. |
| `Visibility` | 4096 | Avatar Blocked by Visibility | `ContentFilterVisibility` des Betrachters blendet Avatare von Nichtfreunden oder von allen Spielern aus. |
| `Explicit` bis `Jumpscare` | 8192 bis 1048576 | Avatar Blocked by (Namen der Tags) | Der Avatar trägt einen vom Betrachter gefilterten Tag (siehe unten). |

Der Ersatzavatar wird auf denselben Spieler-Layern wie ein regulärer Avatar platziert und durchläuft denselben Instanzdurchlauf. Bei Props gibt es kein Ersatzmodell. Ein blockiertes Prop wird nicht gespawnt, und der Grund erscheint als HUD-Meldung, etwa „Prop Blocked by Self Moderation“, „Blocked by Max Size“ oder als Liste der Tags. Die Größenprüfung für Props verwendet `ContentFilterPropsMaxDLSize`. Eigene Props umgehen den Sichtbarkeitsfilter. Vom System gespawnte Props werden nie blockiert.

## Inhalte für Erwachsene und Inhalts-Tags [#mature-content-and-content-tags]

Die beim Upload festgelegten Metadaten können die Tags `Gore`, `Horror`, `Jumpscare`, `Explicit` (Nacktheit), `Suggestive`, `Violence`, `FlashingEffects`, `LoudAudio`, `ScreenEffects` und `LongRangeAudio` enthalten. Das Spiel prüft sie in dieser Reihenfolge.

1. Einen ausdrücklich ausgeblendeten Avatar oder ein solches Prop als `Hidden` blockieren.
2. Inhalte mit `Explicit` oder `Gore` als Inhalte für Erwachsene behandeln. Fehlt die Freischaltung im Konto oder ist die Einstellung deaktiviert, den Inhalt als `MatureContent` blockieren. Anzeigen über Self Moderation hebt diese Sperre nicht auf.
3. Ab dieser Prüfung ausdrücklich eingeblendete Inhalte anzeigen.
4. Bei `Explicit`, `Suggestive`, `FlashingEffects`, `ScreenEffects`, `Violence`, `Gore`, `Horror` und `Jumpscare` den Inhalt blockieren, wenn der zugehörige Filter den Inhalt dieses Avatarträgers oder Prop-Erstellers ausblendet. Für `Explicit` und `Gore` gilt standardmäßig `0`, für die übrigen `2`.
5. Zuletzt den Sichtbarkeitsfilter anwenden.

Die Tags `LoudAudio` und `LongRangeAudio` blockieren nie ganze Avatare oder Props. Die Audiofilter in der obigen Tabelle wirken unabhängig von den Tags auf die betreffenden Komponenten.

Bei Avataren lassen sich einzelne GameObjects über [Advanced Tagging](/cck/components/cvr-avatar) kennzeichnen. Im Instanzdurchlauf zerstört das Spiel jedes Objekt, dessen Eintrag einen vom Betrachter gefilterten Tag enthält, und aktiviert dessen `fallbackGameObject`. Einträge mit `Explicit` oder `Gore` werden auch bei deaktivierten Inhalten für Erwachsene entfernt. Fehlt die Freischaltung im Konto, geschieht dies bereits im Quelldurchlauf.

## Filterung benutzerdefinierter Shader [#custom-shader-filtering]

Greift `CustomShaders` bei einem Avatar oder Prop, erhält jedes Material dieser Kopie eine eigene Instanz. Deren Shader wird anhand seines Namens erneut mit `Shader.Find` gesucht. Bei einem Treffer verwendet das Material den gefundenen Shader, andernfalls den Shader `Standard` von Unity. Das gilt auch für Materialien, die nur durch einen Materialwechsel in einer Animation zum Einsatz kommen. Der ursprüngliche Shader lässt sich daher auf diesem Weg nicht wiederherstellen. Die Avatar-Vorschau in den Menüs wendet nur die Filter für Partikel und benutzerdefinierte Shader an.

`Standard` übernimmt Eigenschaften mit übereinstimmenden Namen. Bei einem Material, dessen Haupttextur in `_MainTex` und dessen Farbe in `_Color` gespeichert ist, bleibt das Erscheinungsbild nach dem Wechsel ungefähr erhalten.

## Shader ohne Unterstützung für Single Pass Instanced [#shaders-without-single-pass-instanced-support]

ChilloutVR rendert VR stereoskopisch mit Single Pass Instanced (SPI). Shader für das ältere Double-Wide-Stereo-Verfahren können nur auf einem Auge sichtbar sein. Die API weist Avataren, Props und Welten eine Kompatibilitätsversion zu. Inhalte mit `NotSpi` erhalten die Korrektur `ShaderReplacement`. Welche Auswirkung das hat, hängt über `ABI_RC.Core.LegacyMitigation.NonSpiHelper` von der aktuellen Welt ab.

| Aktuelle Welt | Modus | Verfahren | Wirkung |
|---------------|-----------|----------|--------|
| Non-SPI | VR oder Desktop | Manuelles Multi-Pass-Rendering | In VR rendert für jedes Auge eine eigene Kamera, und das globale Shader-Keyword `CVR_NON_SPI_HACK` ist aktiv. Non-SPI-Avatare und -Props behalten ihre Shader. Die Shader der Welt selbst werden nie ersetzt. |
| SPI | VR | Shader-Ersatz | Bei Non-SPI-Avataren und -Props erfolgt dieselbe Namenssuche wie beim Filtern benutzerdefinierter Shader. |
| SPI | Desktop | Keines | Keine Änderung. |

Beim Wechsel zwischen Desktop und VR wird das Verfahren neu gewählt. Das Spiel ersetzt dann Shader für Inhalte, bei denen der Austausch noch aussteht. Die API kann ein Non-SPI-Bundle auch von Kompatibilitätskorrekturen ausnehmen, etwa nach seiner Verarbeitung auf dem Server. Das Spiel behandelt es dann wie modernen Inhalt. Da diese Korrekturen im Desktop-Modus nicht nötig sind, sollten Non-SPI-Inhalte stets in VR in einer modernen Welt getestet werden.

## Kompatibilitätskorrekturen für ältere Inhalte [#legacy-content-fixes]

Beim Einbinden erhält jedes Bundle eine Reihe von `ContentFixes`.

| Korrektur | Wert | Gilt für | Wirkung |
|-----|-------|------------|--------------|
| `ReadableColliderMeshes` | 1 | Jedes Bundle | Ein `MeshCollider` mit nicht lesbarem Mesh erhält eine lesbare Kopie, sofern er nicht mit den Standard-Cooking-Optionen bei gleichmäßiger Skalierung arbeitet. |
| `ShaderReplacement` | 2 | Kompatibilitätsversion `NotSpi` | Ermöglicht den oben beschriebenen Shader-Ersatz. |
| `TerrainFoliage` | 4 | Mit Unity 2019 erstellte Bundles | Wurde Gras in einer Welt mit Terrain als `Legacy Shaders/Diffuse` geladen, erhält es wieder den Bundle-Shader `Hidden/TerrainEngine/Details/WavingDoublePass`. |

Bei Welten aus Unity-Versionen vor Unity 6 sucht das Spiel auch die Shader der TextMeshPro-Materialien erneut anhand ihrer Namen.

## Materialinstanzen [#material-instancing]

Avatare und Props erhalten nur unter bestimmten Voraussetzungen Kopien ihrer Materialien. Bei der standardmäßig aktiven experimentellen Einstellung `ExperimentalContentFilterMinimalInstancing` erhält eine geladene Kopie nur für Materialien mit einer Render-Textur eine eigene Instanz. Alle Materialien werden kopiert, wenn der Inhalt ein Lua- oder WASM-Skript enthält, wenn seine Shader ersetzt werden (benutzerdefinierter Shader-Filter oder Non-SPI-Ersatz) oder wenn der Spieler die Einstellung deaktiviert. Andernfalls verwenden alle geladenen Kopien dieses Avatars oder Props das gemeinsame Material aus dem Bundle.

Render-Texturen in kopierten Materialien sowie Zieltexturen von Kameras und Videoplayern erhalten ebenfalls eigene Kopien. Custom Render Textures im Modus Realtime werden vom Spiel aktualisiert. Sobald ein Material kopiert wird, kopiert das Spiel auch den Animator Controller, damit Animationen beim Materialwechsel auf die Kopien verweisen. Welten erhalten keine separaten Materialien pro Kopie.

Schreibzugriffe auf ein gemeinsam genutztes Material verändern alle Kopien in der Instanz. Das gilt auch für [CVR Material Driver](/cck/components/cvr-material-driver). Für eine individuelle Darstellung pro Avatar lassen sich Materialeigenschaften am Renderer animieren. Unity wendet sie dann pro Renderer an und ändert das Asset nicht.

## Weitere feste Filterregeln [#other-things-the-filter-always-does]

| Inhalt | Änderung |
|----|--------|
| Alle Inhalte | Alle GameObject-Tags werden auf `Untagged` gesetzt. UnityEvent-Aufrufe ohne Ziel, mit für den Inhaltstyp unzulässigem Typ oder unzulässiger Methode sowie mit Zielen außerhalb des Inhalts werden deaktiviert. |
| Avatare und Props | Renderer erhalten Sortierlayer `0` und eine Sortierreihenfolge von höchstens `1`. Eine `Camera` ohne Zieltextur wird entfernt. Die Kameratiefe wird auf `1` bis `99` begrenzt. Audioquellen mit Spatial Blend `1` werden räumlich wiedergegeben. |
| Welten | Eine `Camera` ohne Zieltextur wird deaktiviert. Objekte auf reservierten Layern werden nach `Default` verschoben (siehe [Layer](/cck/layers)). In einer Szene ohne `CVRWorld` werden alle UnityEvent-Aufrufe deaktiviert. |
| Props | Objekte auf für Props unzulässigen Layern werden nach `Default` verschoben (siehe [Layer](/cck/layers)). |
| Avatare | Jedes Objekt wird auf den Layer des lokalen Spielers oder der anderen Spieler verschoben. |

## Einrichtung filterverträglicher Inhalte [#making-your-content-survive-the-filter]

| Einsatzbereich | Vorgehen |
|------------|---------|
| Audio | Spatial Blend auf `1` setzen, sofern der Ton nicht überall hörbar sein muss, und unter 100 Quellen bleiben. Die Funktion sollte nicht von Audiofiltern abhängen, da die meisten Spieler sie nur für Freunde zulassen. |
| Kameras und Projektoren | Jeder Kamera eine Render-Zieltextur zuweisen und die Darstellung auch bei gefilterten Kameras prüfen. |
| Benutzerdefinierte Shader | `_MainTex` und `_Color` belegen, damit die Darstellung mit `Standard` erhalten bleibt, und SPI-fähige Shader verwenden. |
| Alte Uploads | Mit einem aktuellen CCK erneut hochladen. Für als Non-SPI gekennzeichnete oder mit Unity 2019 erstellte Inhalte gelten die beschriebenen Kompatibilitätsregeln. |
| Markierte Teile | Den Avatar zutreffend kennzeichnen und Advanced-Tagging-Einträge mit einem `fallbackGameObject` anlegen, damit gefilterte Teile einen Ersatz erhalten. |
| Collider, Stoff und Lichter | Als optional behandeln. Jede dieser Funktionen kann vom Betrachter abgeschaltet werden. |
| Skripte | Inhalte auch ohne laufende Skripte nutzbar halten. Standardmäßig laufen Skripte nur bei Freunden, und der stabile Branch entfernt sie. |
| Dateigröße | Das Bundle klein halten, da Spieler eine maximale Downloadgröße festlegen können. |
| GameObject-Tags | Die Funktion von Tags unabhängig halten. Alle Tags werden auf `Untagged` zurückgesetzt. |
| UnityEvents | Nur zulässige Ziele innerhalb des eigenen Inhalts aufrufen. |
| Gemeinsam genutzte Materialien | Materialänderungen sind auf allen Kopien sichtbar, sofern das Material nicht instanziiert ist (siehe oben). |

## Kameras mit Render-Zieltextur [#cameras-that-render-to-a-texture]

Beim ersten Rendern einer Kamera in eine `targetTexture` fügt das Spiel ihrem GameObject `ABI_RC.Core.LegacyMitigation.CameraDeactivationGuard` aus `Assembly-CSharp.dll` hinzu. Wird das GameObject deaktiviert, schaltet diese Komponente eine zuvor aktive Kamera aus. Bei erneuter Aktivierung des GameObjects schaltet sie die Kamera wieder ein, selbst wenn ein Skript oder eine Animation sie zwischenzeitlich deaktiviert hat. Wird eine solche Kamerakomponente bei inaktivem GameObject ausgeschaltet, ist daher damit zu rechnen, dass sie beim Aktivieren des GameObjects wieder eingeschaltet wird.

## Verwandte Themen [#related]

[Zulässige Komponenten](/cck/allowed-components) führt die Komponenten je Inhaltstyp auf. [Inhaltsgrenzen](/cck/content-limits) nennt die jeweiligen Grenzwerte und [Layer](/cck/layers) die Layer-Regeln. Die Seiten unter [CCK-Komponenten](/cck/components/) nennen die Filterkategorie der jeweiligen Komponente.

## Quelle [#source]

`ABI_RC.Core.Util.ContentFiltering.ContentFilter`, `ContentPermissions`, `ContentProfiles`, `Removable`, `ContentFixes`, `ABI_RC.Systems.ContentLoading.BlockReasons`, `ABI_RC.Systems.ContentLoading.AvatarLoader` und `ABI_RC.Core.LegacyMitigation.NonSpiHelper` in `Assembly-CSharp.dll`.
