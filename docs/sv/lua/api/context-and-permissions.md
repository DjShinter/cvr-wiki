---
title: "Kontext och behörigheter"
description: "BaseScriptedWrapper kontrollerar miljö, objekt, ägare och åtkomstomfång när ett skript läser eller skriver en egenskap eller anropar en metod."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Varje genererad metod i ett Lua-omslag kör `CheckIfCanAccess{Property,Method,Constructor}` innan den kommer åt objektet i omslaget. För var och en av fyra dimensioner gör kontrollen en bitvis OCH-operation mellan anropets mask och det aktuella värdet i `CVRLuaContext`. Miljön anger om den virtuella maskinen (VM) körs på klienten eller servern. Objektet anger om skriptet hör till en avatar, en prop, en värld eller listan över tillåtna händelser. Ägaren anger om den lokala användaren bär avataren eller har spawnat propen. Åtkomstomfånget anger om objektet i omslaget hör till skriptets eget innehåll, externt innehåll eller något internt i spelmotorn. Om resultatet blir noll i någon dimension kastar omslaget `ScriptRuntimeException`. Felmeddelandet anger vilken kontroll som nekade anropet.

## De fyra dimensionerna

Alla fyra är uppräkningstyper med `[Flags]`, så en och samma kontroll kan tillåta flera värden.

### Miljön där den virtuella maskinen körs

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Det finns också en separat uppräkningstyp för miljöflaggor. Den styr vilka händelser skriptet *får* prenumerera på, oavsett var det körs för tillfället.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

I det aktuella spelbygget har varje `CVRLuaContextPolicy` inställningen `allowOnClient: true, allowOnServer: false`, så skripten körs bara på klienten. Stödet för en servermiljö gör det möjligt att lägga till Lua-logik som bara körs på servern utan att behöva leverera nya omslag.

### Typen av innehåll som skriptet ligger i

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

Objektkontexten sätts en gång, när `LuaScriptFactory.ForLuaBehaviour` undersöker innehållets rot medan den skapar `CVRLuaContext`.

| Innehållets rot | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Världens scen | `WORLD` |

Spelmotorn sätter `EVENT_WHITELIST` bara vid anrop via en reserverad händelseväg. Vanliga metoder i omslagen använder masken `ALL_BUT_EVENTS`, som utesluter det värdet.

### Vem som kontrollerar innehållet

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Innehåll | Ägarvärde |
| --- | --- |
| Avatar | `LOCAL` enbart om den lokala spelaren bär avataren. Motsvarar den globala flaggan `IsWornByMe`. |
| Prop | `LOCAL` enbart om den lokala spelaren spawnade propen. Motsvarar `IsSpawnedByMe`. |
| Värld | I praktiken alltid `LOCAL`, eftersom det bara är den lokala spelaren som styr världsskripten. |

### Åtkomstomfånget för objektet i anropet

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

Åtkomstomfånget sätts på omslaget när spelmotorn för över objektet till Lua. Lua-omslagen implementerar `IScriptedWrapper`, som har en `ScopeContext`.

| Åtkomstomfång | Betydelse |
| --- | --- |
| `SELF` | Det omslutna objektet av typen `GameObject` eller `Component` ligger under skriptets rot i transformhierarkin. Det här är det vanligaste fallet. `gameObject`, `transform`, allt du når via `BoundObjects` och allt som omslaget skapar åt skriptet får `SELF` från början. |
| `EXTERNAL_CONTENT` | Referensen kommer från ett objekt utanför skriptets rot, till exempel en fjärrspelares `Avatar`, en annan prop du hittade via `SpawnableAPI.AllSpawnables` eller en transformkomponent som ett hjälpanrop till världens API hämtade utifrån. |
| `INTERNAL` | Reserverat för spelmotorns interna omslag, som skriptet inte får komma åt. |
| `NONE` | Objektet tillhör en prefabresurs och finns inte i scenen. Bara världsskript kan binda prefabs. |
| `NOT_AVAILABLE` | Specialvärde för API-omslag som representerar en enda instans (`PlayerAPI`, `InstancesAPI` och liknande) och som saknar eget åtkomstomfång. När ett omslag har `NOT_AVAILABLE` *hoppar kontrollen över åtkomstomfånget*, som koden nedan visar. |

## Åtkomstkontrollen `CheckIfCanAccess`

Varje genererat omslag anropar en av tre hjälpmetoder i sin basklass.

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

De två andra metoderna, `CheckIfCanAccessProperty` och `CheckIfCanAccessConstructor`, fungerar på samma sätt. Metoden för egenskaper tar också flaggan `isSet` så att felmeddelandet kan ange `get` eller `set`.

När `ScopeContext` är `NOT_AVAILABLE` hoppas kontrollen av åtkomstomfånget över. Därför kan du anropa API-omslag som `PlayerAPI` och `InstancesAPI` oavsett åtkomstomfång.

## Kontext och policy

Tillståndet för varje virtuell maskin finns i `CVRLuaContext`.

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

Vilken `Policy` du får avgörs av objekttypen. Värdet hämtas från `CVRLuaContextPolicy.AVATAR`, `...PROP` eller `...WORLD`.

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

I dag är alla tre policyer likadana och tillåter bara körning på klienten. Kopplingen mellan uppräkningstypen och policyn finns i `CVRLuaContextTypeExtensions`.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

En kontext med `EVENT_WHITELIST` skulle ge ett fel i uttrycket, eftersom policyn bara gäller de tre innehållstyperna.

## Genomgång med exempel

Alla exempel kommer från spelets omslag för `Camera` (`_LUAINSTANCE_ScriptedCamera`).

### Läs egenskapen `Camera.allowHDR` (get)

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

Här tillåts alla virtuella maskiner, alla innehållstyper och alla ägare. Undantaget är återanrop via listan över tillåtna händelser. Standardvärdet för åtkomstomfånget är `ANY`, så du kan läsa `allowHDR` även på en kamera i externt innehåll som du hittat via scenhierarkin.

### Skriv till egenskapen `Camera.allowHDR` (set)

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

De första tre dimensionerna är desamma. Åtkomstomfånget måste nu vara `SELF`. Du kan läsa HDR-flaggan på vilken kamera som helst. Du kan bara *ändra* den på kameror inom ditt eget innehåll.

Mönstret med fri läsning och skrivning begränsad till `SELF` återkommer i hela modulen `UnityEngine`.

### Läs ett RenderTexture-handtag via `Camera.activeTexture`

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

Även vissa läsningar kontrollerar åtkomstomfånget. När du läser `activeTexture` får du ett handtag till den aktiva texturen. Därför kräver omslaget `SELF`. Det nya `_LUAINSTANCE_ScriptedRenderTexture` ärver sitt åtkomstomfång från `Context`.

## Så begränsas skriptet i de olika kontexterna

| Skriptet sitter på | `objContext` | Typiskt värde för `ownerContext` | Anmärkningar |
| --- | --- | --- | --- |
| Avataren du bär | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` syftar på dig. Omslagen för visem och AAS kräver `SELF` vid skrivning. |
| En fjärrspelares avatar | `AVATAR` | `OTHER` | `IsWornByMe == false`. Anrop som ändrar något via API:t för din egen spelare (`SetFlight` och liknande) nekas av ägarkontrollen. |
| En prop du spawnade | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Du kan ändra propens egna transformkomponenter och material (åtkomstomfång `SELF`). Du får inte flytta andra spelares props. |
| En prop som någon annan spawnade | `PROP` | `OTHER` | Du kan läsa värdena. Ägarkontrollen nekar anrop som ändrar propens tillstånd via skript. |
| En världsrot | `WORLD` | `LOCAL` | Alltid `LOCAL` för den lokala spelaren. Här har skriptet störst åtkomst av de fem fallen. |

Spelmotorn lägger in de här värdena i `CVRLuaContext` när den skapar den virtuella maskinen. De ändras aldrig efteråt. När du byter avatar startas hela den virtuella maskinen om.

## När en kontroll misslyckas

`ScriptRuntimeException` är ett vanligt MoonSharp-undantag som C#-omslaget kastar. Lua får det som ett körtidsfel. CVR-skript saknar felhanteringsfunktionerna (`pcall`, `xpcall`, `error`), så du kan inte fånga undantaget. Kontrollera kontexten före anropet med `IsWornByMe`, `IsSpawnedByMe` eller `RunningIn*`. Felet loggas tillsammans med skriptets stack.

Felmeddelandet anger vilken kontroll som nekade anropet.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Precis innan undantaget kastas körs `Debug.Log(Context)`, så alla kontextvärden hamnar också i spelloggen.

## Tumregler

De här mönstren täcker ungefär 95 % av bindningarna. Enskilda omslag kan ha strängare regler.

| Typ av anrop | Typisk mask för miljö × objekt × ägare × åtkomstomfång |
| --- | --- |
| Läs en egenskap i Unity (till exempel `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Du kan läsa från alla objekt i scenen. |
| Skriv till en egenskap i Unity (till exempel `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. Du kan bara ändra ditt eget innehåll. |
| Instansmetoder som ändrar tillstånd (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statiska hjälpmetoder (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Det finns inget `this` vars åtkomstomfång behöver kontrolleras. |
| Konstruktorer för världsskript (till exempel `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)`. Du kan bara anropa dem från ett världsskript. |
| API:er med en enda instans (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Åtkomstomfånget är `NOT_AVAILABLE`, så det kontrolleras inte alls. De flesta medlemmarna är bara tillgängliga för `CLIENT`. |

Principen är densamma som i WASM-sandlådan. Du kan läsa från alla objekt i scenen, till exempel göra ett stråltest mot världen från en avatar, hämta en fjärrspelares position eller lista alla spawnables. Du får bara ändra ditt eget innehåll.

När ett anrop till ett omslag ger `ScriptRuntimeException`, använd texten i felmeddelandet för att hitta rätt rad här.

| Text i felmeddelandet | Betydelse och åtgärd |
| --- | --- |
| `environment context` | Anropet är inte tillåtet i den aktuella miljön, `CLIENT` eller `SERVER`. Det här spelar roll först om en körmiljö för servrar släpps. |
| `object context` | API:t är bara tillgängligt för en viss innehållstyp, till exempel världar, avatarer eller props. Flytta logiken till ett skript i rätt typ av innehåll. |
| `owner context` | Du äger inte innehållet. Kontrollera vem som äger det före anropet, till exempel med `if IsWornByMe then ...` eller `if IsSpawnedByMe then ...`. |
| `scope context` | Anropet försökte komma åt något utanför roten för ditt eget innehåll. Använd en referens inom din rot via `BoundObjects`, en underordnad transformkomponent eller CCK-redigeraren. Du kan också använda ett skrivskyddat API. |

## Källa

Modellen definieras av `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` och uppräkningstyperna `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` och `CVRLuaScopeContext` i spelet. Kontrollerna finns i `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Relaterat

[Bindningskatalogen](./bindings) listar alla omslutna typer per modul. Under [Säkerhet](../security) finns allmänna råd för dig som skriver skript. Körmiljön för WASM använder samma modell med tre dimensioner. Miljön ingår inte där. Läs mer på sidan om [behörigheter](/wasm/permissions) för WASM.
