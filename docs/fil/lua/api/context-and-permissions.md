---
title: "Context at mga Pahintulot"
description: "Pagsusuri ng access sa apat na axis (Environment × Object × Owner × Scope) na isinasagawa ng BaseScriptedWrapper sa bawat pagbasa o pagtatakda ng property at bawat tawag sa method."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Bago i-access ang object na may wrapper, pinapatakbo ng bawat awtomatikong nabuong method ng Lua wrapper ang `CheckIfCanAccess{Property,Method,Constructor}`. Sa bawat isa sa apat na axis, gumagamit ang pagsusuri ng bitwise AND sa mask na kailangan ng tawag at sa katapat na value mula sa kasalukuyang `CVRLuaContext`. Tinutukoy ng Environment kung sa client o server tumatakbo ang VM, at ng Object kung nasa avatar, prop, world o allowlist ng event ang script. Tinutukoy naman ng Owner kung ang lokal na user ang gumagamit ng avatar o nag-spawn ng prop, at ng Scope kung kabilang ang object na may wrapper sa sariling content ng script, sa ibang content o sa panloob na bahagi ng engine. Kapag zero ang resulta sa kahit isang axis, naglalabas ang wrapper ng `ScriptRuntimeException` na laging nagsasaad kung aling axis ang hindi pumasa sa pagsusuri.

## Apat na axis ng pagsusuri [#the-four-axes]

Dahil `[Flags]` enum ang bawat isa sa apat na axis, maaaring tumanggap ng mahigit isang value ang iisang pagsusuri.

### Environment at lokasyon ng VM [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

May katapat itong enum para sa mga environment flag. Nakasaad doon kung saan *pinapayagang* mag-subscribe ang script, samantalang sa unang enum nakasaad kung saan ito kasalukuyang tumatakbo.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Sa kasalukuyang build ng laro, `allowOnClient: true, allowOnServer: false` ang bawat `CVRLuaContextPolicy`, kaya sa client lamang tumatakbo ang mga script. Nakasama na ang axis para sa server upang maidagdag sa hinaharap ang Lua logic na doon lamang tatakbo, nang hindi na kailangang ilabas muli ang mga wrapper.

### Object at uri ng content ng script [#object-what-kind-of-content-hosts-the-script]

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

Minsan lamang itinatakda ang object context, sa pagsusuri ng `LuaScriptFactory.ForLuaBehaviour` sa root ng content habang binubuo ang `CVRLuaContext`.

| Root ng content | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Scene ng isang world | `WORLD` |

Itinatakda lamang ng engine ang `EVENT_WHITELIST` habang tumatawag ito sa isang nakalaang path para sa event. Hindi kasama ang value na iyon sa mask na `ALL_BUT_EVENTS` na ginagamit ng mga karaniwang method ng wrapper.

### Owner at kontrol sa content [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Content | Value ng Owner |
| --- | --- |
| Avatar | `LOCAL` lamang kung ang lokal na manlalaro ang gumagamit ng avatar, gaya ng isinasaad ng global na `IsWornByMe`. |
| Prop | `LOCAL` lamang kung ang lokal na manlalaro ang nag-spawn ng prop, gaya ng isinasaad ng `IsSpawnedByMe`. |
| World | Laging `LOCAL` sa praktika dahil ang lokal na manlalaro lamang ang nagpapasya para sa mga script sa world. |

### Scope ng object na ina-access [#scope-what-object-is-the-call-touching]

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

Sa sandaling i-marshal ng host ang object papuntang Lua, itinatakda ang saklaw sa wrapper. Ipinapatupad ng mga Lua wrapper ang `IScriptedWrapper`, na may `ScopeContext`.

| Saklaw | Kahulugan |
| --- | --- |
| `SELF` | Ang `GameObject` o `Component` na may wrapper ay nasa ilalim ng root transform ng script. Ito ang karaniwang saklaw, dahil `SELF` ang unang value ng `gameObject`, `transform`, anumang reference na makukuha sa `BoundObjects`, at anumang nililikha ng wrapper para sa script. |
| `EXTERNAL_CONTENT` | Mula sa labas ng root ng script ang reference na may wrapper. Maaaring ito ang `Avatar` ng remote na manlalaro, isa pang prop na nahanap sa `SpawnableAPI.AllSpawnables`, o transform mula sa ibang content na ibinalik ng helper API ng world. |
| `INTERNAL` | Nakalaan sa mga panloob na wrapper ng engine, na hindi dapat i-access ng script. |
| `NONE` | Bahagi ng prefab asset ang object sa halip na maging object sa scene. Mga script sa world lamang ang maaaring mag-bind ng prefab. |
| `NOT_AVAILABLE` | Espesyal na value para sa mga singleton na API wrapper (`PlayerAPI`, `InstancesAPI` at mga katulad nito) na walang sariling saklaw na maaaring suriin. Kapag `NOT_AVAILABLE` ang value sa wrapper, *nilalaktawan* ang pagsusuri ng saklaw gaya ng makikita sa code sa ibaba. |

## Pagsusuri gamit ang `CheckIfCanAccess` [#the-checkifcanaccess-gate]

Bawat awtomatikong nabuong wrapper ay tumatawag sa isa sa tatlong helper ng base class nito.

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

Gayon din ang pagsusuring ginagawa ng dalawa pang method na `CheckIfCanAccessProperty` at `CheckIfCanAccessConstructor`. Sa method para sa property lamang may dagdag na flag na `isSet`, upang matukoy sa error kung `get` o `set` ang tinawag.

Kapag `NOT_AVAILABLE` ang `ScopeContext`, nilalaktawan ang pagsusuri ng saklaw, kaya matatawag ang mga singleton na API wrapper gaya ng `PlayerAPI` o `InstancesAPI` anuman ang saklaw.

## Context at policy [#context--policy]

Nakalagay sa `CVRLuaContext` ang state para sa bawat VM.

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

Ang `Policy` ay nagmumula sa isa sa mga nakatakdang value na `CVRLuaContextPolicy.AVATAR`, `...PROP` o `...WORLD`.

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

Sa kasalukuyan, pare-pareho ang tatlong policy at sa client lamang tumatakbo ang mga script sa ilalim ng mga ito. Sa `CVRLuaContextTypeExtensions` itinutugma ang enum sa katumbas na policy.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Kung `EVENT_WHITELIST` ang context, maglalabas ng error ang switch dahil may katumbas na policy lamang ang tatlong uri ng content.

## Mga halimbawa ng pagsusuri [#worked-examples]

Hango ang lahat ng halimbawang ito sa wrapper ng `Camera` sa laro (`_LUAINSTANCE_ScriptedCamera`).

### Pagbasa ng property na `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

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

Pinapayagan ang pagbasa sa anumang VM, uri ng content at may-ari, maliban kung kasalukuyang tumatakbo ang callback para sa event na nasa allowlist. Dahil `ANY` ang default na saklaw, mababasa ang `allowHDR` kahit sa camera ng ibang content na nahanap sa scene graph.

### Pagtatakda ng property na `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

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

Pareho pa rin ang mga mask sa unang tatlong axis. Kailangang `SELF` na ngayon ang saklaw. Mababasa ng script ang HDR flag ng anumang camera at *mababago* ang flag sa mga camera sa loob ng root ng sarili nitong content lamang.

Sa buong module na `UnityEngine` makikita ang ganitong patakaran sa malayang pagbasa at pagsusulat na limitado sa `SELF`.

### Pagbasa ng handle ng RenderTexture sa `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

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

May mga getter ding sinusuri ang saklaw. Halimbawa, nagbabalik ang pagbasa sa `activeTexture` ng handle na tumutukoy sa aktuwal na object, kaya `SELF` lamang ang saklaw na pinapayagan ng wrapper. Minamana ng bagong `_LUAINSTANCE_ScriptedRenderTexture` ang saklaw mula sa `Context`.

## Mga limitasyon ng script sa bawat context [#how-a-script-is-narrowed-in-each-context]

| Kinalalagyan ng script | `objContext` | Karaniwang `ownerContext` | Mga detalye |
| --- | --- | --- | --- |
| Avatar na ginagamit ng lokal na manlalaro | `AVATAR` | `LOCAL` | Kapag `IsWornByMe == true`, ang lokal na manlalaro ang tinutukoy ng `PlayerAPI.LocalPlayer`. Pinapayagan lamang ng mga wrapper ng viseme at AAS ang pagsusulat sa `SELF`. |
| Avatar ng remote na manlalaro | `AVATAR` | `OTHER` | Sa context na `IsWornByMe == false`, hindi pumapasa sa pagsusuri ng may-ari ang pagsusulat sa API ng lokal na manlalaro (`SetFlight` at mga katulad nito). |
| Prop na na-spawn ng lokal na manlalaro | `PROP` | `LOCAL` | Kapag `IsSpawnedByMe == true`, maaaring baguhin ng script ang mga transform at material ng mismong prop (saklaw na `SELF`). Hindi nito maaaring itulak o igalaw ang prop ng ibang manlalaro. |
| Prop na na-spawn ng ibang manlalaro | `PROP` | `OTHER` | Maaaring magbasa ang script. Kapag magsusulat ito sa state ng prop na pinamamahalaan ng script, hindi papasa ang tawag sa pagsusuri ng may-ari. |
| Root ng isang world | `WORLD` | `LOCAL` | Laging `LOCAL` para sa lokal na manlalaro at may pinakamalawak na access sa limang context na nakalista. |

Isinasama ng host ang lahat ng value na ito sa `CVRLuaContext` sa pagbuo ng VM at hindi na binabago ang mga ito pagkatapos. Kapag nagpalit ng avatar, muling sinisimulan ang buong VM.

## Mga error sa pagsusuri ng access [#failure-mode]

Ang `ScriptRuntimeException` ay karaniwang exception ng MoonSharp na inilalabas ng C# wrapper at natatanggap ng Lua bilang runtime error. Hindi ito masasalo ng mga CVR script dahil walang mga function para sa pagproseso ng error (`pcall`, `xpcall`, `error`). Maaaring suriin muna ng script ang context gamit ang `IsWornByMe`, `IsSpawnedByMe` o `RunningIn*`. Isinusulat sa log ang error kasama ang stack ng script.

Tinutukoy ng mensahe ng error kung saang axis tinanggihan ang access, gaya ng ipinapakita sa mga halimbawa.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Bago ilabas ang exception, tumatakbo ang `Debug.Log(Context)`, kaya napupunta rin sa log ng manlalaro ang buong tuple ng context.

## Mga karaniwang patakaran [#rules-of-thumb]

Saklaw ng mga pattern na ito ang humigit-kumulang 95% ng mga binding, bagaman maaaring mas mahigpit ang pagsusuri ng ilang wrapper.

| Uri ng tawag | Karaniwang environment × object × owner × scope |
| --- | --- |
| Getter ng property para sa value sa Unity (halimbawa, `transform.position`) | Sa `(ANY, ALL_BUT_EVENTS, ANY, ANY)`, maaaring magbasa ng anumang nasa scene. |
| Setter ng property para sa value sa Unity (halimbawa, `transform.position =`) | Sa `(ANY, ALL_BUT_EVENTS, ANY, SELF)`, sariling content lamang ng script ang maaaring baguhin. |
| Instance method na nagsusulat sa state (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Mga static na helper (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | Sa `(ANY, ALL_BUT_EVENTS, ANY, ANY)`, walang `this` na susuriin para sa saklaw. |
| Mga constructor na para lamang sa world (halimbawa, `UnityEngine.NewMesh()`) | Ang `(ANY, WORLD, ANY, SELF)` ay para sa mga tawag mula lamang sa script na nasa world. |
| Mga singleton na API (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Dahil `NOT_AVAILABLE` ang saklaw, nilalaktawan ang buong pagsusuri ng saklaw. Para lamang sa `CLIENT` ang karamihan sa mga member ng mga API na ito. |

Gaya sa sandbox ng WASM, malawak ang saklaw ng pagbasa habang limitado ang pagsusulat. Maaaring basahin ng script ang anumang nasa scene, gaya ng pag-raycast sa world mula sa avatar, pagkuha ng posisyon ng remote na manlalaro o paglilista ng mga spawnable. Hindi ito maaaring magsulat sa ibang content.

Kapag naglabas ng `ScriptRuntimeException` ang tawag sa wrapper, makikita sa mensahe kung aling axis ang hindi pumasa sa pagsusuri. Nasa talahanayan ang kahulugan ng bawat axis at ang kaukulang solusyon.

| Axis sa mensahe | Kahulugan at solusyon |
| --- | --- |
| `environment context` | Sa kasalukuyang environment, `CLIENT` man o `SERVER`, hindi pinapayagan ang tawag. Magkakaroon lamang ng saysay ang pagkakaibang ito kung maglalabas ng runtime para sa server. |
| `object context` | Para lamang sa isang partikular na uri ng content ang API, world man, avatar o prop. Ilipat ang logic sa script na nakakabit sa tamang uri ng content. |
| `owner context` | Hindi pag-aari ng lokal na manlalaro ang content. Bago tumawag, suriin muna kung ang lokal na manlalaro ang may-ari, halimbawa gamit ang `if IsWornByMe then ...` o `if IsSpawnedByMe then ...`. |
| `scope context` | May in-access ang script sa labas ng root ng content nito. Ilagay ang reference sa loob ng root ng content na iyon gamit ang `BoundObjects`, isang child transform o ang editor ng CCK, o gumamit ng read-only na API. |

## Pinagmulan [#source]

Tinutukoy ang modelong ito ng `CVRLuaContext`, `CVRLuaContextPolicy` at `CVRLuaContextTypeExtensions` ng laro, kasama ang mga enum na `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` at `CVRLuaScopeContext`. Nasa `BaseScriptedWrapper` ang mismong mga pagsusuri (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Mga kaugnay na pahina [#related]

Nakapangkat ayon sa module ang lahat ng type na may wrapper sa [Katalogo ng mga Binding](./bindings), habang nasa [Gabay sa Seguridad para sa mga Creator](../security) ang mas pangkalahatang gabay para sa mga gumagawa ng script. Gumagamit din ng ganitong modelo ang WASM runtime, na may tatlong axis at walang hiwalay na pagsusuri ng environment, gaya ng inilalarawan sa [Mga Pahintulot at Pagkontrol ng Access](/wasm/permissions).
