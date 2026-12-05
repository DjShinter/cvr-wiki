---
title: "Context at mga Pahintulot"
description: "Kontrol sa access ayon sa apat na axis (Environment × Object × Owner × Scope) na ipinapatupad ng BaseScriptedWrapper sa tuwing nagbabasa o nagse-set ng property o tumatawag ng method."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Tinatawag ng bawat nabuong method ng Lua wrapper ang `CheckIfCanAccess{Property,Method,Constructor}` bago nito i-access ang object na binalot nito. Sa bawat isa sa apat na axis, gumagamit ang pagsusuri ng bitwise AND sa pagitan ng mask na kailangan ng call at ng kasalukuyang value sa `CVRLuaContext`. Ang Environment ay kung sa client o server tumatakbo ang VM. Ang Object ay kung nasa avatar, prop, world o allowlist ng event ang script. Ang Owner ay kung ang lokal na user ang nagsusuot o nag-spawn ng content. Ang Scope ay kung ang object ay nasa sariling content ng script, nasa ibang content o internal sa engine. Kapag nag-zero ang resulta sa alinmang axis, magta-throw ang wrapper ng `ScriptRuntimeException`. Makikita mo sa error message kung aling axis ang bumagsak sa pagsusuri.

## Ang apat na axis

Mga `[Flags]` enum ang apat na ito, kaya puwedeng payagan ng isang pagsusuri ang ilang value nang sabay-sabay.

### Environment (saan tumatakbo ang VM?)

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

May hiwalay ding enum para sa mga environment flag. Ito ang nagtatakda kung saan *puwedeng* mag-subscribe ang script. Makikita sa naunang enum kung saan ito aktuwal na tumatakbo.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Sa kasalukuyang build ng laro, `allowOnClient: true, allowOnServer: false` ang bawat `CVRLuaContextPolicy`, kaya sa client lang tumatakbo ang mga script. Nariyan ang server axis para maidagdag balang araw ang Lua logic na sa server lang tumatakbo nang hindi kailangang maglabas ulit ng mga wrapper.

### Object (sa anong uri ng content nakakabit ang script?)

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

Isang beses lang sine-set ang object context. Ginagawa ito ng `LuaScriptFactory.ForLuaBehaviour` kapag sinusuri nito ang root ng content habang binubuo ang `CVRLuaContext`.

| Root ng content | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Scene ng world | `WORLD` |

Sine-set lang ng engine ang `EVENT_WHITELIST` habang may tawag sa nakalaang path para sa event. Gumagamit ng mask na `ALL_BUT_EVENTS` ang mga karaniwang method ng wrapper, kaya hindi sakop ang reserved na context na iyon.

### Owner (kontrolado ba ng lokal na user ang content?)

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
| Avatar | `LOCAL` kung ang lokal na manlalaro mismo ang nagsusuot ng avatar. Katumbas ito ng global na `IsWornByMe`. |
| Prop | `LOCAL` kung ang lokal na manlalaro mismo ang nag-spawn nito. Katumbas ito ng `IsSpawnedByMe`. |
| World | Sa praktika, laging `LOCAL` dahil ang lokal na manlalaro lang ang nagpapasya para sa mga world script. |

### Scope (anong object ang ina-access ng call?)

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

Itinatakda ang saklaw ng wrapper sa sandaling ipasa ng host ang object sa Lua. Ini-implement ng mga Lua wrapper ang `IScriptedWrapper`, na naglalaman ng `ScopeContext`.

| Saklaw | Kahulugan |
| --- | --- |
| `SELF` | Nasa ilalim ng root transform ng script ang `GameObject` o `Component` na may wrapper. Ito ang karaniwang kaso. Nagsisimula sa `SELF` ang `gameObject`, `transform`, anumang maa-access mo sa `BoundObjects` at anumang ginawa ng wrapper para sa script. |
| `EXTERNAL_CONTENT` | Galing sa labas ng root ng script ang reference na may wrapper. Halimbawa, puwede itong `Avatar` ng remote na manlalaro, ibang prop na nakita mo gamit ang `SpawnableAPI.AllSpawnables`, o transform mula sa ibang content na ibinalik ng helper API ng world. |
| `INTERNAL` | Nakalaan para sa mga wrapper na internal sa engine at hindi dapat i-access ng script. |
| `NONE` | Bahagi ng prefab asset ang object at wala ito sa scene. Ang mga world script lang ang puwedeng mag-bind ng prefab. |
| `NOT_AVAILABLE` | Espesyal na value para sa mga singleton na API wrapper (`PlayerAPI`, `InstancesAPI` at mga katulad nito) na walang sariling makabuluhang saklaw. Kapag `NOT_AVAILABLE` ang value ng wrapper, *nilalaktawan* ang pagsusuri ng saklaw, gaya ng makikita sa code sa ibaba. |

## Pagsusuri gamit ang `CheckIfCanAccess`

Tumatawag ang bawat nabuong wrapper ng isa sa tatlong helper mula sa base class nito.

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

Ganoon din ang ginagawa ng dalawa pang method na `CheckIfCanAccessProperty` at `CheckIfCanAccessConstructor`. Sa bersiyon para sa property, may dagdag na flag na `isSet` para masabi sa error kung `get` o `set` ang ginawa.

Nilalaktawan ang pagsusuri ng saklaw kapag `NOT_AVAILABLE` ang `ScopeContext`. Kaya puwede mong tawagin ang mga singleton na API wrapper gaya ng `PlayerAPI` o `InstancesAPI` anuman ang saklaw.

## Context at policy

Nasa `CVRLuaContext` ang state ng bawat VM.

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

Kinukuha ang `Policy` mula sa `CVRLuaContextPolicy.AVATAR`, `...PROP` o `...WORLD`.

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

Pare-pareho ang tatlong policy sa kasalukuyan at sa client lang pinapayagan ang lahat. Nasa `CVRLuaContextTypeExtensions` ang pagtutugma ng enum sa policy.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Magkaka-error sa switch kapag `EVENT_WHITELIST` ang context, dahil para lang sa tatlong uri ng content ang policy.

## Mga halimbawa ng pagsusuri

Mula sa wrapper ng `Camera` sa laro (`_LUAINSTANCE_ScriptedCamera`) ang lahat ng halimbawang ito.

### Pagbasa ng property na `Camera.allowHDR` (get)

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

Puwede ito sa kahit anong VM, uri ng content at may-ari, maliban habang tumatakbo ang callback sa allowlist ng event. Default na `ANY` ang saklaw, kaya mababasa mo ang `allowHDR` kahit sa camera na nasa ibang content na nakita mo sa scene graph.

### Pag-set ng property na `Camera.allowHDR` (set)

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

Pareho pa rin ang unang tatlong axis. Kailangan namang `SELF` ang saklaw. Mababasa mo ang HDR flag ng kahit anong camera, at *mababago* mo ito sa mga camera lang na nasa loob ng root ng sarili mong content.

Makikita mo sa buong module na `UnityEngine` ang ganitong pattern. Puwede kang magbasa kahit saan, at sa `SELF` ka lang puwedeng magsulat.

### Pagbasa ng RenderTexture handle na `Camera.activeTexture`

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

Sinusuri rin ang saklaw ng ilang getter. Makakakuha ka ng live na handle kapag binasa mo ang `activeTexture`, kaya nililimitahan ng wrapper ang access sa `SELF`. Namamana ng bagong `_LUAINSTANCE_ScriptedRenderTexture` ang saklaw nito mula sa `Context`.

## Mga limitasyon ng script sa bawat context

| Kinalalagyan ng script | `objContext` | Karaniwang `ownerContext` | Mga detalye |
| --- | --- | --- | --- |
| Avatar na suot mo | `AVATAR` | `LOCAL` | `IsWornByMe == true`. Ikaw ang tinutukoy ng `PlayerAPI.LocalPlayer`. Sa `SELF` lang pinapayagang magsulat ang mga wrapper ng viseme at AAS. |
| Avatar ng remote na manlalaro | `AVATAR` | `OTHER` | `IsWornByMe == false`. Babagsak sa pagsusuri kung sino ang may-ari ang mga tawag na nagbabago ng state sa sarili mong player API (`SetFlight` at mga katulad nito). |
| Prop na ikaw ang nag-spawn | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Puwede mong baguhin ang mga transform at material ng sarili mong prop (saklaw na `SELF`). Hindi mo puwedeng itulak o igalaw ang prop ng ibang manlalaro. |
| Prop na ibang tao ang nag-spawn | `PROP` | `OTHER` | Puwede kang magbasa. Babagsak sa pagsusuri kung sino ang may-ari ang mga tawag na nagbabago sa scripted state ng prop. |
| Root ng isang world | `WORLD` | `LOCAL` | Laging `LOCAL` para sa lokal na manlalaro. Ito ang may pinakamalawak na access sa lima. |

Ipinapasa ng host ang lahat ng value na ito sa `CVRLuaContext` kapag binubuo nito ang VM. Nakatakda na ang mga iyon pagkatapos. Kapag nagpalit ka ng avatar, magre-restart ang buong VM.

## Kapag bumagsak ang pagsusuri

Ang `ScriptRuntimeException` ay karaniwang exception ng MoonSharp na tina-throw ng C# wrapper at natatanggap ng Lua bilang runtime error. Walang mga function ang mga CVR script para humawak ng error (`pcall`, `xpcall`, `error`), kaya hindi mo ito masasalo. Suriin muna ang context gamit ang `IsWornByMe`, `IsSpawnedByMe` o `RunningIn*`. Nilo-log ang error kasama ng stack ng script.

Makikita sa error message kung aling axis ang bumagsak. Narito ang ilang halimbawa.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Tumatakbo ang `Debug.Log(Context)` bago mismo i-throw ang exception, kaya kasama rin ang buong tuple ng context sa log ng manlalaro.

## Mga karaniwang patakaran

Saklaw ng mga pattern na ito ang humigit-kumulang 95% ng mga binding. Puwedeng mas mahigpit ang ilang wrapper.

| Uri ng call | Karaniwang environment × object × owner × scope |
| --- | --- |
| Property getter para sa value mula sa Unity (halimbawa, `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Puwede kang magbasa ng kahit ano sa scene. |
| Property setter para sa value mula sa Unity (halimbawa, `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. Sarili mong content lang ang puwede mong baguhin. |
| Instance method na nagsusulat ng state (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Mga static na helper (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Walang `this` na susuriin ang saklaw. |
| Mga constructor para lang sa world (halimbawa, `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`. Matatawag lang mula sa world script. |
| Mga singleton na API (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | `NOT_AVAILABLE` ang saklaw, kaya nilalaktawan ang buong pagsusuri ng saklaw. Karamihan sa mga miyembro ng mga ito ay para lang sa `CLIENT`. |

Pareho ang prinsipyo sa WASM sandbox. Malaya kang magbasa sa scene (mag-raycast sa world mula sa avatar, alamin ang posisyon ng remote na manlalaro o ilista ang mga spawnable). Hanggang sa sarili mong content lang ang puwede mong baguhin.

Kapag nag-fail ang tawag sa wrapper at nag-throw ito ng `ScriptRuntimeException`, hanapin ang axis sa mensahe at tingnan ang katumbas nito rito.

| Axis sa mensahe | Kahulugan at solusyon |
| --- | --- |
| `environment context` | Kasalukuyang bawal ang call sa `CLIENT` o `SERVER`. Magiging mahalaga lang ito kung maglalabas ng server runtime. |
| `object context` | Para lang sa world, avatar o prop ang API. Ilipat ang logic sa script na nakakabit sa tamang uri ng content. |
| `owner context` | Hindi ikaw ang may-ari ng content na ito. Suriin muna kung ikaw ang may-ari bago tumawag, halimbawa gamit ang `if IsWornByMe then ...` o `if IsSpawnedByMe then ...`. |
| `scope context` | May in-access ka sa labas ng root ng sarili mong content. Ilagay ang reference sa loob ng root mo (gamit ang `BoundObjects`, isang child transform o ang CCK editor), o gumamit ng read-only na API. |

## Pinagmulan

Nakatakda ang modelong ito sa `CVRLuaContext`, `CVRLuaContextPolicy` at `CVRLuaContextTypeExtensions` ng laro, pati sa mga enum na `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` at `CVRLuaScopeContext`. Nasa `BaseScriptedWrapper` mismo ang mga pagsusuri (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Tingnan din

Nakalista sa [Katalogo ng mga Binding](./bindings) ang lahat ng type na may wrapper ayon sa module. Nasa [Seguridad](../security) ang mga pangkalahatang gabay para sa mga gumagawa ng script. Gumagamit ang WASM runtime ng bersiyon ng parehong modelo na may tatlong axis at walang hiwalay na paghahati ayon sa environment. Inilalarawan ito sa page na [Mga Pahintulot](/wasm/permissions) ng WASM.
