---
title: "Kontekst og tilladelser"
description: "BaseScriptedWrapper kontrollerer adgangen langs fire akser (miljø × objekt × ejer × adgangsområde), hver gang du læser eller skriver en egenskab eller kalder en metode."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Hver genereret Lua-wrappermetode kører `CheckIfCanAccess{Property,Method,Constructor}`, før den tilgår objektet i wrapperen. For hver af de fire akser udfører kontrollen en bitvis AND mellem kaldets påkrævede maske og den aktuelle værdi i `CVRLuaContext`. Miljøet angiver, om den virtuelle maskine kører på klienten eller serveren. Objektet angiver, om scriptet ligger på en avatar, en prop, i en verden eller på tilladelseslisten for hændelser. Ejeren angiver, om den lokale spiller bærer avataren eller spawnede proppen. Adgangsområdet angiver, om objektet i wrapperen hører til scriptets eget indhold, eksternt indhold eller noget internt i spilmotoren. Hvis resultatet er nul på en af akserne, udløser wrapperen en `ScriptRuntimeException`. Fejlmeddelelsen angiver den akse, hvor adgangen blev afvist.

## De fire akser

Alle fire akser bruger enumtyper med `[Flags]`, så en kontrol kan tillade flere værdier på én gang.

### Miljø (hvor kører den virtuelle maskine?)

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Der findes også en tilsvarende enumtype med miljøflag. Den afgør, hvad scriptet *må* abonnere på, uanset hvad det faktisk abonnerer på.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

I det aktuelle build af spillet er alle `CVRLuaContextPolicy` sat til `allowOnClient: true, allowOnServer: false`, så scripts kun kører på klienten. Serveraksen gør det muligt senere at tilføje Lua-logik til serveren uden at skulle udgive wrapperne igen.

### Objekt (hvilken slags indhold ligger scriptet i?)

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

Objektkonteksten sættes én gang. Det sker, når `LuaScriptFactory.ForLuaBehaviour` undersøger indholdets rodobjekt som led i oprettelsen af `CVRLuaContext`.

| Indholdets rodobjekt | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Verdensscenen | `WORLD` |

Spilmotoren sætter kun `EVENT_WHITELIST` under kald, der følger en reserveret hændelsessti. Almindelige wrappermetoder bruger masken `ALL_BUT_EVENTS`, som udelukker den værdi.

### Ejer (styrer den lokale spiller indholdet?)

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Indhold | Ejerværdi |
| --- | --- |
| Avatar | `LOCAL` præcis når den lokale spiller bærer avataren. Svarer til den globale værdi `IsWornByMe`. |
| Prop | `LOCAL` præcis når den lokale spiller spawnede proppen. Svarer til `IsSpawnedByMe`. |
| Verden | I praksis altid `LOCAL`, fordi den lokale spiller alene styrer verdensscripts. |

### Adgangsområde (hvilket objekt tilgår kaldet?)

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

Wrapperen får sit adgangsområde, når værten overfører et objekt til Lua. Lua-wrapperne implementerer `IScriptedWrapper`, som indeholder `ScopeContext`.

| Adgangsområde | Betydning |
| --- | --- |
| `SELF` | Det indpakkede `GameObject` eller den indpakkede `Component` ligger under scriptets rodtransform. Det er det normale tilfælde. Både `gameObject`, `transform`, alt det, du tilgår via `BoundObjects`, og alt det, wrapperen opretter for scriptet, starter med `SELF`. |
| `EXTERNAL_CONTENT` | Referencen i wrapperen kommer udefra. Det kan f.eks. være en anden spillers `Avatar`, en prop, du fandt via `SpawnableAPI.AllSpawnables`, eller en transform fra andet indhold, som du har fået via et API til verdener. |
| `INTERNAL` | Reserveret til spilmotorens interne wrappere, som scriptet slet ikke bør tilgå. |
| `NONE` | Objektet er del af et prefab-asset og ligger uden for scenen. Kun verdensscripts kan binde prefabs. |
| `NOT_AVAILABLE` | Særværdi for wrappere til singleton-API'er (`PlayerAPI`, `InstancesAPI` og lignende), hvor et adgangsområde ikke giver mening. Når wrapperen har værdien `NOT_AVAILABLE`, *springes* kontrollen af adgangsområdet *over*, som koden nedenfor viser. |

## Adgangskontrollen i `CheckIfCanAccess`

Hver genereret wrapper kalder en af tre hjælpefunktioner fra sin basisklasse.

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

De to andre metoder, `CheckIfCanAccessProperty` og `CheckIfCanAccessConstructor`, virker på samme måde. Metoden til egenskaber har desuden flaget `isSet`, så fejlmeddelelsen kan angive `get` eller `set`.

Kontrollen af adgangsområdet springes over, når `ScopeContext` er `NOT_AVAILABLE`. Derfor kan du kalde medlemmer på wrappere til singleton-API'er som `PlayerAPI` og `InstancesAPI` uanset adgangsområde.

## Kontekst og politik

Hver virtuel maskines tilstand ligger i `CVRLuaContext`.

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

`Policy` hentes fra `CVRLuaContextPolicy.AVATAR`, `...PROP` eller `...WORLD`.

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

I det aktuelle build er de tre politikker ens og tillader kun kørsel på klienten. Opslaget fra enumværdi til politik ligger i `CVRLuaContextTypeExtensions`.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

`EVENT_WHITELIST` ville udløse en undtagelse i switch-udtrykket, fordi politikken kun gælder for de tre indholdstyper.

## Gennemgang af eksempler

Alle eksemplerne er fra spillets wrapper til `Camera` (`_LUAINSTANCE_ScriptedCamera`).

### Læs en egenskab med `Camera.allowHDR` (get)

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

Kaldet er tilladt fra alle virtuelle maskiner, for alle ejere og for alle indholdstyper, undtagen under et tilbagekald via tilladelseslisten for hændelser. Standardværdien for adgangsområdet er `ANY`, så du kan læse `allowHDR` på et kamera i eksternt indhold, som du lige har fundet i scenehierarkiet.

### Skriv til en egenskab med `Camera.allowHDR` (set)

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

De første tre akser bruger samme værdier som ved læsning. Nu skal adgangsområdet være `SELF`. Du kan læse HDR-flaget på alle kameraer, men du kan kun ændre det på kameraer i dit eget indhold.

Du kan læse fra alle adgangsområder og kun skrive til `SELF`. Det mønster går igen i hele modulet `UnityEngine`.

### Hent et RenderTexture-håndtag med `Camera.activeTexture`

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

Nogle egenskaber kontrollerer også adgangsområdet ved læsning. Når du læser `activeTexture`, får du et håndtag til den aktive tekstur. Derfor kræver wrapperen `SELF`. Den nye `_LUAINSTANCE_ScriptedRenderTexture` arver sit adgangsområde fra `Context`.

## Sådan begrænser konteksten scriptet

| Scriptet sidder på | `objContext` | Typisk `ownerContext` | Bemærkninger |
| --- | --- | --- | --- |
| Den avatar, du har på | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` henviser til dig. Wrappere til visemer og avancerede avatarindstillinger tillader kun skrivning i `SELF`. |
| En anden spillers avatar | `AVATAR` | `OTHER` | `IsWornByMe == false`. Kald, som forsøger at ændre din egen spiller via API'et (`SetFlight` og lignende), afvises af ejerkontrollen. |
| En prop, du har spawnet | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Du kan ændre proppens egne transformer og materialer (adgangsområdet `SELF`). Andre spilleres props kan du ikke flytte på. |
| En prop, en anden har spawnet | `PROP` | `OTHER` | Du kan læse proppens scripttilstand. Forsøg på at ændre den afvises af ejerkontrollen. |
| En verdens rodobjekt | `WORLD` | `LOCAL` | Altid `LOCAL` for den lokale spiller. Giver den bredeste adgang af de fem tilfælde. |

Værten udfylder `CVRLuaContext` med alle disse værdier, når den opretter den virtuelle maskine. Værdierne ligger fast, så længe maskinen kører. Når du skifter avatar, starter hele den virtuelle maskine forfra.

## Når et kald bliver afvist

`ScriptRuntimeException` er en almindelig MoonSharp-undtagelse. C#-wrapperen udløser den, og Lua modtager den som en kørselsfejl. ChilloutVR-scripts har ikke adgang til fejlhåndteringsfunktionerne (`pcall`, `xpcall`, `error`), så du kan ikke opfange undtagelsen. Kontrollér konteksten inden kaldet med `IsWornByMe`, `IsSpawnedByMe` eller `RunningIn*`. Fejlen logges sammen med scriptets stakspor.

I fejlmeddelelsen kan du se, hvilken akse kaldet blev afvist på.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Lige inden undtagelsen kører `Debug.Log(Context)`, så du også kan se alle kontekstværdierne i spillets log.

## Tommelfingerregler

Disse mønstre dækker ca. 95 % af de tilgængelige bindinger. Den enkelte wrapper kan have strengere regler.

| Kaldstype | Typisk miljø × objekt × ejer × adgangsområde |
| --- | --- |
| Læsning af en egenskab på en værdi fra Unity (f.eks. `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` giver læseadgang til hele scenen. |
| Skrivning til en egenskab på en værdi fra Unity (f.eks. `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` giver kun skriveadgang til eget indhold. |
| Instansmetode, der ændrer tilstand (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statiske hjælpefunktioner (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`. Der er ingen `this` at kontrollere adgangsområdet for. |
| Konstruktører kun til verdener (f.eks. `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` tillader kun kald fra verdensscripts. |
| Singleton-API'er (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Adgangsområdet er `NOT_AVAILABLE`, så kontrollen af adgangsområdet springes helt over. De fleste af deres medlemmer er kun tilgængelige i `CLIENT`. |

Princippet er det samme som i WASM-sandkassen. Du kan læse fra hele scenen, f.eks. lave et raycast mod verden fra en avatar, slå en anden spillers position op eller gennemgå alle spawnables. Du kan kun skrive til dit eget indhold.

Når et kald til en wrapper udløser `ScriptRuntimeException`, kan du slå den akse op, der er nævnt i fejlmeddelelsen.

| Akse i fejlmeddelelsen | Betydning og løsning |
| --- | --- |
| `environment context` | Kaldet er ikke tilladt i `CLIENT` eller `SERVER` i den aktuelle kontekst. Serverkonteksten får først betydning, hvis der udgives et kørselsmiljø til serveren. |
| `object context` | API'et er forbeholdt verdener, avatarer eller props. Flyt logikken til et script i den rigtige indholdstype. |
| `owner context` | Du ejer ikke indholdet. Kontrollér ejerskabet før kaldet med f.eks. `if IsWornByMe then ...` eller `if IsSpawnedByMe then ...`. |
| `scope context` | Du forsøgte at tilgå noget uden for dit eget indhold. Brug en reference inden for dit eget rodobjekt (via `BoundObjects`, en underordnet transform eller CCK-editoren), eller brug et skrivebeskyttet API. |

## Kilde

Modellen er defineret i spillets `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` og enumtyperne `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` og `CVRLuaScopeContext`. Selve kontrollen ligger i `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Se også

[Bindingskataloget](./bindings) viser alle typer med wrappere, opdelt efter modul. Under [Sikkerhed](../security) finder du generelle råd til dig, der skriver scripts. WASM-kørselsmiljøet bruger en udgave af samme model med tre akser, hvor miljøaksen er udeladt. Den er beskrevet under [Tilladelser](/wasm/permissions) for WASM.
