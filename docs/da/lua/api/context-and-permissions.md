---
title: "Kontekst og tilladelser"
description: "BaseScriptedWrapper kontrollerer miljø, objekt, ejer og adgangsområde, hver gang et script læser eller ændrer en egenskab eller kalder en metode."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Hver genereret Lua-wrappermetode kalder `CheckIfCanAccess{Property,Method,Constructor}`, før den tilgår objektet bag wrapperen. Kontrollen omfatter fire akser og sammenholder på hver akse kaldets adgangsmaske med den aktuelle værdi i `CVRLuaContext` ved hjælp af en bitvis AND-operation.

Miljøet angiver, om den virtuelle maskine kører på klienten eller serveren, mens objektkonteksten skelner mellem scripts på avatarer og props, scripts i verdener og kald via tilladelseslisten for hændelser. Ejerkonteksten afhænger af, om den lokale spiller bruger avataren eller har spawnet proppen. Adgangsområdet afhænger af, om objektet bag wrapperen hører til scriptets eget indhold, eksternt indhold eller spilmotorens interne objekter. Giver kontrollen nul på en af akserne, kaster wrapperen en `ScriptRuntimeException` med en fejlmeddelelse, der angiver, hvilken af de fire akser kaldet blev afvist på.

## De fire akser [#the-four-axes]

Hver akse er en enumtype med `[Flags]`, så den samme kontrol kan tillade flere værdier på en akse.

### Miljø for den virtuelle maskine [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

En særskilt enumtype med miljøflag angiver, hvad scriptet *må* abonnere på, uafhængigt af dets aktuelle abonnementer.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

I det aktuelle klientbuild har alle regelsæt af typen `CVRLuaContextPolicy` indstillingen `allowOnClient: true, allowOnServer: false`, så scripts kun kører på klienten. Miljøaksen har også en værdi for serveren, så Lua-logik, der kun kører på serveren, senere kan tilføjes uden en ny udgivelse af wrapperne.

### Objektkontekst og indholdstype [#object-what-kind-of-content-hosts-the-script]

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

`LuaScriptFactory.ForLuaBehaviour` fastlægger objektkonteksten én gang ved at undersøge indholdets rodobjekt, når den opretter `CVRLuaContext`.

| Indholdets rodobjekt | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Verdensscenen | `WORLD` |

Spilmotoren bruger kun `EVENT_WHITELIST` ved kald gennem en reserveret sti til håndtering af hændelser. De almindelige wrappermetoder bruger masken `ALL_BUT_EVENTS`, som udelukker værdien.

### Ejerkontekst og lokal styring [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Indhold | Værdi for ejerkonteksten |
| --- | --- |
| Avatar | Værdien er `LOCAL`, præcis når den lokale spiller bruger avataren. Det er samme kriterium som for den globale værdi `IsWornByMe`. |
| Prop | Værdien er `LOCAL`, præcis når det var den lokale spiller, der spawnede proppen. Det er samme kriterium som for `IsSpawnedByMe`. |
| Verden | I praksis altid `LOCAL`, da kun den lokale spiller afgør, hvad verdensscripts må gøre. |

### Wrapperens adgangsområde [#scope-what-object-is-the-call-touching]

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

Når værten overfører et objekt til Lua, tildeler den wrapperen et adgangsområde. Lua-wrapperne implementerer `IScriptedWrapper`, hvor `ScopeContext` angiver adgangsområdet.

| Adgangsområde | Betydning |
| --- | --- |
| `SELF` | Det `GameObject` eller den `Component`, som wrapperen henviser til, ligger under Transform på scriptets rodobjekt. Det er det almindelige tilfælde, hvor både `gameObject`, `transform`, alt, hvad scriptet får adgang til via `BoundObjects`, og alt, hvad wrapperen opretter for scriptet, får værdien `SELF` fra start. |
| `EXTERNAL_CONTENT` | Wrapperen henviser til noget uden for scriptets rodobjekt, f.eks. en anden spillers `Avatar`, en anden prop fundet via `SpawnableAPI.AllSpawnables` eller en transform fra andet indhold, som en hjælpefunktion i et API til verdener returnerer. |
| `INTERNAL` | Forbeholdt spilmotorens interne wrappere, som scriptet slet ikke må tilgå. |
| `NONE` | Objektet tilhører selve prefabassetet og er dermed ikke et objekt i scenen. Kun verdensscripts kan binde prefabs. |
| `NOT_AVAILABLE` | Særværdi for wrappere til singleton-API'er (`PlayerAPI`, `InstancesAPI` og lignende), hvor et adgangsområde ikke er relevant. Som koden nedenfor viser, springer kontrollen adgangsområdet over, når wrapperen har værdien `NOT_AVAILABLE`. |

## Adgangskontrollen i `CheckIfCanAccess` [#the-checkifcanaccess-gate]

Hver genereret wrapper bruger en af de tre hjælpemetoder i sin basisklasse til at kontrollere adgangen.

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

De to andre metoder, `CheckIfCanAccessProperty` og `CheckIfCanAccessConstructor`, udfører samme kontrol. Den eneste forskel er, at metoden for egenskaber også tager flaget `isSet`, så fejlmeddelelsen kan angive `get` eller `set`.

Når `ScopeContext` er `NOT_AVAILABLE`, springer metoden kontrollen af adgangsområdet over. Det gør wrappere til singleton-API'er som `PlayerAPI` og `InstancesAPI` tilgængelige uanset adgangsområde.

## Kontekst og regler for kørsel [#context--policy]

`CVRLuaContext` gemmer tilstanden for den enkelte virtuelle maskine.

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

`Policy` angiver regelsættet for indholdstypen og kan være `CVRLuaContextPolicy.AVATAR`, `...PROP` eller `...WORLD`.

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

I det aktuelle build er de tre regelsæt ens og tillader kun kørsel på klienten. `CVRLuaContextTypeExtensions` finder det regelsæt, der svarer til enumværdien.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Et opslag med `EVENT_WHITELIST` ville udløse en undtagelse i switch-udtrykket, fordi der kun findes regelsæt for de tre indholdstyper.

## Eksempler på adgangskontrol [#worked-examples]

Eksemplerne viser, hvordan spillets wrapper til `Camera` (`_LUAINSTANCE_ScriptedCamera`) kontrollerer adgangen.

### Læsning af egenskaben `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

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

Kaldet er tilladt fra alle virtuelle maskiner uanset ejer og indholdstype, med undtagelse af callbacks via tilladelseslisten for hændelser. Adgangsområdet er som standard `ANY`, så scriptet også kan læse `allowHDR` på et kamera i eksternt indhold, som det har fundet i scenehierarkiet.

### Skrivning til egenskaben `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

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

De første tre akser bruger samme værdier som ved læsning, mens adgangsområdet skal være `SELF`. Det betyder, at scriptet kan læse HDR-flaget på alle kameraer, men kun ændre det på kameraer under sit eget rodobjekt.

Mønstret med læsning fra alle adgangsområder og skrivning begrænset til `SELF` går igen i hele modulet `UnityEngine`.

### Reference til en rendertekstur via `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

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

Nogle læsemetoder kontrollerer også adgangsområdet. Læsning af `activeTexture` giver scriptet en reference til selve den aktive rendertekstur, og wrapperen kræver derfor `SELF`. Den nye `_LUAINSTANCE_ScriptedRenderTexture` arver sit adgangsområde fra `Context`.

## Scriptets adgang i hver kontekst [#how-a-script-is-narrowed-in-each-context]

| Scriptet sidder på | `objContext` | Typisk `ownerContext` | Bemærkninger |
| --- | --- | --- | --- |
| Den lokale spillers avatar | `AVATAR` | `LOCAL` | Her gælder `IsWornByMe == true`, og `PlayerAPI.LocalPlayer` henviser til den lokale spiller. Wrappere til visemer og Advanced Avatar Settings tillader kun ændringer i `SELF`. |
| En anden spillers avatar | `AVATAR` | `OTHER` | Her gælder `IsWornByMe == false`, og ejerkontrollen afviser kald, der forsøger at ændre den lokale spiller via API'et (`SetFlight` og lignende). |
| En prop, som den lokale spiller har spawnet | `PROP` | `LOCAL` | Her gælder `IsSpawnedByMe == true`, så scriptet kan ændre proppens egne transformer og materialer (adgangsområdet `SELF`). Scriptet kan ikke flytte en anden spillers prop. |
| En prop, som en anden spiller har spawnet | `PROP` | `OTHER` | Scriptet kan læse proppens scripttilstand, men ejerkontrollen afviser forsøg på at ændre den. |
| Rodobjektet for en verden | `WORLD` | `LOCAL` | Ejerkonteksten er altid `LOCAL` for den lokale spiller, og scriptet har den bredeste adgang af de fem tilfælde. |

Værten udfylder `CVRLuaContext` med alle disse værdier, når den opretter den virtuelle maskine, og værdierne ligger fast, så længe maskinen kører. Ved et avatarskift genstarter hele den virtuelle maskine.

## Adgangsfejl [#failure-mode]

`ScriptRuntimeException` er en almindelig MoonSharp-undtagelse, som C#-wrapperen kaster, og som Lua modtager som en kørselsfejl. Lua-scripts i ChilloutVR kan ikke fange undtagelsen, fordi de ikke har adgang til fejlhåndteringsfunktionerne (`pcall`, `xpcall`, `error`). Kontrollér derfor konteksten før kaldet med `IsWornByMe`, `IsSpawnedByMe` eller `RunningIn*`. Spillet skriver fejlen og scriptets stakspor til loggen.

Fejlmeddelelsen angiver den akse, hvor kontrollen afviste kaldet. Her er et eksempel.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Lige før wrapperen kaster undtagelsen, kalder den `Debug.Log(Context)`, så spillets log også indeholder hele sættet af kontekstværdier.

## Tommelfingerregler [#rules-of-thumb]

Mønstrene dækker ca. 95 % af de tilgængelige bindinger, selv om enkelte wrappere kan stille strengere krav.

| Kaldstype | Typisk miljø × objekt × ejer × adgangsområde |
| --- | --- |
| Læsemetode for en egenskab på en Unity-værdi (f.eks. `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` giver scriptet læseadgang til hele scenen. |
| Skrivemetode for en egenskab på en Unity-værdi (f.eks. `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` begrænser scriptets skriveadgang til dets eget indhold. |
| Instansmetode, der ændrer tilstanden (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statiske hjælpefunktioner (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`, fordi der ikke er noget `this`, hvis adgangsområde skal kontrolleres. |
| Konstruktører forbeholdt verdener (f.eks. `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` betyder, at kun verdensscripts kan foretage kaldet. |
| Singleton-API'er (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Adgangsområdet er `NOT_AVAILABLE`, så kontrollen springer det helt over. De fleste medlemmer kræver `CLIENT`. |

Som i WASM-sandboxen kan scriptet frit læse fra hele scenen, mens dets skriveadgang er begrænset til eget indhold. Et script kan f.eks. foretage et raycast mod verdenen fra en avatar, slå en anden spillers position op eller gennemgå de objekter, der kan spawnes.

Hvis et kald til en wrapper udløser `ScriptRuntimeException`, så brug aksen fra fejlmeddelelsen til at finde årsagen og løsningen i tabellen.

| Akse i fejlmeddelelsen | Betydning og løsning |
| --- | --- |
| `environment context` | Kaldet er afvist i det aktuelle miljø, `CLIENT` eller `SERVER`. Skellet får først betydning, hvis der udgives et kørselsmiljø til serveren. |
| `object context` | API'et er forbeholdt verdener, avatarer eller props. Flyt logikken til et script i den indholdstype, som API'et tillader. |
| `owner context` | Den lokale spiller ejer ikke indholdet. Gør kaldet betinget af ejerskab med f.eks. `if IsWornByMe then ...` eller `if IsSpawnedByMe then ...`. |
| `scope context` | Scriptet forsøger at tilgå noget uden for sit eget rodobjekt. Sørg for, at referencen ligger under scriptets rodobjekt (via `BoundObjects`, en underordnet transform eller CCK-editoren), eller brug et skrivebeskyttet API. |

## Kilde [#source]

Spillet definerer modellen i `CVRLuaContext`, `CVRLuaContextPolicy`, `CVRLuaContextTypeExtensions` og enumtyperne `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` og `CVRLuaScopeContext`. `BaseScriptedWrapper` udfører selve kontrollen (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Relaterede sider [#related]

[Bindingskataloget](./bindings) viser alle typer med wrappere fordelt på moduler, mens [Sikkerhed](../security) gennemgår de overordnede hensyn ved scriptudvikling. WASM-kørselsmiljøet bruger en udgave af samme model, hvor miljøaksen er udeladt. Den udgave er beskrevet under [Tilladelser](/wasm/permissions) for WASM.
