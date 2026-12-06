---
title: "Kontext och behörigheter"
description: "BaseScriptedWrapper kontrollerar miljö, objekt, ägare och åtkomstomfång vid varje läsning och skrivning av egenskaper och vid varje metodanrop."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Varje genererad metod i en Lua-omslagsklass anropar `CheckIfCanAccess{Property,Method,Constructor}` innan den kommer åt objektet. I de fyra dimensionerna jämförs masken som anropet kräver med motsvarande värde i `CVRLuaContext` med hjälp av bitvis OCH. Körmiljön anger om den virtuella maskinen (VM) körs på klienten eller servern, medan objektkontexten anger om skriptet tillhör en avatar, en prop eller en värld, eller körs via listan över tillåtna händelser. Ägarkontexten visar om den lokala spelaren bär avataren eller har spawnat propen, och åtkomstomfånget visar om objektet hör till skriptets eget innehåll, till externt innehåll eller till spelmotorns interna objekt. Om resultatet blir noll i någon dimension kastar omslaget `ScriptRuntimeException` och anger i felmeddelandet vilken dimension som nekade åtkomst.

## Åtkomstkontrollens fyra dimensioner [#the-four-axes]

Varje dimension representeras av en uppräkningstyp med `[Flags]`, vilket gör att en och samma kontroll kan tillåta flera värden.

### Körmiljö [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

En separat uppräkningstyp för miljöflaggor anger vilka händelser skriptet *får* prenumerera på, oberoende av var det faktiskt körs.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

Skripten körs bara på klienten i den aktuella spelbuilden, eftersom varje `CVRLuaContextPolicy` har inställningen `allowOnClient: true, allowOnServer: false`. Dimensionen omfattar även servern så att Lua-logik som enbart körs där kan läggas till utan att omslagsklasserna behöver levereras på nytt.

### Objektkontext [#object-what-kind-of-content-hosts-the-script]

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

Objektkontexten fastställs en gång, när `LuaScriptFactory.ForLuaBehaviour` granskar innehållets rot medan den skapar `CVRLuaContext`.

| Rot för innehållet | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Världens scen | `WORLD` |

Spelmotorn använder `EVENT_WHITELIST` enbart vid anrop via en reserverad väg för händelser. Vanliga metoder i omslagsklasserna använder masken `ALL_BUT_EVENTS` och utesluter därmed det värdet.

### Ägarkontext [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Innehåll | Värde för ägarkontexten |
| --- | --- |
| Avatar | `LOCAL` om och endast om den lokala spelaren bär avataren, vilket motsvarar den globala flaggan `IsWornByMe`. |
| Prop | `LOCAL` om och endast om den lokala spelaren spawnade propen, vilket motsvarar `IsSpawnedByMe`. |
| Värld | I praktiken alltid `LOCAL`, eftersom den lokala spelaren ensam styr världsskripten. |

### Objektets åtkomstomfång [#scope-what-object-is-the-call-touching]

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

När spelmotorn för över ett objekt till Lua får omslaget sitt åtkomstomfång. Lua-omslagsklasserna implementerar `IScriptedWrapper`, som tillhandahåller värdet via `ScopeContext`.

| Åtkomstomfång | Betydelse |
| --- | --- |
| `SELF` | Ett `GameObject` eller en `Component` med detta åtkomstomfång ligger under skriptets rot i transformhierarkin. Det är det vanligaste fallet. `gameObject`, `transform`, alla objekt som är tillgängliga via `BoundObjects` och alla objekt som omslaget skapar åt skriptet får från början `SELF`. |
| `EXTERNAL_CONTENT` | Objektreferensen kommer från innehåll utanför skriptets rot, som en annan spelares `Avatar`, en annan prop som hittats via `SpawnableAPI.AllSpawnables` eller en extern transformkomponent som en hjälpfunktion i världs-API:t returnerat. |
| `INTERNAL` | Reserverat för spelmotorns egna omslag, som ligger helt utanför skriptets åtkomst. |
| `NONE` | Objektet tillhör en prefabresurs och är alltså inget scenobjekt. Bara världsskript kan binda prefabs. |
| `NOT_AVAILABLE` | Specialvärde för omslag till API:er med en enda instans (`PlayerAPI`, `InstancesAPI` och liknande), där ett eget åtkomstomfång saknar betydelse. När omslaget har `NOT_AVAILABLE` *hoppas kontrollen av åtkomstomfånget över*, som i koden nedan. |

## Åtkomstkontrollen `CheckIfCanAccess` [#the-checkifcanaccess-gate]

Åtkomstkontrollen i varje genererad omslagsklass går via en av basklassens tre hjälpmetoder.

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

De båda övriga metoderna, `CheckIfCanAccessProperty` och `CheckIfCanAccessConstructor`, använder samma kontroller. Den enda skillnaden är att metoden för egenskaper även tar flaggan `isSet`, så att felmeddelandet kan ange `get` eller `set`.

Om `ScopeContext` är `NOT_AVAILABLE` hoppas kontrollen av åtkomstomfånget över, vilket gör att API:er med en enda instans, som `PlayerAPI` och `InstancesAPI`, kan anropas oavsett åtkomstomfång.

## Kontext och policy [#context--policy]

Varje virtuell maskin har sitt tillstånd i `CVRLuaContext`.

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

Objektkontexten avgör vilken `Policy` som används. Värdet hämtas från `CVRLuaContextPolicy.AVATAR`, `...PROP` eller `...WORLD`.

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

Alla tre policyer har i dag samma inställningar och tillåter körning enbart på klienten. Kopplingen mellan uppräkningsvärdet och motsvarande policy definieras i `CVRLuaContextTypeExtensions`.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

En kontext med `EVENT_WHITELIST` skulle ge ett undantag i switchuttrycket, eftersom det bara finns policyer för de tre innehållstyperna.

## Exempel på åtkomstkontroller [#worked-examples]

Samtliga exempel är hämtade från spelets omslagsklass för `Camera` (`_LUAINSTANCE_ScriptedCamera`).

### Läsning av `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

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

Alla virtuella maskiner, innehållstyper och ägare har läsåtkomst, med undantag för återanrop via listan över tillåtna händelser. Eftersom åtkomstomfånget som standard är `ANY` kan skriptet via scenhierarkin hitta en kamera i externt innehåll och läsa dess `allowHDR`.

### Skrivning till `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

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

Samma regler gäller för de tre första dimensionerna, men skrivning kräver åtkomstomfånget `SELF`. Skriptet kan alltså läsa HDR-flaggan på alla kameror och får bara *ändra* den på kameror under rotobjektet för det egna innehållet.

Mönstret med läsning från valfritt innehåll och skrivning begränsad till `SELF` gäller i hela modulen `UnityEngine`.

### RenderTexture-handtag från `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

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

Vissa läsmetoder kontrollerar också åtkomstomfånget. Eftersom en läsning av `activeTexture` ger ett handtag till själva renderingstexturen kräver omslagsklassen `SELF`. Det nya omslaget av typen `_LUAINSTANCE_ScriptedRenderTexture` ärver åtkomstomfånget från `Context`.

## Åtkomst i olika skriptkontexter [#how-a-script-is-narrowed-in-each-context]

| Innehåll som skriptet tillhör | `objContext` | Typiskt värde för `ownerContext` | Anmärkningar |
| --- | --- | --- | --- |
| Den lokala spelarens aktuella avatar | `AVATAR` | `LOCAL` | `IsWornByMe == true` och `PlayerAPI.LocalPlayer` refererar till spelaren som bär avataren. Skrivning via omslagen för visem och AAS kräver åtkomstomfånget `SELF`. |
| En annan spelares avatar | `AVATAR` | `OTHER` | Vid `IsWornByMe == false` nekar ägarkontrollen ändringar via API:t för den lokala spelaren (`SetFlight` och liknande). |
| En prop som den lokala spelaren spawnade | `PROP` | `LOCAL` | Vid `IsSpawnedByMe == true` kan skriptet ändra propens egna transformkomponenter och material (åtkomstomfånget `SELF`), men det får inte flytta andra spelares props. |
| En prop som en annan spelare spawnade | `PROP` | `OTHER` | Skriptet kan läsa propens värden, men ägarkontrollen nekar skrivningar till propens skriptstyrda tillstånd. |
| Världens rotobjekt | `WORLD` | `LOCAL` | För den lokala spelaren gäller alltid `LOCAL`. Skript i den här kontexten har tillgång till fler API-funktioner än i de övriga fyra fallen. |

När spelmotorn skapar den virtuella maskinen anger den alla kontextvärden i `CVRLuaContext`, där de förblir oförändrade under maskinens livstid. Vid avatarbyte startas hela den virtuella maskinen om.

## Fel vid nekad åtkomst [#failure-mode]

C#-omslaget kastar `ScriptRuntimeException`, ett vanligt MoonSharp-undantag som når Lua som ett körfel. Eftersom CVR-skript saknar felhanteringsfunktionerna (`pcall`, `xpcall`, `error`) går det inte att fånga undantaget. Skriptet behöver därför kontrollera kontexten före anropet med `IsWornByMe`, `IsSpawnedByMe` eller `RunningIn*`. Spelet loggar felet tillsammans med skriptets stackspårning.

I exemplen nedan framgår det av felmeddelandet vilken dimension som nekade åtkomst.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Spelmotorn kör `Debug.Log(Context)` precis innan undantaget kastas, så att även samtliga kontextvärden skrivs till spelloggen.

## Tumregler [#rules-of-thumb]

Mönstren nedan täcker cirka 95 % av bindningarna, även om enskilda omslagsklasser kan ha strängare regler.

| Typ av anrop | Typisk mask för miljö × objekt × ägare × åtkomstomfång |
| --- | --- |
| Läsning av en Unity-egenskap (till exempel `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` ger läsåtkomst till alla objekt i scenen. |
| Skrivning till en Unity-egenskap (till exempel `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` tillåter bara ändringar i skriptets eget innehåll. |
| Skrivande instansmetoder (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statiska hjälpmetoder (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | Med `(ANY, ALL_BUT_EVENTS, ANY, ANY)` finns ingen begränsning av åtkomstomfånget, eftersom det inte finns något `this` att kontrollera. |
| Konstruktorer för världsskript (till exempel `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` innebär att bara världsskript kan anropa dem. |
| API:er med en enda instans (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Med `NOT_AVAILABLE` hoppas kontrollen av åtkomstomfånget över helt. De flesta medlemmarna är endast tillgängliga i `CLIENT`. |

Precis som i WASM-sandlådan har skriptet fri läsåtkomst medan skrivåtkomsten är begränsad. Skriptet kan läsa från alla objekt i scenen, till exempel göra ett stråltest mot världen från en avatar, hämta en annan spelares position eller lista alla props, men det får inte skriva till externt innehåll.

När ett anrop till en omslagsklass ger `ScriptRuntimeException` visar felmeddelandet vilken rad i tabellen som gäller.

| Text i felmeddelandet | Betydelse och åtgärd |
| --- | --- |
| `environment context` | Anropet saknar behörighet i den aktuella körmiljön, `CLIENT` eller `SERVER`. Det här får betydelse först om en körmiljö för servrar släpps. |
| `object context` | API:t är begränsat till en viss typ av innehåll, som världar, avatarer eller props. Problemet kan lösas genom att flytta logiken till ett skript som tillhör rätt innehållstyp. |
| `owner context` | Den lokala spelaren äger inte innehållet. Anropet behöver villkoras med en ägarkontroll, till exempel `if IsWornByMe then ...` eller `if IsSpawnedByMe then ...`. |
| `scope context` | Anropet gäller ett objekt utanför rotobjektet för skriptets eget innehåll. Referensen kan föras in under rotobjektet via `BoundObjects`, en underordnad transformkomponent eller redigeraren i CCK. Ett skrivskyddat API är också ett alternativ. |

## Källa [#source]

Spelets åtkomstmodell bygger på `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` samt uppräkningstyperna `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` och `CVRLuaScopeContext`. Själva kontrollerna ligger i `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Vidare läsning [#related]

I [bindningskatalogen](./bindings) är alla typer med bindning grupperade efter modul. Sidan om [säkerhet](../security) ger övergripande råd för skriptförfattare. WASM använder en variant av modellen där bara de tre övriga dimensionerna ingår. Den beskrivs på sidan om [WASM-behörigheter](/wasm/permissions).
