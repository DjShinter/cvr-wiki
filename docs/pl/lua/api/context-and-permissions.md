---
title: "Kontekst i uprawnienia"
description: "BaseScriptedWrapper sprawdza dostęp w czterech wymiarach (środowisko × obiekt × właściciel × zakres) przy odczycie i zapisie każdej właściwości oraz przy każdym wywołaniu metody."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Każda wygenerowana metoda obiektu opakowującego dla Lua wywołuje `CheckIfCanAccess{Property,Method,Constructor}`, zanim odwoła się do udostępnianego obiektu. W każdym z czterech wymiarów sprawdzanie polega na wykonaniu bitowej operacji AND na masce wymaganej przez wywołanie i bieżącej wartości kontekstu `CVRLuaContext`.

Środowisko określa, czy maszyna wirtualna działa po stronie klienta, czy serwera. Kontekst obiektu wskazuje, czy skrypt działa na avatarze, na propie, w świecie lub w ramach listy dozwolonych zdarzeń, a kontekst właściciela określa, czy lokalny gracz korzysta z avatara lub przywołał propa. Zakres wskazuje pochodzenie udostępnianego obiektu, który może należeć do hierarchii skryptu, zawartości zewnętrznej lub wewnętrznych struktur silnika. Wystarczy, że w jednym z tych wymiarów wynik operacji wyniesie zero, a obiekt opakowujący zgłosi `ScriptRuntimeException` i wskaże w komunikacie wymiar, w którym odmówiono dostępu.

## Cztery wymiary dostępu [#the-four-axes]

Każdy z czterech wymiarów reprezentuje typ wyliczeniowy z atrybutem `[Flags]`, dzięki czemu jedno sprawdzenie może dopuścić kilka wartości naraz.

### Środowisko wykonania maszyny wirtualnej [#environment-where-is-the-vm-running]

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Z tym typem wyliczeniowym związany jest osobny typ z flagami środowiska. Flagi te określają, które zdarzenia skrypt *może* subskrybować, niezależnie od jego bieżącego działania.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

W bieżącym buildzie gry każda reguła `CVRLuaContextPolicy` ma ustawienia `allowOnClient: true, allowOnServer: false`, więc skrypty działają wyłącznie po stronie klienta. Wymiar środowiska pozwala w przyszłości dodać logikę Lua wykonywaną tylko po stronie serwera bez ponownego wydawania obiektów opakowujących.

### Obiekt i typ zawartości skryptu [#object-what-kind-of-content-hosts-the-script]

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

`LuaScriptFactory.ForLuaBehaviour` ustala kontekst obiektu raz, na podstawie obiektu głównego zawartości, podczas tworzenia `CVRLuaContext`.

| Obiekt główny zawartości | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Scena świata | `WORLD` |

Silnik ustawia `EVENT_WHITELIST` wyłącznie na czas wywołania za pośrednictwem zarezerwowanego mechanizmu zdarzeń, a zwykłe metody obiektów opakowujących korzystają z maski `ALL_BUT_EVENTS`, która wyklucza ten kontekst.

### Właściciel i kontrola nad zawartością [#owner-does-the-local-user-control-the-content]

```csharp
[Flags]
public enum CVRLuaOwnerContext {
    NONE  = 0,
    LOCAL = 1,
    OTHER = 2,
    ANY   = 3,
}
```

| Zawartość | Wartość kontekstu właściciela |
| --- | --- |
| Avatar | `LOCAL` wtedy i tylko wtedy, gdy lokalny gracz korzysta z avatara, zgodnie z globalną flagą `IsWornByMe`. |
| Prop | `LOCAL` wtedy i tylko wtedy, gdy lokalny gracz przywołał propa, zgodnie z flagą `IsSpawnedByMe`. |
| Świat | W praktyce zawsze `LOCAL`, ponieważ tylko lokalny gracz decyduje o działaniu skryptów świata. |

### Zakres dostępu do obiektu [#scope-what-object-is-the-call-touching]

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

Środowisko uruchomieniowe przypisuje zakres obiektowi opakowującemu, gdy przekazuje obiekt do Lua. Obiekty opakowujące dla Lua implementują interfejs `IScriptedWrapper`, który udostępnia wartość `ScopeContext`.

| Zakres | Znaczenie |
| --- | --- |
| `SELF` | Opakowany `GameObject` lub `Component` jest obiektem podrzędnym względem głównego komponentu Transform skryptu. To najczęstszy przypadek, ponieważ zakres `gameObject`, `transform`, obiektów dostępnych przez `BoundObjects` oraz obiektów tworzonych przez obiekt opakowujący na potrzeby skryptu początkowo zawsze wynosi `SELF`. |
| `EXTERNAL_CONTENT` | Odwołanie dotyczy obiektu spoza hierarchii skryptu, np. obiektu `Avatar` innego gracza, cudzego propa znalezionego przez `SpawnableAPI.AllSpawnables` lub komponentu Transform spoza tej hierarchii, który zwraca pomocnicza funkcja API świata. |
| `INTERNAL` | Zakres zastrzeżony dla obiektów opakowujących używanych wewnętrznie przez silnik. Skrypty nie powinny w ogóle się do nich odwoływać. |
| `NONE` | Obiekt jest częścią prefabu jako zasobu projektu i znajduje się poza sceną. Prefaby mogą wiązać wyłącznie skrypty świata. |
| `NOT_AVAILABLE` | Wartość specjalna dla obiektów opakowujących API w postaci singletonów (`PlayerAPI`, `InstancesAPI` i podobnych), dla których zakres nie ma zastosowania. Gdy obiekt opakowujący ma wartość `NOT_AVAILABLE`, metoda *pomija* sprawdzanie zakresu, jak pokazuje kod poniżej. |

## Sprawdzanie dostępu w `CheckIfCanAccess` [#the-checkifcanaccess-gate]

Każdy wygenerowany obiekt opakowujący korzysta z jednej z trzech metod pomocniczych zdefiniowanych w klasie bazowej.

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

Tak samo działają `CheckIfCanAccessProperty` i `CheckIfCanAccessConstructor`, z tym że metoda sprawdzająca dostęp do właściwości przyjmuje dodatkową flagę `isSet`, dzięki której komunikat o błędzie rozróżnia `get` i `set`.

Gdy `ScopeContext` ma wartość `NOT_AVAILABLE`, metoda pomija sprawdzanie zakresu, dzięki czemu wywołania API w postaci singletonów, takich jak `PlayerAPI` czy `InstancesAPI`, działają niezależnie od zakresu.

## Kontekst i reguły dostępu [#context--policy]

`CVRLuaContext` przechowuje stan konkretnej maszyny wirtualnej.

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

`Policy` wskazuje regułę przypisaną do kontekstu obiektu (`CVRLuaContextPolicy.AVATAR`, `...PROP` lub `...WORLD`).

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

W bieżącym buildzie wszystkie trzy reguły działają tak samo i dopuszczają wykonywanie skryptów wyłącznie po stronie klienta. `CVRLuaContextTypeExtensions` przypisuje regułę do każdej obsługiwanej wartości typu wyliczeniowego.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Dla kontekstu `EVENT_WHITELIST` to wyrażenie zgłosiłoby wyjątek, ponieważ reguły dostępu mają zastosowanie wyłącznie do trzech typów zawartości.

## Przykłady [#worked-examples]

Wszystkie przykłady pochodzą z używanego w grze obiektu opakowującego komponent `Camera` (`_LUAINSTANCE_ScriptedCamera`).

### Odczyt właściwości `Camera.allowHDR` (get) [#read-a-property-cameraallowhdr-get]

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

Odczyt działa w każdej maszynie wirtualnej, niezależnie od właściciela i rodzaju zawartości, z wyjątkiem wywołań w ramach listy dozwolonych zdarzeń. Ponieważ domyślny zakres to `ANY`, skrypt może odczytać `allowHDR` nawet z kamery należącej do zawartości zewnętrznej, znalezionej w hierarchii sceny.

### Zapis właściwości `Camera.allowHDR` (set) [#write-a-property-cameraallowhdr-set]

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

Pierwsze trzy wymiary mają te same wartości co przy odczycie, a wymagany zakres to `SELF`. Skrypt może odczytać ustawienie HDR dowolnej kamery, a *zmienić* je tylko w kamerze z hierarchii zawartości, do której należy.

Schemat, w którym odczyt jest możliwy w dowolnym zakresie, a zapis wyłącznie w `SELF`, obowiązuje w całym module `UnityEngine`.

### Odczyt uchwytu do tekstury typu RenderTexture przez `Camera.activeTexture` [#read-a-rendertexture-handle-cameraactivetexture]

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

Sprawdzanie zakresu dotyczy również odczytu niektórych właściwości. Ponieważ `activeTexture` zwraca uchwyt do obiektu używanego w grze, obiekt opakowujący dopuszcza odczyt tylko w zakresie `SELF`. Nowo utworzony `_LUAINSTANCE_ScriptedRenderTexture` dziedziczy zakres z `Context`.

## Ograniczenia skryptu w poszczególnych kontekstach [#how-a-script-is-narrowed-in-each-context]

| Miejsce działania skryptu | `objContext` | Typowy `ownerContext` | Uwagi |
| --- | --- | --- | --- |
| Avatar lokalnego gracza | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` wskazuje lokalnego gracza, a obiekty opakowujące wizemy i ustawienia Advanced Avatar Settings (AAS) dopuszczają zapis tylko w zakresie `SELF`. |
| Avatar innego gracza | `AVATAR` | `OTHER` | `IsWornByMe == false`. Sprawdzanie kontekstu właściciela blokuje zmiany stanu lokalnego gracza przez API gracza (`SetFlight` i podobne metody). |
| Prop przywołany przez lokalnego gracza | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Skrypt może zmieniać transformacje i materiały propa, do którego należy (zakres `SELF`), a przesuwanie propa innego gracza jest niedozwolone. |
| Prop przywołany przez innego gracza | `PROP` | `OTHER` | Odczyt jest możliwy, a sprawdzanie kontekstu właściciela blokuje zapis stanu propa obsługiwanego przez skrypt. |
| Obiekt główny świata | `WORLD` | `LOCAL` | Kontekst właściciela ma dla lokalnego gracza zawsze wartość `LOCAL`. Skrypt świata ma najszerszy dostęp spośród pięciu przypadków. |

Środowisko uruchomieniowe ustala te wartości w `CVRLuaContext` podczas tworzenia maszyny wirtualnej i później ich nie zmienia. Przy zmianie avatara uruchamia od nowa całą maszynę wirtualną.

## Dlaczego wywołanie kończy się błędem dostępu? [#failure-mode]

Obiekt opakowujący w C# zgłasza `ScriptRuntimeException`, zwykły wyjątek MoonSharp, który trafia do Lua jako błąd wykonania. Skrypt CVR nie może go przechwycić, ponieważ środowisko nie udostępnia funkcji obsługi błędów (`pcall`, `xpcall`, `error`). Przed wywołaniem sprawdź kontekst za pomocą `IsWornByMe`, `IsSpawnedByMe` lub `RunningIn*`. Gra zapisuje błąd w logu razem ze śladem stosu skryptu.

W poniższych przykładach komunikat podaje nazwę wymiaru, w którym sprawdzanie dostępu zakończyło się odmową.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Bezpośrednio przed zgłoszeniem wyjątku gra wywołuje `Debug.Log(Context)`, dzięki czemu log gry zawiera pełny zestaw wartości kontekstu.

## Typowe reguły dostępu [#rules-of-thumb]

Poniższe schematy dotyczą około 95% powiązań API, przy czym poszczególne obiekty opakowujące mogą stosować surowsze reguły.

| Rodzaj wywołania | Typowe maski (środowisko × obiekt × właściciel × zakres) |
| --- | --- |
| Odczyt właściwości wartości po stronie Unity (np. `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` pozwala odczytywać dane dowolnego obiektu na scenie. |
| Zapis właściwości wartości po stronie Unity (np. `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` pozwala zmieniać wyłącznie zawartość, do której należy skrypt. |
| Metoda instancji, która zmienia stan (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statyczne metody pomocnicze (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`, ponieważ brak obiektu `this`, którego zakres można sprawdzić. |
| Konstruktory dostępne tylko w światach (np. `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` dopuszcza wywołanie wyłącznie ze skryptu świata. |
| API w postaci singletonów (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Wartość `NOT_AVAILABLE` oznacza, że gra w ogóle nie sprawdza zakresu. Większość składowych jest dostępna wyłącznie w środowisku `CLIENT`. |

Obowiązuje ta sama zasada co w środowisku izolowanym WASM. Skrypt może odczytywać dane z całej sceny, np. rzutować promień z avatara w świat, sprawdzać pozycję innego gracza lub pobierać listę propów. Modyfikacje ograniczają się do zawartości, do której należy skrypt.

Jeśli wywołanie obiektu opakowującego zakończy się wyjątkiem `ScriptRuntimeException`, odczytaj z komunikatu nazwę wymiaru i odszukaj ją w tabeli.

| Wymiar podany w komunikacie | Znaczenie i rozwiązanie |
| --- | --- |
| `environment context` | Wywołanie jest niedozwolone w bieżącym środowisku, `CLIENT` lub `SERVER`. To ograniczenie będzie miało znaczenie tylko wtedy, gdy ukaże się środowisko uruchomieniowe po stronie serwera. |
| `object context` | API działa wyłącznie w jednym typie zawartości, czyli w świecie, na avatarze albo na propie. Przenieś kod do skryptu działającego w wymaganym typie zawartości. |
| `owner context` | Lokalny gracz nie jest właścicielem zawartości. Uzależnij wywołanie od sprawdzenia właściciela, np. przez `if IsWornByMe then ...` lub `if IsSpawnedByMe then ...`. |
| `scope context` | Wywołanie dotyczy obiektu spoza hierarchii zawartości, do której należy skrypt. Użyj odwołania do obiektu w tej hierarchii za pośrednictwem `BoundObjects`, komponentu Transform obiektu podrzędnego lub edytora CCK. Można też skorzystać z API tylko do odczytu. |

## Źródło [#source]

Model uprawnień wynika z definicji `CVRLuaContext`, `CVRLuaContextPolicy` i `CVRLuaContextTypeExtensions` oraz typów wyliczeniowych `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` i `CVRLuaScopeContext`. Dostęp sprawdza `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Powiązane strony [#related]

[Katalog powiązań](./bindings) grupuje według modułów wszystkie typy udostępniane przez warstwę opakowującą, a strona [Bezpieczeństwo](../security) zawiera ogólne wskazówki dla twórców. Środowisko uruchomieniowe WASM korzysta z tego samego modelu w wersji trójwymiarowej, która pomija wymiar środowiska. Opis tej wersji znajduje się na stronie [Uprawnienia](/wasm/permissions) dla WASM.
