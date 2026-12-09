---
title: "Dynamiksimulation mit Dynamic Bones, Magica Cloth und Wind"
description: "Sekundärbewegungen an Avataren und Props im aktuellen Spiel-Build mit Dynamic Bones, Magica Cloth 1 und 2, Kollisionen zwischen Spielern, CVRWindZone, übertragener Schwerkraft, Zurücksetzen bei Teleports und Inhaltsfiltern."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "40a9c2c6f8bf"
---

Sekundärbewegung umfasst das Nachschwingen, Federn oder Fließen von Haaren, Schwänzen, Ohren, Röcken und anderen Stoffen. ChilloutVR simuliert sie mit Dynamic Bones, Magica Cloth 1 und Magica Cloth 2. Beim Laden eines Avatars oder Props bestimmt das Spiel, welche Culling-Einstellungen gelten, wie die Hände anderer Spieler mit der Simulation kollidieren, wie Wind und Schwerkraft einwirken und welche Teile der Inhaltsfilter entfernen kann.

## Unterstützte Systeme [#supported-systems]

Keines der drei Systeme gehört zum CCK. Das jeweilige Paket wird aus dem Unity Asset Store in das Projekt importiert, und die Komponenten werden wie gewohnt verwendet. Ein CCK-Zusatzmodul gibt es dafür nicht. Das Spiel bringt für jedes System eine eigene Implementierung mit und führt damit die serialisierten Komponenten aus.

| System | Zulässig für | Hinweise |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | Avatare, Props, Welten | Das Spiel verwendet seine eigene jobbasierte Implementierung (`Zettai.DbJobsAvatarManager`). Bei Komponenten mit mehreren Wurzeln gelten die Verteilungskurven für jede Wurzel. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | Avatare, Props, Welten | Ohne CCK-Modul verfügbar. Mesh Cloth, Bone Cloth und Bone Spring werden unterstützt. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` und die zugehörigen Collider) | Avatare, Props, Welten | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` und die Windkomponenten von Magica Cloth 1 sind nur in Welten zulässig. |
| Unity `Cloth` | Nur Welten | Wird aus Avataren und Props entfernt. |

Magica Cloth 2 ist ein separat erhältliches, kostenpflichtiges Asset. Das Spiel referenziert es über den üblichen Assembly-Namen `MagicaClothV2`. Das Paket muss deshalb mit unveränderter Assembly Definition importiert werden. Der aktuelle Spiel-Build weist die mitgelieferte Version nicht aus. Vor einer Aktualisierung des Pakets im Projekt sollten die Versionshinweise geprüft werden.

## Culling-Einstellungen des Spiels [#culling-settings-the-game-enforces]

Beim Laden eines Avatars oder Props überschreibt das Spiel die Einstellungen für das Kamera-Culling an Magica-Komponenten. Die Werte aus dem Inspector gelten daher nur unter bestimmten Bedingungen.

| Komponente | Eigener Avatar | Alle übrigen Kopien (Avatare anderer Spieler und alle Props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, Mesh Cloth | Kamera-Culling `Off` | Kamera-Culling `Keep` (pausiert bei ausgeblendeter Darstellung), Methode `ManualRenderer` mit den eigenen Quell-Renderern der Stoffkomponente |
| Magica Cloth 2, Bone Cloth und Bone Spring | Kamera-Culling `Off` | Einstellung aus dem Inspector bleibt erhalten |
| Magica Cloth 1, sämtliche Stoffkomponenten | Culling-Modus wird überschrieben | Culling-Modus für Mesh Cloth wird überschrieben. Andere Stoffkomponenten behalten ihre Einstellung. |

Die Stoffsimulation des eigenen Avatars pausiert nie und läuft auch beim Wegsehen oder bei der Verwendung eines Spiegels weiter. Mit dem Standardmodus `AnimatorLinkage` folgt Bone Cloth von Magica Cloth 2 dem `Animator` des Avatars. Für Avatare anderer Spieler verwendet das Spiel Cull Update Transforms. Das entspricht `Reset`, sodass Bone Cloth bei diesen Avataren zurückgesetzt wird, wenn keiner ihrer Renderer sichtbar ist.

Bei Avataren schaltet das Spiel die Teleport-Behandlung von Magica ab. In Magica Cloth 2 wird `teleportMode` auf none gesetzt, in Magica Cloth 1 wird `ResetAfterTeleport` deaktiviert. Den Stoff setzt das Spiel selbst zurück (siehe [Teleports](#teleports)).

## Kollisionen zwischen Spielern [#intercollision]

Bei Kollisionen zwischen Spielern können die Collider eines Spielers auf Dynamic Bones und Magica Cloth 2 eines anderen Spielers einwirken. Dafür ist `CVRDynamicsManager` zuständig. Maßgeblich sind allein die Einstellungen des jeweiligen Betrachters, sodass sich das Verhalten am Avatar nicht erzwingen lässt. Magica Cloth 1 nimmt an diesen Kollisionen nicht teil.

| Einstellungsschlüssel | Werte | Wert nach der Einstellungsmigration | Wirkung |
|-------------|--------|-------------------------------------|------------------|
| `InteractionDynamicBoneInterCollisionEnabled` | an, aus | an | Hauptschalter. |
| `InteractionDynamicBoneInterCollisionRelationFromMe` | `None`, `Friends`, `Everyone` | `Friends` | Legt fest, auf wessen Dynamiksimulation die eigenen Collider einwirken dürfen. |
| `InteractionDynamicBoneInterCollisionRelationForMe` | `None`, `Friends`, `Everyone` | `Friends` | Legt fest, wessen Collider auf die eigene Dynamiksimulation einwirken dürfen. |
| `InteractionDynamicBoneInterCollisionRelationGlobal` | `None`, `Friends`, `Everyone` | `None` | Kollisionen zwischen zwei anderen Beteiligten. Bei `Friends` müssen beide mit dem Betrachter befreundet sein. |
| `InteractionDynamicBoneInterCollisionPlacement` | `Hands`, `HandAndFingers`, `Everything` | `Hands` | Legt anhand der zugehörigen Humanoid-Knochen fest, welche Collider freigegeben werden. |

Für die Zuordnung eines Colliders wird in seiner übergeordneten Hierarchie bis zu 20 Ebenen nach dem nächstgelegenen Humanoid-Knochen gesucht. `Hands` gibt Collider unter den Knochen der linken und rechten Hand frei. `HandAndFingers` schließt die Fingerknochen ein, und `Everything` gibt alle Collider frei, auch solche ohne zugehörigen Humanoid-Knochen.

Nur ein Spieleravatar kann als eigener Avatar oder als Avatar eines Freundes gelten. Bei Props gilt der Freundschaftsstatus des Spielers, der das Prop gespawnt hat. Ein selbst gespawntes Prop gilt dabei weder als eigener Inhalt noch als Inhalt eines Freundes. Mit der Standardeinstellung `Friends` wirken die eigenen Hände deshalb nicht auf den Stoff eigener Props ein. Dafür ist `Everyone` erforderlich.

### Standard-Collider für Hände [#default-hand-colliders]

Findet das Spiel unter einem Handknochen eines humanoiden Avatars keinen Dynamic Bone Collider oder keinen Capsule Collider von Magica Cloth 2, fügt es den jeweils fehlenden Typ am Handknochen hinzu. Die Größe ergibt sich aus den gemessenen Längen der Handknochen. Ein vorhandener Collider des jeweiligen Typs unterhalb der Hand wird stattdessen als Hand-Collider markiert und verwendet. Mit eigenen Hand-Collidern lässt sich somit bestimmen, wie groß die Hände bei Kollisionen mit der Dynamiksimulation anderer Spieler wirken.

### Freigegebene Collider [#which-colliders-are-shared]

Bei Dynamic Bones werden Collider übersprungen, wenn ihr `Bound` auf `Inside` steht, wenn es sich um einen Plane Collider handelt oder wenn ihre Größe über `0.5` liegt. Die Größe ergibt sich aus der größten Achse ihrer Weltskalierung multipliziert mit dem größten Wert aus Radius, zweitem Radius und Höhe. Bei Magica Cloth 2 werden Plane Collider nie freigegeben.

Ein Dynamic Bone Collider lässt sich von Kollisionen mit anderen Spielern ausnehmen, indem `NIC` in eckigen Klammern im Namen seines GameObjects steht, etwa `HandCollider [NIC]`. Beim Start prüft das Spiel den Namen auf das Muster `\[.*NIC.*\]` unter Berücksichtigung der Groß- und Kleinschreibung. Bei Übereinstimmung wirkt der Collider nur auf die eigenen Knochen. Für Collider von Magica Cloth 2 gibt es keine entsprechende Namensmarkierung.

### Globale Kollisionen für Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Seit 2026.4.0 verwendet Magica Cloth 2 für Kollisionen zwischen Spielern einen gemeinsamen Collider-Pool. Jede Stoffkomponente erhält nur Collider von Avataren und Props, deren Referenzpunkt höchstens 3 m vom eigenen Referenzpunkt entfernt ist. Das Spiel aktualisiert den Pool etwa einmal pro Sekunde. Das vermeidet Ruckler in vollen Instanzen mit aktivierter globaler Kollisionsbeziehung. Für Dynamic Bone gilt keine solche Entfernungsgrenze.

## Wind [#wind]

Sämtlicher Wind im Spiel läuft über `ABI.CCK.Components.CVRWindZone` in `Assembly-CSharp.dll`. Diese Komponente ist nicht im CCK enthalten. Beim Laden einer Welt oder eines Props fügt das Spiel neben jeder Unity-`WindZone`, jeder `MagicaWindZone` von Magica Cloth 2 und jeder Windkomponente von Magica Cloth 1 eine `CVRWindZone` hinzu. Es übernimmt die Einstellungen der jeweiligen Komponente und ergänzt die fehlenden Gegenstücke am selben Objekt. Eine Zone steuert so den Unity-Wind für Terrain-Bäume und alle anderen Objekte, die Unity Wind Zones auslesen, sowie Magica Cloth 1, Magica Cloth 2 und Dynamic Bones.

Windquellen sind nur in Props und Welten zulässig. Unity Wind Zones, `MagicaWindZone` und `CVRWindZone` sind auf Avataren nicht zugelassen, sodass ein Avatar keinen eigenen Wind für seine Haare erzeugen kann. Die frühere Windeinstellung für Dynamic Bones wurde entfernt. Wind wirkt immer auf Dynamic Bones und lässt sich vom Betrachter über den Inhaltsfilter für Windzonen aus Props entfernen.

| Feld von `CVRWindZone` | Standardwert | Bereich | Hinweise |
|---------------------|---------|-------|-------|
| `mode` | `GlobalDirectional` | | Werte siehe unten. |
| `windMain` | `5` | `0` bis `30` | Stärke. |
| `windTurbulence` | `1` | `0` bis `1` | |
| `radius` | `10` | | Kugelmodi. |
| `boxSize` | `(10, 10, 10)` | | Quadermodus. |
| `directionAngleX`, `directionAngleY` | `0` | `-180` bis `180` | Richtung relativ zum Objekt in den gerichteten Modi. |
| `windPulseMagnitude` | `0.5` | `0` bis `1` | Wird an den Unity-Wind übergeben. |
| `windPulseFrequency` | `0.5` | `0` bis `10` | Wird an den Unity-Wind und Magica Cloth 1 übergeben. |
| `attenuation` | Ease In Out von `1` bis `0` | | Abnahme vom Mittelpunkt zum Rand des Bereichs. |
| `isAddition` | `false` | | Additive Zone, siehe unten. |

| Modus | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| `GlobalDirectional` | Directional | Global | `MagicaDirectionalWind` |
| `SphereDirectional` | Directional | Sphere | `MagicaAreaWind` mit `radius` |
| `BoxDirectional` | Directional | Box | `MagicaAreaWind` mit `boxSize` |
| `SphereRadial` | Spherical | Sphere radial | `MagicaAreaWind` mit `radius` |

Beim Umwandeln vorhandener Komponenten wird eine Unity Wind Zone mit Directional zu `GlobalDirectional` und eine mit Spherical zu `SphereRadial`. Stärke, Turbulenz und beide Pulswerte bleiben erhalten. Eine `MagicaWindZone` behält Modus, Stärke, Turbulenz, Richtung, Abschwächung, Größe und das Flag für additive Wirkung. Gerichteter Wind von Magica Cloth 1 wird zu `GlobalDirectional`, räumlich begrenzter Wind zu `BoxDirectional` oder `SphereDirectional`. Werte, die in der Quelle fehlen, behalten die oben genannten Standardwerte.

### Kombination von Windzonen für Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones kombinieren Wind nach demselben Verfahren wie Magica Cloth 2. Pro Frame wird der Wind an einem Punkt pro Dynamic-Bones-Gruppe ausgewertet, also am Mittelpunkt der Knochen des Avatars oder Props.

1. Alle Zonen berücksichtigen, die an diesem Punkt eine merkliche Kraft erzeugen. Eine globale Zone als unendlich groß werten.
2. Die kleinste nicht additive Zone nach Volumen als Grundkraft verwenden. Damit hat beispielsweise eine kleine Böenzone Vorrang vor einer weltweiten Brise.
3. Die Kraft von bis zu drei additiven Zonen in Aktivierungsreihenfolge addieren. Weitere additive Zonen ignorieren.

## Schwerkraft [#gravity]

Schwerkraftzonen und Änderungen der Weltschwerkraft wirken auch auf die Dynamiksimulation. Der lokale Client überträgt die für den Spieler geltende Schwerkraftrichtung im Bewegungspaket. Jeder andere Client wendet sie auf Dynamic Bones, Magica Cloth 1 und Magica Cloth 2 an seiner Kopie des Avatars an. Damit muss kein Client die Schwerkraft für jeden Avatar der Instanz einzeln abfragen, und Haare fallen auf allen Clients in dieselbe Richtung. Die Zonen selbst sind unter [Gravity Zone](/cck/components/gravity-zone) beschrieben.

## Teleports [#teleports]

Bei einem Teleport ohne Interpolation, etwa bei einem Respawn, erhöht der lokale Client einen im Bewegungspaket übertragenen Kontinuitätszähler. Der eigene Client und alle anderen Clients setzen daraufhin Dynamic Bones, Magica Cloth 1 und Magica Cloth 2 am Avatar zurück und behalten deren aktuelle Pose bei. Haare und Stoff springen direkt an die neue Position, ohne sich über die Welt zu spannen oder zu zittern. Deshalb schaltet das Spiel die Teleport-Erkennung von Magica an Avataren ab.

## Inhaltsfilter [#content-filters]

Der Inhaltsfilter des Betrachters kann Teile der Dynamiksimulation aus einem Avatar oder Prop entfernen, bevor der Inhalt erscheint. Die Filter und ihre Standardwerte stehen unter [Inhaltsfilter](/cck/content-filtering). Die Tabelle zeigt, welche Dynamikkomponenten jeweils entfernt werden.

| Flag unter `Removable` | Entfernte Komponenten |
|------------------|---------|
| `DynamicBones` | `DynamicBone`, Bone Cloth und Bone Spring von Magica Cloth 2 sowie `MagicaBoneCloth` und `MagicaBoneSpring` von Magica Cloth 1 |
| `DynamicMesh` | Mesh Cloth von Magica Cloth 2 und `MagicaMeshCloth` von Magica Cloth 1 |
| `DynamicBones` und `DynamicMesh` gemeinsam | `MagicaMeshSpring`, `MagicaRenderDeformer` und `MagicaVirtualDeformer` von Magica Cloth 1 |
| `DynamicsColliders` | `DynamicBoneCollider`, `DynamicBonePlaneCollider` und alle Collider von Magica Cloth 1 und 2 |
| `WindZone` | Unity-`WindZone`, `MagicaWindZone` und `CVRWindZone` an Props |

Vor 2026.4.0 entfernte der Filter Dynamic Mesh das Mesh Cloth von Magica Cloth 2 nur, wenn auch Dynamic Bones gefiltert wurden. Inzwischen entfernt jeder Filter die ihm zugeordneten Stofftypen unabhängig.

Ein Avatar sollte auch mit gefilterter Dynamiksimulation richtig aussehen. Ein Rock, der seine erkennbare Form erst durch die Stoffsimulation erhält, wird bei deaktivierter Stoffsimulation fehlerhaft dargestellt.

## Verwandte Themen [#related]

[Skalierung und Culling](/avatars/scaling-and-culling) beschreibt, was mit der Dynamiksimulation ausgeblendeter Avatare anderer Spieler geschieht. [CVR Avatar](/cck/components/cvr-avatar) dokumentiert die Wurzelkomponente. [CVR Pointer](/cck/components/cvr-pointer) erklärt, warum Pointer nicht unter Magica Cloth liegen sollten.
