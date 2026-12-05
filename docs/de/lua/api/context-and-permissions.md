---
title: "Kontext und Berechtigungen"
description: "BaseScriptedWrapper prüft bei Eigenschaftszugriffen und Methodenaufrufen Umgebung, Objekt, Besitzer und Geltungsbereich."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Jede generierte Lua-Wrappermethode ruft vor dem Zugriff auf das Objekt im Wrapper `CheckIfCanAccess{Property,Method,Constructor}` auf. Die Zugriffsprüfung verknüpft auf jeder der vier Achsen die für den Aufruf erforderliche Bitmaske mit dem aktuellen `CVRLuaContext` per bitweisem UND. Die Umgebung gibt an, ob die VM auf dem Client oder dem Server läuft. Der Objektkontext gibt an, ob das Skript zu einem Avatar, einem Prop, einer Welt oder der Ereignis-Positivliste gehört. Beim Besitzer kommt es darauf an, ob der lokale Spieler den Avatar trägt oder das Prop gespawnt hat. Der Geltungsbereich gibt an, ob das Objekt im Wrapper zum eigenen Inhalt des Skripts, zu fremden Inhalten oder zur Engine gehört. Ergibt die Verknüpfung auf einer Achse null, löst der Wrapper eine `ScriptRuntimeException` aus und nennt in der Meldung die Achse, an der der Zugriff gescheitert ist.

## Die vier Achsen

Alle vier Achsen sind als `[Flags]`-Enums definiert. Eine einzelne Prüfung kann daher mehrere Werte zulassen.

### Umgebung der VM

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Ein zweites Enum enthält die Umgebungsflags. Diese legen fest, welche Ereignisse das Skript abonnieren *darf*. Der Umgebungskontext gibt die aktuelle Umgebung an.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Im aktuellen Spiel-Build gilt für jede `CVRLuaContextPolicy` die Einstellung `allowOnClient: true, allowOnServer: false`. Skripte laufen daher nur auf dem Client. Die Serveroption ist vorgesehen, damit sich später serverseitige Lua-Logik ergänzen lässt, ohne die Wrapper erneut auszuliefern.

### Objekttyp des Skripts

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

`LuaScriptFactory.ForLuaBehaviour` ermittelt den Objektkontext einmalig anhand des Wurzelobjekts oder der Szene, wenn die Methode den `CVRLuaContext` erstellt.

| Wurzelobjekt oder Szene | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Szene der Welt | `WORLD` |

Die Engine setzt `EVENT_WHITELIST` nur bei Aufrufen über einen reservierten Ereignispfad. Reguläre Wrappermethoden verwenden die Maske `ALL_BUT_EVENTS`, die diesen Wert ausschließt.

### Besitzer des Inhalts

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Inhalt | Besitzerwert |
| --- | --- |
| Avatar | Genau dann `LOCAL`, wenn der lokale Spieler den Avatar trägt. Das entspricht der globalen Variable `IsWornByMe`. |
| Prop | Genau dann `LOCAL`, wenn der lokale Spieler das Prop gespawnt hat. Das entspricht `IsSpawnedByMe`. |
| Welt | In der Praxis immer `LOCAL`, weil bei Weltskripten nur der lokale Spieler für diese Zuordnung zählt. |

### Geltungsbereich des Zielobjekts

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

Der Host legt den Geltungsbereich am Wrapper fest, wenn er ein Objekt an Lua übergibt. Die Lua-Wrapper implementieren `IScriptedWrapper` mit dem Member `ScopeContext`.

| Geltungsbereich | Bedeutung |
| --- | --- |
| `SELF` | Das `GameObject` oder die `Component` im Wrapper liegt in der Hierarchie unter dem Wurzel-Transform des Skripts. Das ist der häufigste Fall. Für `gameObject`, `transform`, alle über `BoundObjects` erreichbaren Objekte und alle Objekte, die der Wrapper für das Skript erzeugt, gilt zunächst `SELF`. |
| `EXTERNAL_CONTENT` | Die Referenz im Wrapper stammt von außerhalb des Wurzelobjekts des Skripts. Beispiele sind der `Avatar` eines anderen Spielers, ein über `SpawnableAPI.AllSpawnables` gefundenes Prop oder ein fremder Transform, den eine Hilfs-API der Welt zurückgibt. |
| `INTERNAL` | Für interne Wrapper der Engine reserviert. Skripte sollen darauf keinen Zugriff haben. |
| `NONE` | Das Objekt ist Teil eines Prefab-Assets und liegt außerhalb der Szene. Nur Weltskripte können Prefabs binden. |
| `NOT_AVAILABLE` | Sonderwert für Singleton-API-Wrapper wie `PlayerAPI` und `InstancesAPI`, bei denen es keinen eigenen Geltungsbereich gibt. Bei `NOT_AVAILABLE` *überspringt* der Wrapper die Prüfung des Geltungsbereichs. Der folgende Code zeigt, wie das funktioniert. |

## Die Zugriffsprüfung mit `CheckIfCanAccess`

Jeder generierte Wrapper ruft eine von drei Hilfsmethoden seiner Basisklasse auf.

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

`CheckIfCanAccessProperty` und `CheckIfCanAccessConstructor` funktionieren genauso. Bei Eigenschaften gibt es zusätzlich das Flag `isSet`, damit in der Fehlermeldung `get` oder `set` stehen kann.

Die Prüfung von `ScopeContext` entfällt bei `NOT_AVAILABLE`. Dadurch sind Singleton-API-Wrapper wie `PlayerAPI` oder `InstancesAPI` unabhängig vom Geltungsbereich aufrufbar.

## Kontext und Richtlinie

Der Zustand jeder VM steht in ihrer `CVRLuaContext`-Instanz.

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

Je nach Objekttyp liefert `Policy` den Wert von `CVRLuaContextPolicy.AVATAR`, `...PROP` oder `...WORLD`.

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

Derzeit sind alle drei Richtlinien gleich und erlauben die Ausführung nur auf dem Client. Die Zuordnung der Enum-Werte zu den Richtlinien steht in `CVRLuaContextTypeExtensions`.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Bei einem Kontext mit `EVENT_WHITELIST` löst der Switch eine Ausnahme aus. Die Richtlinien gelten nur für die drei Inhaltstypen.

## Beispiele für Zugriffsprüfungen

Alle Beispiele stammen aus dem Wrapper für `Camera` im Spiel (`_LUAINSTANCE_ScriptedCamera`).

### Eigenschaft `Camera.allowHDR` lesen (get)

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

Der Aufruf ist für jede VM, jeden Inhaltstyp und jeden Besitzer erlaubt. Bei einem Rückruf über die Ereignis-Positivliste ist er gesperrt. Der Geltungsbereich ist standardmäßig `ANY`. Du kannst also `allowHDR` auch an einer Kamera in fremden Inhalten lesen, die du etwa über die Szenenhierarchie gefunden hast.

### Eigenschaft `Camera.allowHDR` schreiben (set)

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

Die Masken der ersten drei Achsen bleiben gleich. Für den Geltungsbereich ist jetzt `SELF` erforderlich. Das HDR-Flag kannst du an jeder Kamera lesen. *Ändern* kannst du es nur an einer Kamera innerhalb der Hierarchie deines eigenen Wurzelobjekts.

Werte überall lesen und nur bei `SELF` schreiben zu können, ist ein Muster, das dir im ganzen Modul `UnityEngine` begegnet.

### RenderTexture-Handle über `Camera.activeTexture` lesen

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

Auch manche Getter prüfen den Geltungsbereich. Beim Lesen von `activeTexture` bekommst du ein Handle auf die aktive Textur. Der Wrapper beschränkt den Zugriff deshalb auf `SELF`. Der neue `_LUAINSTANCE_ScriptedRenderTexture` übernimmt seinen Geltungsbereich aus `Context`.

## Einschränkungen für Skripte je nach Kontext

| Das Skript hängt an | `objContext` | Typischer `ownerContext` | Hinweise |
| --- | --- | --- | --- |
| Deinem getragenen Avatar | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` verweist auf dich. Die Wrapper für Viseme und AAS erlauben Schreibzugriffe nur mit `SELF`. |
| Dem Avatar eines anderen Spielers | `AVATAR` | `OTHER` | `IsWornByMe == false`. Aufrufe, die deinen eigenen Spieler über die API ändern (`SetFlight` und ähnliche Methoden), scheitern an der Besitzerprüfung. |
| Einem Prop, das du gespawnt hast | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Du kannst die Transforms und Materialien des eigenen Props ändern (Geltungsbereich `SELF`). Auf das Prop eines anderen Spielers kannst du auf diese Weise keine Kraft ausüben. |
| Einem Prop, das jemand anderes gespawnt hat | `PROP` | `OTHER` | Lesezugriffe sind erlaubt. Schreibzugriffe auf den Skriptzustand des Props scheitern an der Besitzerprüfung. |
| Dem Wurzelobjekt einer Welt | `WORLD` | `LOCAL` | Für den lokalen Spieler immer `LOCAL`. Dieser Fall erlaubt von allen fünf Fällen die meisten Zugriffe. |

Der Host trägt diese Kontextwerte beim Erstellen der VM in `CVRLuaContext` ein. Sie bleiben für die Lebensdauer der VM gleich. Bei einem Avatarwechsel startet die VM vollständig neu.

## Verhalten bei einem Zugriffsfehler

`ScriptRuntimeException` ist eine reguläre MoonSharp-Ausnahme. Der C#-Wrapper löst sie aus und in Lua kommt sie als Laufzeitfehler an. CVR-Skripte können sie mangels Fehlerbehandlungsfunktionen (`pcall`, `xpcall`, `error`) nicht abfangen. Prüfe deshalb vor dem Aufruf den Kontext mit `IsWornByMe`, `IsSpawnedByMe` oder `RunningIn*`. Das Spiel protokolliert den Fehler zusammen mit dem Aufrufstack des Skripts.

Die Meldung nennt die Achse, an der die Prüfung gescheitert ist. So sehen typische Meldungen aus.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Unmittelbar vor der Ausnahme ruft der Wrapper `Debug.Log(Context)` auf. Dadurch stehen im Spielerlog auch alle Kontextwerte.

## Faustregeln

Diese Muster gelten für rund 95 % der Bindungen. Einzelne Wrapper können strengere Regeln anwenden.

| Art des Aufrufs | Typische Maske für Umgebung × Objekt × Besitzer × Geltungsbereich |
| --- | --- |
| Getter einer Unity-Eigenschaft (etwa `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` erlaubt Lesezugriffe in der gesamten Szene. |
| Setter einer Unity-Eigenschaft (etwa `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` erlaubt Änderungen nur an eigenen Inhalten. |
| Instanzmethode, die den Zustand ändert (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statische Hilfsmethoden (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Es gibt kein `this`, dessen Geltungsbereich geprüft werden könnte. |
| Konstruktoren für Welten (etwa `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` erlaubt den Aufruf nur aus einem Weltskript. |
| Singleton-APIs (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Der Geltungsbereich ist `NOT_AVAILABLE`, daher entfällt diese Prüfung. Die meisten Member sind nur auf dem `CLIENT` verfügbar. |

Wie in der WASM-Sandbox kannst du in der ganzen Szene lesen und nur eigene Inhalte ändern. Du kannst von einem Avatar aus einen Raycast in der Welt ausführen, die Position eines anderen Spielers abfragen oder alle Spawnables durchlaufen. Fremde Inhalte sind schreibgeschützt.

Wenn ein Wrapperaufruf mit `ScriptRuntimeException` fehlschlägt, findest du die betroffene Achse in der Fehlermeldung. Die Tabelle zeigt, was du je nach Achse prüfen kannst.

| Achse in der Meldung | Bedeutung und Abhilfe |
| --- | --- |
| `environment context` | Der Aufruf ist im aktuellen Kontext `CLIENT` oder `SERVER` gesperrt. Relevant wird diese Unterscheidung erst, wenn es eine Server-Laufzeitumgebung gibt. |
| `object context` | Die API ist nur für Welten, Avatare oder Props verfügbar. Verschiebe die Logik in ein Skript am passenden Inhaltstyp. |
| `owner context` | Der Inhalt gehört dir nicht. Prüfe den Besitzer vor dem Aufruf etwa mit `if IsWornByMe then ...` oder `if IsSpawnedByMe then ...`. |
| `scope context` | Du hast auf etwas außerhalb der Hierarchie deines Wurzelobjekts zugegriffen. Verwende eine Referenz innerhalb deiner Hierarchie, etwa über `BoundObjects`, einen untergeordneten Transform oder den CCK-Editor. Für reine Abfragen kannst du eine schreibgeschützte API verwenden. |

## Quelle

Das Modell ist in `CVRLuaContext`, `CVRLuaContextPolicy` und `CVRLuaContextTypeExtensions` im Spiel sowie in den Enums `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` und `CVRLuaScopeContext` definiert. Die Prüfungen stehen in `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Verwandte Themen

Die [Bindungsübersicht](./bindings) führt alle durch Wrapper bereitgestellten Typen nach Modul auf. Unter [Sicherheit](../security) findest du allgemeine Hinweise für deine Skripte. Die WASM-Laufzeitumgebung verwendet dasselbe Modell mit drei Achsen. Wie es ohne die Umgebungsachse funktioniert, steht unter [Berechtigungen](/wasm/permissions).
