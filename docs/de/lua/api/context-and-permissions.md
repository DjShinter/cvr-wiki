---
title: "Kontext und Berechtigungen"
description: "Zugriffsprüfungen in BaseScriptedWrapper für Umgebung, Objektkontext, Besitzer und Geltungsbereich beim Lesen und Setzen von Eigenschaften sowie bei Methodenaufrufen."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Bevor eine generierte Lua-Wrappermethode auf das umschlossene Objekt zugreift, ruft sie `CheckIfCanAccess{Property,Method,Constructor}` auf. Die Prüfung verknüpft die Zugriffsmaske des Aufrufs auf jeder der vier Achsen per bitweisem UND mit dem aktuellen `CVRLuaContext`. Die Umgebung gibt an, ob die VM auf dem Client oder dem Server läuft, während der Objektkontext zwischen Skripten auf Avataren, Props und Welten sowie der Ereignis-Positivliste unterscheidet. Der Besitzerkontext erfasst, ob der lokale Spieler den Avatar trägt oder das Prop gespawnt hat. Der Geltungsbereich unterscheidet zwischen Objekten im selben Inhalt wie das Skript, in fremden Inhalten und in internen Teilen der Engine. Ergibt die Verknüpfung auf einer der Achsen null, löst der Wrapper eine `ScriptRuntimeException` aus. Die Meldung nennt die Achse, auf der die Prüfung fehlgeschlagen ist.

## Achsen der Zugriffsprüfung [#the-four-axes]

Da für jede der vier Achsen ein `[Flags]`-Enum verwendet wird, kann eine Prüfung mehrere Werte zugleich zulassen.

### Umgebung der VM [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Während der Umgebungskontext die aktuelle Ausführungsumgebung angibt, legt das separate Enum mit den Umgebungsflags fest, welche Ereignisse das Skript abonnieren darf.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Im aktuellen Spiel-Build gilt für jede `CVRLuaContextPolicy` die Einstellung `allowOnClient: true, allowOnServer: false`, sodass Skripte ausschließlich auf dem Client laufen. Mit der Serveroption lässt sich künftig Lua-Logik ergänzen, die nur auf dem Server läuft, ohne die Wrapper erneut ausliefern zu müssen.

### Objektkontext des Skripts [#object-what-kind-of-content-hosts-the-script]

```csharp
[Flags]
public enum CVRLuaObjectContext {
    NONE             = 0,
    AVATAR           = 1,
    PROP             = 2,
    WORLD            = 4,
    EVENT_WHITELIST  = 8,
    ALL_BUT_EVENTS   = 7,
    ANY              = 0xF,
}
```

`LuaScriptFactory.ForLuaBehaviour` bestimmt den Objektkontext anhand des Wurzelobjekts oder der Weltszene. Das geschieht einmalig beim Erstellen des `CVRLuaContext`.

| Inhalt an der Wurzel | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Weltszene | `WORLD` |

Die Engine setzt `EVENT_WHITELIST` ausschließlich für Aufrufe über einen reservierten Ereignispfad, den die Maske `ALL_BUT_EVENTS` der regulären Wrappermethoden ausschließt.

### Besitzerkontext des Inhalts [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Inhalt | Besitzerkontext |
| --- | --- |
| Avatar | Der Wert lautet genau dann `LOCAL`, wenn der lokale Spieler den Avatar trägt. Die globale Variable `IsWornByMe` bildet dieselbe Bedingung ab. |
| Prop | Der Wert lautet genau dann `LOCAL`, wenn der lokale Spieler das Prop gespawnt hat. Dieselbe Bedingung gilt für `IsSpawnedByMe`. |
| Welt | In der Praxis stets `LOCAL`, da für die Zuordnung bei Weltskripten allein der lokale Spieler maßgeblich ist. |

### Geltungsbereich des Zielobjekts [#scope-what-object-is-the-call-touching]

```csharp
[Flags]
public enum CVRLuaScopeContext {
    NONE                  = 0,
    SELF                  = 1,
    EXTERNAL_CONTENT      = 2,
    INTERNAL              = 4,
    NOT_AVAILABLE         = 8,
    ANY_EXCEPT_INTERNAL   = 0xB,
    ANY                   = 0xF,
}
```

Beim Übergeben eines Objekts an Lua hinterlegt der Host dessen Geltungsbereich im Wrapper. Dazu implementieren die Lua-Wrapper die Schnittstelle `IScriptedWrapper`, zu der `ScopeContext` gehört.

| Geltungsbereich | Bedeutung |
| --- | --- |
| `SELF` | Das gebundene `GameObject` beziehungsweise das GameObject der `Component` befindet sich unterhalb des Wurzel-Transforms des Skripts. In diesem häufigsten Fall erhalten `gameObject` und `transform`, alle über `BoundObjects` erreichbaren Objekte sowie alle vom Wrapper für das Skript erzeugten Objekte zunächst den Geltungsbereich `SELF`. |
| `EXTERNAL_CONTENT` | Referenz von außerhalb des Wurzelobjekts des Skripts, etwa der `Avatar` eines anderen Spielers, ein anderes über `SpawnableAPI.AllSpawnables` gefundenes Prop oder ein Transform aus fremden Inhalten, den eine Hilfs-API der Welt zurückgibt. |
| `INTERNAL` | Für engineinterne Wrapper reserviert, auf die das Skript überhaupt nicht zugreifen soll. |
| `NONE` | Das Objekt gehört zu einem Prefab-Asset und ist kein Szenenobjekt. Prefabs lassen sich ausschließlich in Weltskripten binden. |
| `NOT_AVAILABLE` | Sonderwert für Singleton-Wrapper wie `PlayerAPI` und `InstancesAPI`, für die ein eigener Geltungsbereich keine Rolle spielt. Wie der folgende Code zeigt, entfällt bei `NOT_AVAILABLE` die Prüfung des Geltungsbereichs. |

## Zugriffsprüfung mit `CheckIfCanAccess` [#the-checkifcanaccess-gate]

Jeder generierte Wrapper nutzt für die Zugriffsprüfung eine von drei Hilfsmethoden seiner Basisklasse.

```csharp
protected void CheckIfCanAccessMethod(
    string methodName,
    bool isStatic,
    CVRLuaEnvironmentContext envContextMask,
    CVRLuaObjectContext      objectContextMask,
    CVRLuaOwnerContext       ownerContextMask,
    CVRLuaScopeContext       scopeContextMask = CVRLuaScopeContext.ANY)
{
    if ((envContextMask    & Context.envContext)   == 0) throw new ScriptRuntimeException(...);
    if ((objectContextMask & Context.objContext)   == 0) throw new ScriptRuntimeException(...);
    if ((ownerContextMask  & Context.ownerContext) == 0) throw new ScriptRuntimeException(...);
    if (this is IScriptedWrapper { ScopeContext: not CVRLuaScopeContext.NOT_AVAILABLE } w
        && (scopeContextMask & w.ScopeContext) == 0)
    {
        throw new ScriptRuntimeException(...);
    }
}
```

`CheckIfCanAccessProperty` und `CheckIfCanAccessConstructor` prüfen den Zugriff nach demselben Muster. Lediglich die Prüfung einer Eigenschaft verwendet zusätzlich das Flag `isSet`, damit die Fehlermeldung zwischen `get` und `set` unterscheiden kann.

Hat `ScopeContext` den Wert `NOT_AVAILABLE`, wird die Prüfung des Geltungsbereichs übersprungen. Dadurch lassen sich Singleton-Wrapper wie `PlayerAPI` und `InstancesAPI` unabhängig vom Geltungsbereich aufrufen.

## Kontext und Ausführungsrichtlinie [#context--policy]

`CVRLuaContext` enthält den Zustand der jeweiligen VM.

```csharp
public class CVRLuaContext {
    public CVRBaseLuaBehaviour behaviour;
    public CVRLuaEnvironmentContext envContext;     // CLIENT | SERVER
    public CVRLuaObjectContext      objContext;     // AVATAR | PROP | WORLD | EVENT_WHITELIST
    public CVRLuaOwnerContext       ownerContext;   // LOCAL | OTHER
    public CVRLuaEnvironmentFlags   environmentFlags;

    public CVRLuaContextPolicy Policy => objContext.toPolicy();
    public bool AllowedOnServer, AllowedOnClient;
    public bool RunningOnServer, RunningOnClient;
    public bool RunningInAvatar, RunningInProp, RunningInWorld;
    public bool IsWornByMe;     public string WearerUserId;
    public bool IsSpawnedByMe;  public string SpawnerUserId;
}
```

Die Auswahl der `Policy` richtet sich nach dem Inhaltstyp und erfolgt aus `CVRLuaContextPolicy.AVATAR`, `...PROP` oder `...WORLD`.

```csharp
public class CVRLuaContextPolicy {
    public static readonly CVRLuaContextPolicy AVATAR =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy PROP   =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);
    public static readonly CVRLuaContextPolicy WORLD  =
        new(allowOnClient: true, allowOnServer: false, CVRLuaEnvironmentFlags.ON_CLIENT);

    public readonly bool allowOnClient, allowOnServer;
    public readonly CVRLuaEnvironmentFlags defaultEnvFlags;
}
```

Alle drei Ausführungsrichtlinien sind derzeit identisch und erlauben die Ausführung ausschließlich auf dem Client. `CVRLuaContextTypeExtensions` ordnet die Enum-Werte den jeweiligen Richtlinien zu.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Die Fallunterscheidung löst für `EVENT_WHITELIST` eine Ausnahme aus, da die Richtlinien nur für die drei Inhaltstypen gelten.

## Beispiele für Lese- und Schreibzugriffe [#worked-examples]

Die folgenden Beispiele stammen aus dem Wrapper für `Camera` im Spiel (`_LUAINSTANCE_ScriptedCamera`).

### Lesezugriff auf `Camera.allowHDR` (Getter) [#read-a-property-cameraallowhdr-get]

```csharp
public bool allowHDR {
    get {
        CheckIfCanAccessProperty("allowHDR",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY);
        return _wrapped.allowHDR;
    }
}
```

Für den Lesezugriff sind alle Umgebungen, Inhaltstypen und Besitzer zulässig. Ausgenommen sind Aufrufe innerhalb eines Callbacks der Ereignis-Positivliste. Da für den Geltungsbereich der Standardwert `ANY` gilt, lässt sich `allowHDR` auch an einer Kamera aus fremden Inhalten lesen, etwa wenn die Kamera über die Szenenhierarchie gefunden wurde.

### Schreibzugriff auf `Camera.allowHDR` (Setter) [#write-a-property-cameraallowhdr-set]

```csharp
set {
    CheckIfCanAccessProperty("allowHDR",
        isStatic: false, isSet: true,
        CVRLuaEnvironmentContext.ANY,
        CVRLuaObjectContext.ALL_BUT_EVENTS,
        CVRLuaOwnerContext.ANY,
        CVRLuaScopeContext.SELF);   // tightened
    _wrapped.allowHDR = value;
}
```

Für die ersten drei Achsen gelten dieselben Masken wie beim Lesen, doch beim Schreiben ist der Geltungsbereich `SELF` erforderlich. Das HDR-Flag lässt sich daher an jeder Kamera abfragen, aber nur an Kameras innerhalb der Hierarchie des eigenen Wurzelobjekts ändern.

Lesezugriffe unabhängig vom Geltungsbereich und auf `SELF` beschränkte Schreibzugriffe folgen im gesamten Modul `UnityEngine` diesem Muster.

### RenderTexture-Handle aus `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

```csharp
public _LUAINSTANCE_ScriptedRenderTexture activeTexture {
    get {
        CheckIfCanAccessProperty("activeTexture",
            isStatic: false, isSet: false,
            CVRLuaEnvironmentContext.ANY,
            CVRLuaObjectContext.ALL_BUT_EVENTS,
            CVRLuaOwnerContext.ANY,
            CVRLuaScopeContext.SELF);
    return new _LUAINSTANCE_ScriptedRenderTexture(base.Context, _wrapped.activeTexture);
    }
}
```

Auch manche Getter beschränken den Zugriff anhand des Geltungsbereichs. Da `activeTexture` ein Handle auf die Render-Textur selbst liefert, setzt der Wrapper `SELF` voraus. Der neue Wrapper `_LUAINSTANCE_ScriptedRenderTexture` übernimmt seinen Geltungsbereich aus `Context`.

## Zugriffsgrenzen nach Skriptkontext [#how-a-script-is-narrowed-in-each-context]

| Inhalt mit Skript | `objContext` | Typischer `ownerContext` | Hinweise |
| --- | --- | --- | --- |
| Vom lokalen Spieler getragener Avatar | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` verweist auf den lokalen Spieler. Die Wrapper für Viseme und AAS lassen Schreibzugriffe nur im Geltungsbereich `SELF` zu. |
| Avatar eines anderen Spielers | `AVATAR` | `OTHER` | `IsWornByMe == false`. Schreibzugriffe auf den lokalen Spieler über die Spieler-API (`SetFlight` und ähnliche Methoden) scheitern an der Besitzerprüfung. |
| Vom lokalen Spieler gespawntes Prop | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Die Transforms und Materialien des eigenen Props lassen sich ändern (Geltungsbereich `SELF`), während sich Props anderer Spieler auf diese Weise nicht bewegen lassen. |
| Von einem anderen Spieler gespawntes Prop | `PROP` | `OTHER` | Lesezugriffe sind möglich, Schreibzugriffe auf den Skriptzustand des Props scheitern dagegen an der Besitzerprüfung. |
| Wurzelobjekt einer Welt | `WORLD` | `LOCAL` | Für den lokalen Spieler gilt stets `LOCAL`. Von den fünf Fällen erlaubt dieser die meisten Zugriffe. |

Der Host speichert diese Werte beim Erstellen der VM in `CVRLuaContext`, wo sie für die Lebensdauer der VM unverändert bleiben. Ein Avatarwechsel startet die VM vollständig neu.

## Fehlermeldungen bei verweigertem Zugriff [#failure-mode]

Der C#-Wrapper löst `ScriptRuntimeException` als reguläre MoonSharp-Ausnahme aus, die Lua als Laufzeitfehler erhält. Da CVR-Skripten die Funktionen zur Fehlerbehandlung fehlen (`pcall`, `xpcall`, `error`), lässt sich die Ausnahme dort nicht abfangen. Der Kontext sollte deshalb vor dem Aufruf mit `IsWornByMe`, `IsSpawnedByMe` oder `RunningIn*` geprüft werden. Das Spiel protokolliert den Fehler zusammen mit dem Stacktrace des Skripts.

Die Fehlermeldung nennt jeweils die Achse, auf der die Zugriffsprüfung fehlgeschlagen ist. Die folgenden Meldungen zeigen Beispiele für jede Achse.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Unmittelbar bevor der Wrapper die Ausnahme auslöst, schreibt `Debug.Log(Context)` alle Kontextwerte ins Spiellog.

## Typische Zugriffsmasken [#rules-of-thumb]

Rund 95 % der Bindungen folgen diesen Mustern, wobei einzelne Wrapper strengere Anforderungen stellen können.

| Art des Aufrufs | Typische Maske für Umgebung × Objekt × Besitzer × Geltungsbereich |
| --- | --- |
| Getter einer Unity-Eigenschaft (etwa `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` erlaubt Lesezugriffe in der ganzen Szene. |
| Setter einer Unity-Eigenschaft (etwa `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` beschränkt Änderungen auf Objekte im selben Inhalt wie das Skript. |
| Zustandsändernde Instanzmethode (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statische Hilfsfunktionen (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`, da kein `this` mit prüfbarem Geltungsbereich existiert. |
| Nur in Welten verfügbare Konstruktoren (etwa `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` beschränkt den Aufruf auf Weltskripte. |
| Singleton-APIs (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Bei `NOT_AVAILABLE` entfällt die Prüfung des Geltungsbereichs. Die meisten API-Elemente sind nur im Kontext `CLIENT` verfügbar. |

Wie in der WASM-Sandbox sind Abfragen in der gesamten Szene zulässig, während sich nur Objekte im selben Inhalt wie das Skript ändern lassen. Ein Skript kann etwa von einem Avatar aus einen Raycast in der Welt ausführen, die Position eines anderen Spielers abfragen oder Spawnables auflisten.

Schlägt ein Wrapperaufruf mit `ScriptRuntimeException` fehl, lässt sich anhand der in der Meldung genannten Achse die Ursache eingrenzen.

| Achse in der Fehlermeldung | Ursache und Abhilfe |
| --- | --- |
| `environment context` | Der Aufruf ist in der aktuellen Umgebung (`CLIENT` oder `SERVER`) nicht zulässig. Das wird erst relevant, falls eine Server-Laufzeitumgebung veröffentlicht wird. |
| `object context` | Die API ist auf einen Inhaltstyp beschränkt. Die Logik gehört in ein Skript des jeweils zugelassenen Typs (Welt, Avatar oder Prop). |
| `owner context` | Der lokale Spieler ist nicht der Besitzer des Inhalts. Der Aufruf lässt sich durch eine Besitzerprüfung absichern, etwa mit `if IsWornByMe then ...` oder `if IsSpawnedByMe then ...`. |
| `scope context` | Das Ziel liegt außerhalb der Hierarchie, zu der das Skript gehört. Abhilfe schafft eine Referenz innerhalb der eigenen Hierarchie, etwa über `BoundObjects`, einen untergeordneten Transform oder den CCK-Editor. Für reine Abfragen eignet sich auch eine API mit reinem Lesezugriff. |

## Definitionen im Spielcode [#source]

Das Zugriffsmodell beruht auf `CVRLuaContext`, `CVRLuaContextPolicy` und `CVRLuaContextTypeExtensions` sowie auf den Enums `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` und `CVRLuaScopeContext` im Spielcode. `BaseScriptedWrapper` implementiert die Prüfungen (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Verwandte Themen [#related]

Die [Bindungsübersicht](./bindings) führt alle gebundenen Typen nach Modul auf, während [Sicherheit](../security) übergreifende Hinweise zur Skripterstellung enthält. Die WASM-Laufzeitumgebung verwendet dasselbe Modell mit drei Achsen. Wie die Prüfungen ohne Umgebungsachse ablaufen, beschreibt die Seite [Berechtigungen](/wasm/permissions).
