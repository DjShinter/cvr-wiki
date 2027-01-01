---
title: "Animator-Parameter"
description: "Animator-Parameter, die ChilloutVR am Avatar liest oder setzt: 25 Kernparameter, Übertragung an andere Spieler, Präfix # für lokale Werte und Skripting."
tags: [avatars, animator, parameters, runtime]
source: "ABI_RC.Core.Util.AnimatorManager.AvatarDefinitions (Assembly-CSharp.dll)"
sourceHash: "804767c9132e"
---

ChilloutVR steuert 25 Parameter am Animator eines Avatars. Sobald ein Parameter mit dem entsprechenden Namen im Controller deklariert ist, setzt das Spiel dessen Wert. Für Skripte, OSC und das Menü Advanced Settings sind diese Parameter schreibgeschützt. Auf anderen Clients stammen die Werte entweder aus den Bewegungsdaten des Avatarträgers oder werden lokal berechnet. Die übrigen Parameter werden über die [Advanced Avatar Settings](/avatars/aas-bookkeeping/) synchronisiert.

## Kernparameter [#core-parameters]

Die 25 Kernparameter lassen sich über sämtliche anderen Zugriffswege nur lesen (siehe [Schreibzugriffe auf Avatar-Parameter](/avatars/parameter-setters/)). Die Spalte Typ gibt an, welchen Wertetyp das Spiel schreibt. Wird ein Kernparameter mit einem anderen Typ deklariert, gelten die üblichen Regeln für die Typumwandlung beim Schreiben. Bei einem Int wird gerundet, ein Bool ist `true` ab `0.5`, und ein Trigger wird ab `0.5` gesetzt, darunter zurückgesetzt. Der Standardcontroller `AvatarAnimator` des CCK deklariert `Emote` und `Toggle` als Float und `CancelEmote` als Trigger.

| Name | Typ | Quelle auf anderen Clients | Beschreibung |
| --- | --- | --- | --- |
| `MovementX` | `float` | Bewegungsdaten | Eingabewert der Seitwärtsbewegung. Beim lokalen Spieler wird die Eingabe mit dem Sprintmultiplikator multipliziert und durch den Sprintmultiplikator der Welt geteilt. Der Wert bleibt beim Gehen unter `1.0` und erreicht beim Sprinten `1.0`. |
| `MovementY` | `float` | Bewegungsdaten | Eingabewert der Vorwärtsbewegung mit derselben Skalierung. |
| `Grounded` | `bool` | Bewegungsflag | Wahr bei Bodenkontakt, beim Schwimmen, Sitzen oder während einer Pause. |
| `Crouching` | `bool` | Bewegungsflag | Zustand der Hocke. |
| `Prone` | `bool` | Bewegungsflag | Zustand der Bauchlage. |
| `Flying` | `bool` | Bewegungsflag | Wahr beim Fliegen oder bei Verwendung der Steuerung für Schwerelosigkeit. |
| `Sitting` | `bool` | Bewegungsflag | Wahr während der Benutzung eines Sitzes. |
| `Swimming` | `bool` | Bewegungsflag | Wahr, solange der Controller die Schwimmanimation verwendet. |
| `GestureLeft` | `float` | Bewegungsdaten | Handgeste links, siehe [Handgesten](/avatars/hand-gestures/). |
| `GestureRight` | `float` | Bewegungsdaten | Handgeste rechts. |
| `GestureLeftIdx` | `int` | lokal berechnet | `GestureLeft` auf die nächste Ganzzahl gerundet. Wird bei jedem Schreibzugriff auf `GestureLeft` gesetzt. |
| `GestureRightIdx` | `int` | lokal berechnet | Entsprechender Wert für die rechte Hand. |
| `Toggle` | `int` | Bewegungsdaten (Byte) | Gewählter Toggle-Zustand von `0` bis `7`. |
| `Emote` | `int` | Bewegungsdaten (Byte) | Bei `0` läuft kein Emote, bei `1` bis `8` das jeweilige Emote von `Emote1` bis `Emote8`. Beim lokalen Spieler kehrt der Wert nach 0,1 s zu `0` zurück. |
| `CancelEmote` | `bool` | lokal berechnet | Wird gesetzt, wenn ein Emote beendet werden soll. Empfangende Clients berechnen den Wert in jedem Frame wie unten beschrieben. |
| `AFK` | `bool` | Bewegungsflag | Wahr, wenn bei aktiver VR-AFK-Erkennung das Headset abgesetzt oder AFK über den Toggle aktiviert wurde. |
| `IsLocal` | `bool` | lokal berechnet | `true` beim lokalen Avatar, `false` bei jeder Kopie auf einem anderen Client. |
| `IsFriend` | `bool` | lokal berechnet | Gibt an, ob der Betrachter mit dem Avatarträger befreundet ist. Beim lokalen Avatar immer `false`. |
| `DistanceTo` | `float` | lokal berechnet | Entfernung des lokalen Spielers zu diesem Avatar in Metern, beim lokalen Avatar `0`. |
| `VisemeIdx` | `int` | lokal berechnet | Aktuelles Visem von `0` bis `14`, ermittelt durch die Lippensynchronisierung des empfangenden Clients. |
| `VisemeLoudness` | `float` | lokal berechnet | Lautstärke des Visems. Bei der Lippensynchronisierung über Viseme beträgt der Wert `1 - peak`, solange das Visem `0` (Stille) aktiv ist. Für eine Animationskurve, die Sprechen abbildet, muss der Wert daher invertiert werden. Bei der Lippensynchronisierung über ein einzelnes Blendshape oder den Kieferknochen entspricht er der unveränderten Gewichtung. |
| `VelocityX` | `float` | lokal berechnet | Geschwindigkeit entlang der X-Achse im Weltkoordinatensystem. Beim lokalen Avatar ist dies die Geschwindigkeit des Controllers, bei Avataren anderer Spieler die über das Netzwerk übertragene Geschwindigkeit des Wurzelobjekts. |
| `VelocityY` | `float` | lokal berechnet | Geschwindigkeit entlang der Y-Achse (vertikal) im Weltkoordinatensystem. |
| `VelocityZ` | `float` | lokal berechnet | Geschwindigkeit entlang der Z-Achse im Weltkoordinatensystem. |
| `IsAnimatorEnabled` | `bool` | lokal berechnet | Ab der Einrichtung `true`. Bei Avataren anderer Spieler beträgt der Wert `false`, solange das Spiel sie aufgrund von Sichtfeld, Entfernung oder Rang ausblendet. |

Die im Animator Controller festgelegten Standardwerte der Kernparameter sind nicht verlässlich. Das Spiel überschreibt sie mit eigenen Werten, wenn der Avatar eingerichtet wird, eine Sitz- oder Todesanimation in einem [Override-Slot](/avatars/override-slots-and-layers/) ausgetauscht wird, die Einstellung Dehumanize Remote Avatars eines Betrachters das Humanoid-Rig des Avatars entfernt oder wiederherstellt oder ein ausgeblendeter Avatar eines anderen Spielers wieder angezeigt wird. Bei der Einrichtung gilt für jeden Avatar einschließlich des lokalen Avatars `IsAnimatorEnabled` gleich `true`. Der Wert von `DistanceTo` beträgt bis zur ersten Aktualisierung `-1`. In Lua liefert `Player.Core` die Werte für `GestureLeftIdx` und `GestureRightIdx` auch dann, wenn der Controller diese Parameter nicht deklariert.

### Änderungen an den Kernparametern [#what-changed]

Zu den Kernparametern gehören inzwischen `Swimming`, `AFK` und `IsAnimatorEnabled`. In früheren Spiel-Builds waren `Swimming` und `AFK` beschreibbar und blieben auf den lokalen Client beschränkt. Beide sind nun schreibgeschützt und werden über Bewegungsflags an andere Spieler übertragen. `IsAnimatorEnabled` ist neu hinzugekommen.

CCK 4.0.4 zählt `IsAnimatorEnabled` nicht zum Synchronisierungsbudget der Advanced Avatar Settings.

## Kernparameter auf anderen Clients [#how-core-values-reach-other-players]

Die Bewegungsdaten des Avatarträgers enthalten `MovementX`, `MovementY`, `GestureLeft` und `GestureRight` als Floats, `Emote` und `Toggle` als Bytes sowie `Grounded`, `Sitting`, `Crouching`, `Flying`, `Prone`, `Swimming` und `AFK` als einzelne Flag-Bits. Jeder empfangende Client übernimmt diese Werte in jedem Frame in seine Kopie des Avatars. Den Wert von `CancelEmote` des Avatarträgers übernehmen andere Clients nicht, sondern berechnen ihn selbst wie unten beschrieben.

Während einer Todesanimation des Kampfsystems gilt eine Ausnahme. Die empfangenden Clients setzen die Übernahme von `Grounded` und `Emote` aus den Bewegungsdaten bis zum Ende der Animation aus.

Die übrigen Werte berechnet jeder empfangende Client anhand seines eigenen Zustands: `GestureLeftIdx`, `GestureRightIdx`, `CancelEmote`, `IsLocal`, `IsFriend`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness`, `VelocityX/Y/Z` und `IsAnimatorEnabled`.

Beim eigenen Avatar hat `CancelEmote` den Wert `true`, wenn während eines Emotes eine Bewegungseingabe erfolgt. Bei Avataren anderer Spieler setzt die Aktualisierung pro Frame `CancelEmote` nur dann auf `true`, wenn ein Emote läuft und eine Bewegungseingabe vorliegt, sofern keine Todesanimation des Kampfsystems aktiv ist. Andernfalls wird der Wert auf `false` gesetzt. Bei erneuter Anzeige eines ausgeblendeten Avatars eines anderen Spielers sowie zu Beginn und am Ende einer Todesanimation setzt das Spiel den Wert bis zur nächsten regulären Aktualisierung ebenfalls auf `true`. Vor 2026.4.0 übernahmen empfangende Clients den Wert von `CancelEmote` aus den Bewegungsdaten des Avatarträgers.

## Präfix `#` für rein lokale Parameter [#local-only--prefix]

Beginnt der Name eines Parameters mit `#`, bleibt er lokal. Lokale Parameter und Parameter vom Typ `Trigger` werden nie synchronisiert und belegen keinen Teil des AAS-Budgets. Ein Name mit dem Präfix `#` eignet sich für Menüzustände, Debug-Toggles und alle anderen Parameter, die auf dem eigenen Client bleiben sollen.

## AAS-Synchronisierung für die übrigen Parameter [#everything-else-aas-sync]

Parameter, die weder lokal noch Trigger oder Kernparameter sind und von keiner Animationskurve gesteuert werden, werden über die Advanced Avatar Settings synchronisiert. Dazu muss das Kontrollkästchen Advanced Settings am [CVR Avatar](/cck/components/cvr-avatar) aktiviert sein und der Parameter ins Bitbudget von 3200 Bit passen. Einzelheiten stehen unter [AAS-Synchronisierung und Profile](/avatars/aas-bookkeeping/).

## Zugriff aus Skripten [#scripting-view]

Lua-Skripte können einen Teil dieser Werte über `Player.Core` lesen (siehe [PlayerAPI](/lua/api/player-api#core-parameters)): `MovementX`, `MovementY`, `Grounded`, `Crouching`, `Prone`, `Flying`, `Sitting`, `Swimming`, `GestureLeft`, `GestureLeftIdx`, `GestureRight`, `GestureRightIdx`, `Toggle`, `Emote`, `CancelEmote`, `DistanceTo`, `VisemeIdx`, `VisemeLoudness` und `AFK`.

`IsLocal`, `IsFriend`, `IsAnimatorEnabled` und `VelocityX/Y/Z` stehen über `Player.Core` nicht zur Verfügung. Wenn der Avatar diese Parameter deklariert, lassen sie sich mit `Avatar.GetParameterAsBool` oder `GetParameterAsFloat` direkt am Avatar lesen.

WASM-Skripte in Welten und Props können die Kernparameter beliebiger Spieler am `Animator` des Avatar-Wurzelobjekts lesen. Änderungen sind dort nicht zulässig. Der Zugriff auf den Avatar erfolgt mit `GetWornAvatar()` an einem `CVR.Player`, der Zugriff auf dessen Wurzelobjekt mit `GetRootObject()` und anschließend über `GetComponent<Animator>()` sowie `GetFloat`, `GetBool` oder `GetInteger`. Bei jedem Schritt muss auf `null` geprüft werden, da der Avatar auf diesem Client möglicherweise noch lädt, blockiert oder gefiltert wird, zwangsweise durch seinen Lookalike ersetzt wurde oder nach längerem Ausblenden bereits entladen wurde. Ein Spieler, der lediglich aufgrund der Entfernung oder der Einstellung Max Shown Avatar Limit des Betrachters ausgeblendet ist, wird als [Lookalike](/avatars/lookalikes) dargestellt. `GetWornAvatar()` liefert weiterhin seinen Avatar, bis das Spiel ihn entlädt (Unload Hidden Avatars After, standardmäßig 60 Sekunden). Wird der Spieler durch Cull Avatars by View ausgeblendet, liefert die Methode weiterhin den Avatar, da dieser beim Culling nach Sichtfeld nie entladen wird. In beiden Fällen ist das Wurzelobjekt inaktiv und die Kernparameter werden erst wieder aktualisiert, wenn der Avatar erneut sichtbar wird (siehe [Skalierung und Culling](/avatars/scaling-and-culling#what-happens-when-an-avatar-is-culled)). Der Animator sollte bei Bedarf erneut abgefragt werden, da er bei einem Avatarwechsel oder beim erneuten Laden eines ausgeblendeten Avatars ersetzt wird. Bei Parametern, die im Controller nicht deklariert sind, lautet der gelesene Wert `0`. Schreibzugriffe lösen eine Ausnahme aus, weil der Avatar nicht zum eigenen Skriptinhalt gehört (`... requires Self scope, the target object is ExternalContent.`). In Avatar-Skripten lösen auch `GetComponent` und die Getter Ausnahmen aus, wie jeder Aufruf mit einer Zugriffsprüfung (siehe [Schreibzugriffe auf Avatar-Parameter](/avatars/parameter-setters/#wasm-scripts)).

Dieses Welt- oder Prop-Skript schreibt in jedem Frame eine Logzeile, solange der lokale Spieler mit der linken Hand zeigt und `Grounded` wahr ist.

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class GestureReader : WasmBehaviour
{
    void Update()
    {
        Player local = LocalPlayer.PlayerObject;
        if (local == null) return;
        CVR.Avatar avatar = local.GetWornAvatar();
        if (avatar == null) return;
        GameObject root = avatar.GetRootObject();
        if (root == null) return;
        Animator animator = root.GetComponent<Animator>();
        if (animator == null) return;

        int left = Mathf.RoundToInt(animator.GetFloat("GestureLeft"));
        if (left == 4 && animator.GetBool("Grounded"))
        {
            Debug.Log("Pointing with the left hand");
        }
    }
}
```

Für die Beobachtung der Werte beim Testen eignet sich ein OSC-Monitor am Sendeport des Spiels. Das Spiel meldet jede Wertänderung eines deklarierten Parameters über OSC, einschließlich der Kernparameter (siehe [OSC](/avatars/osc/)).
