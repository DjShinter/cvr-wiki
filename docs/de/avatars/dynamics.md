---
title: "Dynamiksimulation mit Dynamic Bones, Magica Cloth und Wind"
description: "Sekundärbewegungen an Avataren und Props im aktuellen Spiel-Build mit Dynamic Bones, Magica Cloth 1 und 2, Kollisionen zwischen Spielern, Windzonen, synchronisierter Schwerkraft, Zurücksetzen bei Teleports und Inhaltsfiltern."
tags: [avatars, props, dynamics, magica-cloth, dynamic-bones, wind, runtime]
source: "ABI_RC.Core.Player.CVRDynamicsManager (Assembly-CSharp.dll)"
sourceHash: "f9a1d757d40c"
---

Sekundärbewegungen entstehen beispielsweise durch das Nachschwingen von Haaren, Schwänzen, Ohren, Röcken und anderen Stoffen. ChilloutVR verwendet dafür drei Systeme: Dynamic Bones, Magica Cloth 1 und Magica Cloth 2. Nach dem Laden eines Avatars oder Props bestimmt das Spiel, welche Culling-Einstellungen überschrieben werden, wie sich die Berührung durch Hände anderer Spieler auswirkt, wie Wind und Schwerkraft auf die Simulation wirken und welche Komponenten der Inhaltsfilter eines Betrachters entfernt.

## Unterstützte Systeme [#supported-systems]

Keines der drei Systeme ist im CCK enthalten. Das jeweilige Paket wird aus dem Unity Asset Store in das Projekt importiert und seine Komponenten werden wie gewohnt verwendet. Ein Zusatzmodul des CCK ist dafür nicht verfügbar. Das Spiel enthält eine eigene Version jedes Systems, mit der es die gespeicherten Komponenten ausführt.

| System | Zulässig für | Hinweise |
|--------|------------|-------|
| Dynamic Bones (`DynamicBone`, `DynamicBoneCollider`, `DynamicBonePlaneCollider`) | Avatare, Props, Welten | Das Spiel verwendet eine eigene Implementierung, die sich in einigen Details von der Version aus dem Asset Store unterscheidet. Bei Komponenten mit mehreren Wurzeln gelten die Verteilungskurven für jede Wurzel. |
| Magica Cloth 2 (`MagicaCloth`, `MagicaCapsuleCollider`, `MagicaSphereCollider`, `MagicaPlaneCollider`) | Avatare, Props, Welten | Mesh Cloth, Bone Cloth und Bone Spring werden unterstützt. |
| Magica Cloth 1 (`MagicaBoneCloth`, `MagicaBoneSpring`, `MagicaMeshCloth`, `MagicaMeshSpring`, `MagicaRenderDeformer`, `MagicaVirtualDeformer` und die zugehörigen Collider) | Avatare, Props, Welten | `MagicaAvatar`, `MagicaAvatarParts`, `MagicaPhysicsManager` und die Windkomponenten von Magica Cloth 1 sind ausschließlich in Welten zulässig. |
| Unity `Cloth` | nur Welten | Wird aus Avataren und Props entfernt. |

Magica Cloth 2 ist ein separat zu erwerbendes, kostenpflichtiges Asset. Das Spiel referenziert das Asset unter seinem üblichen Assembly-Namen `MagicaClothV2`. Das Paket muss daher mit unveränderter Assembly Definition importiert werden. Vor einem Update des Pakets im Projekt sollte anhand der Versionshinweise geprüft werden, welche Version von Magica Cloth 2 das Spiel enthält.

## Culling-Einstellungen des Spiels [#culling-settings-the-game-enforces]

Beim Laden eines Avatars oder Props überschreibt das Spiel die Einstellungen für das Kamera-Culling an Magica-Komponenten. Daher gilt zur Laufzeit nicht immer die Einstellung aus dem Inspector.

| Komponente | Eigener Avatar | Alle übrigen Kopien (Avatare anderer Spieler und alle Props) |
|-----------|-----------------|---------------------------------------------------------|
| Magica Cloth 2, Mesh Cloth | Kamera-Culling `Off` | Kamera-Culling `Keep` (pausiert bei ausgeblendeter Darstellung), Methode `ManualRenderer`, mit den Quell-Renderern der Stoffkomponente als Renderer für das Culling |
| Magica Cloth 2, Bone Cloth und Bone Spring | Kamera-Culling `Off` | Einstellung aus dem Inspector bleibt erhalten |
| Magica Cloth 1, alle Stoffkomponenten | Culling-Modus wird überschrieben | Bei Mesh Cloth wird der Culling-Modus überschrieben, die übrigen Stoffkomponenten behalten ihre Einstellung. |

Die Stoffsimulation des eigenen Avatars pausiert nie und läuft auch beim Wegsehen oder bei der Verwendung eines Spiegels weiter. Im voreingestellten Culling-Modus `AnimatorLinkage` richtet sich Bone Cloth von Magica Cloth 2 nach dem `Animator` des Avatars. Das Spiel stellt jeden `Animator` eines Avatars, auch den auf Kopien der Avatare anderer Spieler, auf Always Animate. Magica setzt dies in den Culling-Modus `Off` um, sodass die Bone-Cloth-Simulation bei Avataren anderer Spieler auch ohne sichtbare Renderer weiterläuft. Beim Culling nach Entfernung, Sichtfeld und Rang wird weiterhin der gesamte Avatar einschließlich der Stoffsimulation deaktiviert (siehe [Skalierung und Culling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)).

Auf Avataren deaktiviert das Spiel außerdem die Teleport-Behandlung von Magica (in Magica Cloth 2 wird `teleportMode` auf none gesetzt, in Magica Cloth 1 wird `ResetAfterTeleport` deaktiviert), da das Spiel die Stoffsimulation selbst zurücksetzt (siehe [Teleports](#teleports)).

## Kollisionen zwischen Spielern [#intercollision]

Bei Kollisionen zwischen Spielern können die Collider eines Spielers die Dynamic Bones und Magica Cloth 2 eines anderen Spielers verdrängen. Die Einstellungen des jeweiligen Betrachters unter Settings > Interactions > Dynamic Bone Interaction bestimmen dieses Verhalten vollständig. Am Avatar lässt es sich weder erzwingen noch abschalten. Magica Cloth 1 nimmt an diesen Kollisionen nicht teil.

| Einstellung (Schlüssel) | Werte | Standard | Wirkung |
|---------------|--------|---------|------------------|
| Enable Interaction (`InteractionDynamicBoneInterCollisionEnabled`) | an, aus | an | Hauptschalter. |
| I can interact with (`InteractionDynamicBoneInterCollisionRelationFromMe`) | None, Friends, Everyone | Friends | Legt fest, mit wessen Dynamiksimulation die eigenen Collider kollidieren dürfen. |
| Can interact with me (`InteractionDynamicBoneInterCollisionRelationForMe`) | None, Friends, Everyone | Friends | Legt fest, wessen Collider mit der eigenen Dynamiksimulation kollidieren dürfen. |
| Global Interaction (`InteractionDynamicBoneInterCollisionRelationGlobal`) | None, Friends, Everyone | None | Kollisionen zwischen zwei anderen Beteiligten. Bei Friends müssen beide mit dem Betrachter befreundet sein. |
| Collision Placement (`InteractionDynamicBoneInterCollisionPlacement`) | Hands, HandAndFingers, Everything | Hands | Legt anhand der zugehörigen Humanoid-Knochen fest, welche Collider freigegeben werden. |

Zur Bestimmung der Position eines Colliders sucht das Spiel in der übergeordneten Hierarchie über höchstens 20 Ebenen nach dem nächstgelegenen Humanoid-Knochen. Hands gibt die Collider unter dem linken oder rechten Handknochen frei, HandAndFingers bezieht auch die Fingerknochen ein und Everything gibt sämtliche Collider frei, auch solche ohne zugehörigen Humanoid-Knochen.

Die Zuordnung zum eigenen Spieler oder einem Freund gilt im Spiel nur für Spieleravatare. Bei Props ist der Freundschaftsstatus des Spielers maßgeblich, der das Prop gespawnt hat. Ein selbst gespawntes Prop wird weder als eigenes Objekt noch als Objekt eines Freundes gewertet. Mit der Standardeinstellung Friends berühren die eigenen Hände deshalb die Stoffsimulation selbst gespawnter Props nicht. Dazu ist Everyone erforderlich.

### Standard-Collider für Hände [#default-hand-colliders]

Damit Hände an allen Avataren mit der Dynamiksimulation interagieren können, ergänzt das Spiel bei jedem humanoiden Avatar einen Dynamic Bone Collider und einen Capsule Collider von Magica Cloth 2 an beiden Handknochen, sofern der jeweilige Collider-Typ unter der Hand fehlt. Die Größe richtet sich nach den gemessenen Längen der Handknochen. Befindet sich bereits ein entsprechender Collider an beliebiger Stelle unter der Hand, verwendet das Spiel diesen und kennzeichnet ihn als Hand-Collider. Mit eigens platzierten Hand-Collidern lässt sich daher bestimmen, wie groß die Hände bei Kollisionen mit der Dynamiksimulation anderer Spieler wirken.

### Freigegebene Collider [#which-colliders-are-shared]

Nur bestimmte Collider nehmen an diesen Kollisionen teil. Bei Dynamic Bones wird ein Collider übersprungen, wenn sein `Bound` auf `Inside` steht, wenn er ein Plane Collider ist oder wenn seine Größe über `0.5` liegt. Die Größe ergibt sich aus dem größten Achsenwert der Weltskalierung multipliziert mit dem größten Wert aus Radius, zweitem Radius und Höhe. Bei Magica Cloth 2 werden Plane Collider grundsätzlich nicht freigegeben.

Um einen Dynamic Bone Collider von Kollisionen mit anderen Spielern auszunehmen, kann der Name seines GameObjects `NIC` in eckigen Klammern enthalten, etwa `HandCollider [NIC]`. Beim Start des Colliders prüft das Spiel den Namen anhand des Musters `\[.*NIC.*\]` unter Berücksichtigung der Groß- und Kleinschreibung. Bei Übereinstimmung wird die Kollision mit fremder Dynamiksimulation abgeschaltet, die Wirkung auf die eigenen Knochen bleibt erhalten. Für Collider von Magica Cloth 2 gibt es keine entsprechende Namenskennzeichnung.

### Globale Kollisionen für Magica Cloth 2 [#global-collisions-for-magica-cloth-2]

Seit 2026.4.0 verwendet Magica Cloth 2 für Kollisionen zwischen Spielern einen gemeinsamen Collider-Pool, anstatt jeder Stoffkomponente sämtliche freigegebenen Collider hinzuzufügen. Jede Stoffkomponente erhält nur Collider von Avataren und Props, deren Referenzpunkt höchstens 3 m vom eigenen entfernt liegt. Das Spiel aktualisiert den Pool etwa einmal pro Sekunde. So werden Ruckler in vollen Instanzen mit aktiviertem Global Interaction vermieden. Bei Kollisionen mit Dynamic Bones gilt keine solche Entfernungsgrenze.

## Wind [#wind]

Eine einzige Windquelle in einem Prop oder einer Welt, entweder eine Unity-Komponente `WindZone` oder eine Komponente `MagicaWindZone` von Magica Cloth 2 (die Windkomponenten von Magica Cloth 1 funktionieren nur in Welten), versorgt sämtliche Systeme mit Wind. Dazu zählen der Unity-Wind für Bäume im Terrain und alle übrigen Objekte, die Unity Wind Zones auslesen, Magica Cloth 1 und 2 sowie Dynamic Bones. Beim Laden des Inhalts ergänzt das Spiel am selben Objekt die entsprechenden Windquellen für die übrigen Systeme mit den Einstellungen aus der nachfolgenden Tabelle. Es muss daher nur eine Windkomponente platziert werden. Bei einer Windquelle von Magica dreht sich auch die Windrichtung der Unity-Komponente mit dem Objekt.

Windquellen sind nur in Props und Welten zulässig. Unity Wind Zones und `MagicaWindZone` sind auf Avataren nicht freigegeben, sodass ein Avatar keinen eigenen Wind für seine Haare erzeugen kann. Die frühere Windeinstellung für Dynamic Bones entfällt. Wind wirkt immer auf Dynamic Bones. Bei Bedarf lassen sich Windzonen aus Props über den Inhaltsfilter Wind Zones entfernen.

| Platzierte Komponente | Resultierender Modus | Übernommene Einstellungen | Nicht übernommen |
|-----------|---------|----------------------------|------------|
| Unity `WindZone`, Directional | global gerichtet | Main, Turbulence, Pulse Magnitude, Pulse Frequency. Die Richtung entspricht der Vorwärtsrichtung des Objekts. | |
| Unity `WindZone`, Spherical | kugelförmig radial | Main, Turbulence, Pulse Magnitude, Pulse Frequency | Radius. Die Zone erhält immer einen Radius von `10`, und auch an der Unity-Zone setzt das Spiel Radius auf `10`. |
| `MagicaWindZone` | derselbe Modus: global, kugelförmig, quaderförmig oder kugelförmig radial | Main, Turbulenz, Richtungswinkel, Abschwächung, Flag für additive Wirkung sowie Radius oder Quadergröße | Pulsstärke und Pulsfrequenz |
| Magica Cloth 1, gerichteter Wind | global gerichtet | Main, Turbulenz, Frequenz, Richtung | Pulsstärke |
| Magica Cloth 1, räumlich begrenzter Wind | quaderförmig oder kugelförmig gerichtet | Main, Turbulenz, Frequenz, Richtung, Radius und Größe des Bereichs | Abschwächung |

Nicht übernommene Werte behalten die Standardwerte des Spiels: Stärke `5` (Wertebereich `0` bis `30`), Turbulenz `1`, Radius `10`, Quadergröße `10` auf jeder Achse, Richtungswinkel `0`, Pulsstärke `0.5`, Pulsfrequenz `0.5`, eine vom Wert `1` im Zentrum zum Wert `0` am Rand weich abfallende Abschwächungskurve und keine additive Wirkung. Dynamic Bones bestimmen die Ausdehnung einer kugelförmigen Zone anhand ihres Radius multipliziert mit der X-Skalierung des Objekts. Eine quaderförmige Zone wird im lokalen Koordinatensystem des Objekts ausgewertet. Durch Skalieren des Objekts ändert sich damit auch die Ausdehnung der Zone.

| Modus | Unity Wind Zone | Magica Cloth 2 | Magica Cloth 1 |
|------|-----------------|----------------|----------------|
| global gerichtet | Directional | Global | gerichteter Wind |
| kugelförmig gerichtet | Directional | Sphere | räumlich begrenzter Wind mit entsprechendem Radius |
| quaderförmig gerichtet | Directional | Box | räumlich begrenzter Wind mit entsprechender Quadergröße |
| kugelförmig radial | Spherical | Sphere radial | räumlich begrenzter Wind mit entsprechendem Radius |

### Kombination von Windzonen für Dynamic Bones [#how-dynamic-bones-combine-zones]

Dynamic Bones kombinieren Wind nach dem Vorbild von Magica Cloth 2. Das Spiel wertet den Wind in jedem Frame an einem einzigen Punkt pro Dynamic-Bones-Gruppe aus (am Mittelpunkt der Knochen des jeweiligen Avatars oder Props), nicht einzeln für jeden Knochen. Dabei gelten folgende Regeln.

1. Berücksichtigung finden alle Zonen, die an diesem Punkt eine merkliche Kraft erzeugen. Eine globale Zone gilt als unendlich groß.
2. Unter den nicht additiven Zonen liefert die Zone mit dem kleinsten Volumen die Grundkraft. Eine kleine Zone mit Windböen innerhalb eines weltweiten Windfeldes ersetzt daher dessen Wind.
3. Die Kräfte von bis zu drei additiven Zonen werden in der Reihenfolge ihrer Aktivierung hinzuaddiert. Weitere additive Zonen bleiben unberücksichtigt.

## Schwerkraft [#gravity]

Schwerkraftzonen und Änderungen der Weltschwerkraft wirken sich ebenfalls auf die Dynamiksimulation aus. Die Richtung wird über das Netzwerk synchronisiert. Der Client des Avatarträgers übermittelt die für den Spieler geltende Schwerkraftrichtung in seinen Bewegungsdaten. Alle anderen Clients wenden diese Richtung auf Dynamic Bones, Magica Cloth 1 und Magica Cloth 2 ihrer Kopie des Avatars an, sodass die Haare auf allen Clients in dieselbe Richtung fallen. Die Zonen selbst sind unter [Gravity Zone](/cck/components/gravity-zone) beschrieben.

## Teleports [#teleports]

Bei einem Teleport ohne Interpolation, etwa bei einem Respawn, setzen der eigene Client und alle empfangenden Clients Dynamic Bones, Magica Cloth 1 und Magica Cloth 2 am Avatar unter Beibehaltung ihrer aktuellen Pose zurück. Dadurch springen Haare und Stoffe direkt an die neue Position, ohne sich über die Welt zu spannen oder zu zittern. Aus diesem Grund deaktiviert das Spiel die eigene Teleport-Erkennung von Magica an Avataren.

## Deaktivieren von Dynamic Bones [#disabling-dynamic-bones]

Wird ein bereits vom Spiel simulierter `DynamicBone` deaktiviert, etwa durch eine Animation, die den Aktivierungszustand der Komponente oder ihres GameObjects ändert, setzt das Spiel dessen Knochen auf die lokale Position und Rotation zum Zeitpunkt der Einrichtung der Komponente zurück. Der Wurzelknochen behält seine Position und wird nur dann auf seine ursprüngliche Rotation zurückgesetzt, wenn er sich nicht in mehrere untergeordnete Knochen verzweigt. Vor Build 27541677 (2026-12-20) verharrten die Knochen in ihrer zuletzt simulierten Pose.

## Inhaltsfilter [#content-filters]

Der Inhaltsfilter eines Betrachters kann Dynamikkomponenten aus einem Avatar oder Prop entfernen, bevor dieser angezeigt wird. Jeder Eintrag unter Removables im Menü Settings > Content Filters lässt sich auf Hide, Friends oder Show einstellen. Die Standardwerte stehen unter [Inhaltsfilter](/cck/content-filtering). Die Tabelle zeigt die jeweils entfernten Dynamikkomponenten.

| Filter | Entfernte Komponenten |
|--------|---------|
| Bone Dynamics | `DynamicBone`, Bone Cloth und Bone Spring von Magica Cloth 2 sowie `MagicaBoneCloth` und `MagicaBoneSpring` von Magica Cloth 1 |
| Cloth Dynamics | Mesh Cloth von Magica Cloth 2, `MagicaMeshCloth` von Magica Cloth 1 |
| Bone Dynamics und Cloth Dynamics gemeinsam | `MagicaMeshSpring`, `MagicaRenderDeformer` und `MagicaVirtualDeformer` von Magica Cloth 1 |
| Dynamics Colliders | `DynamicBoneCollider`, `DynamicBonePlaneCollider` und alle Collider von Magica Cloth 1 und 2 |
| Wind Zones (nur Props) | Unity `WindZone` und `MagicaWindZone` sowie die vom Spiel dafür ergänzten Windquellen |

Vor 2026.4.0 entfernte der Filter Cloth Dynamics Mesh Cloth von Magica Cloth 2 nur, wenn auch Bone Dynamics gefiltert wurden. Inzwischen entfernt jeder Filter unabhängig den ihm zugeordneten Stofftyp.

Ein Avatar sollte auch nach Entfernung der Dynamiksimulation korrekt aussehen. Ein Rock, der seine erkennbare Form erst durch die Stoffsimulation erhält, sieht bei Betrachtern, die diese herausfiltern, fehlerhaft aus. Zur Prüfung lassen sich Bone Dynamics und Cloth Dynamics auf Hide setzen, während Filter Own Avatar aktiviert bleibt (diese standardmäßig aktive Einstellung wendet die Filter auf den eigenen Avatar an). Nach erneutem Laden des Avatars lässt sich dessen Darstellung in einem Spiegel überprüfen.

## Verwandte Themen [#related]

[Skalierung und Culling](/avatars/scaling-and-culling) beschreibt die Auswirkungen des Cullings auf die Dynamiksimulation von Avataren anderer Spieler. [CVR Avatar](/cck/components/cvr-avatar) dokumentiert die Komponente am Wurzelobjekt. Unter [CVR Pointer](/cck/components/cvr-pointer) wird erläutert, warum Pointer nicht unter Magica Cloth platziert werden sollten.
