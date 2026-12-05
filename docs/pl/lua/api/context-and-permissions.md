---
title: "Kontekst i uprawnienia"
description: "BaseScriptedWrapper sprawdza cztery wymiary dostępu (środowisko × obiekt × właściciel × zakres) przy każdym odczycie lub zapisie właściwości i wywołaniu metody."
tags: [lua, permissions, security]
source: "ABI.Scripting.CVRSTL.Common.BaseScriptedWrapper (Assembly-CSharp.dll)"
sourceHash: "b6ec2b0481d4"
---

Każda wygenerowana metoda obiektu opakowującego w Lua wywołuje `CheckIfCanAccess{Property,Method,Constructor}` przed uzyskaniem dostępu do opakowanego obiektu. Przy sprawdzaniu dostępu gra wykonuje bitową operację AND na wymaganej masce wywołania i bieżącej wartości `CVRLuaContext` w każdym z czterech wymiarów. Środowisko określa, czy maszyna wirtualna działa na kliencie, czy na serwerze. Obiekt określa, czy skrypt działa na awatarze, na rekwizycie, w świecie lub w ramach listy dozwolonych zdarzeń. Właściciel określa, czy lokalny gracz używa awatara lub przywołał rekwizyt. Zakres określa, czy opakowany obiekt należy do zawartości skryptu, do zewnętrznej zawartości czy do wewnętrznych obiektów silnika. Jeśli w którymś wymiarze wynik operacji wyniesie zero, obiekt opakowujący zgłasza wyjątek `ScriptRuntimeException`. Komunikat wskazuje wymiar, w którym sprawdzanie dostępu się nie powiodło.

## Cztery wymiary dostępu

Wszystkie cztery wymiary to typy wyliczeniowe z atrybutem `[Flags]`, więc jedno sprawdzenie może dopuszczać kilka wartości naraz.

### Środowisko, czyli gdzie działa maszyna wirtualna?

```csharp
[Flags]
public enum CVRLuaEnvironmentContext {
    NONE   = 0,
    CLIENT = 1,
    SERVER = 2,
    ANY    = 3,
}
```

Z tym typem wyliczeniowym powiązany jest drugi, zawierający flagi środowiska. Określa, na jakie zdarzenia skrypt *może* się zapisać niezależnie od tego, co robi w danej chwili.

```csharp
[Flags]
public enum CVRLuaEnvironmentFlags {
    NONE      = 0,
    ON_CLIENT = 1,
    ON_SERVER = 2,
}
```

W bieżącej kompilacji gry każdy `CVRLuaContextPolicy` ma ustawienia `allowOnClient: true, allowOnServer: false`, więc skrypty działają tylko na kliencie. Wymiar środowiska pozwala w przyszłości dodać logikę Lua działającą tylko na serwerze bez ponownego wydawania obiektów opakowujących.

### Obiekt, czyli w jakim typie zawartości działa skrypt?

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

Kontekst obiektu ustawiany jest raz, gdy `LuaScriptFactory.ForLuaBehaviour` sprawdza główny obiekt zawartości podczas tworzenia `CVRLuaContext`.

| Główny obiekt zawartości | `objContext` |
| --- | --- |
| `CVRAvatar` | `AVATAR` |
| `CVRSpawnable` | `PROP` |
| Scena świata | `WORLD` |

Silnik ustawia `EVENT_WHITELIST` tylko przy wywołaniu zarezerwowanej ścieżki obsługi zdarzenia. Zwykłe metody obiektów opakowujących używają maski `ALL_BUT_EVENTS`, która wyklucza ten kontekst.

### Właściciel, czyli czy lokalny gracz kontroluje zawartość?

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
| Awatar | `LOCAL` tylko wtedy, gdy lokalny gracz używa tego awatara. Odpowiada globalnej fladze `IsWornByMe`. |
| Rekwizyt | `LOCAL` tylko wtedy, gdy lokalny gracz przywołał ten rekwizyt. Odpowiada `IsSpawnedByMe`. |
| Świat | W praktyce zawsze `LOCAL`, bo o działaniu skryptów świata decyduje wyłącznie lokalny gracz. |

### Zakres, czyli do jakiego obiektu sięga wywołanie?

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

Środowisko uruchomieniowe przypisuje zakres do obiektu opakowującego w chwili przekazania obiektu do Lua. Obiekty opakowujące w Lua implementują interfejs `IScriptedWrapper`, który udostępnia `ScopeContext`.

| Zakres | Znaczenie |
| --- | --- |
| `SELF` | Opakowany `GameObject` lub `Component` jest potomkiem głównego obiektu Transform skryptu. To najczęstszy przypadek. `gameObject`, `transform`, obiekty dostępne przez `BoundObjects` i obiekty tworzone przez obiekt opakowujący na potrzeby skryptu zaczynają z zakresem `SELF`. |
| `EXTERNAL_CONTENT` | Opakowane odwołanie pochodzi spoza hierarchii głównego obiektu skryptu. Może to być na przykład `Avatar` innego gracza, cudzy rekwizyt znaleziony przez `SpawnableAPI.AllSpawnables` albo Transform spoza tej hierarchii zwrócony przez pomocnicze API świata. |
| `INTERNAL` | Zakres zarezerwowany dla wewnętrznych obiektów opakowujących silnika. Skrypt nie powinien ich używać. |
| `NONE` | Obiekt jest częścią zasobu typu prefab i znajduje się poza sceną. Tylko skrypty świata mogą wiązać prefaby. |
| `NOT_AVAILABLE` | Wartość specjalna dla obiektów opakowujących API w postaci singletonów (`PlayerAPI`, `InstancesAPI` i podobnych), którym nie da się przypisać własnego zakresu. Gdy obiekt opakowujący ma wartość `NOT_AVAILABLE`, sprawdzanie zakresu jest *pomijane*, co widać w poniższym kodzie. |

## Sprawdzanie dostępu w `CheckIfCanAccess`

Każdy wygenerowany obiekt opakowujący wywołuje jedną z trzech metod pomocniczych swojej klasy bazowej.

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

Pozostałe dwie metody, `CheckIfCanAccessProperty` i `CheckIfCanAccessConstructor`, działają tak samo. Wersja dla właściwości ma dodatkową flagę `isSet`, dzięki której komunikat o błędzie może podać `get` lub `set`.

Gdy `ScopeContext` ma wartość `NOT_AVAILABLE`, metoda pomija sprawdzanie zakresu. Dlatego z API udostępnianych przez singletony, takich jak `PlayerAPI` i `InstancesAPI`, możesz korzystać niezależnie od zakresu.

## Kontekst i reguły dostępu

Stan danej maszyny wirtualnej przechowuje `CVRLuaContext`.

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

`Policy` odpowiada jednej z trzech reguł dostępu, `CVRLuaContextPolicy.AVATAR`, `...PROP` lub `...WORLD`.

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

Obecnie wszystkie trzy reguły są takie same i zezwalają na wykonywanie skryptów tylko po stronie klienta. Przypisanie reguł do wartości typu wyliczeniowego znajdziesz w `CVRLuaContextTypeExtensions`.

```csharp
public static CVRLuaContextPolicy toPolicy(this CVRLuaObjectContext ctxType) => ctxType switch {
    CVRLuaObjectContext.AVATAR => CVRLuaContextPolicy.AVATAR,
    CVRLuaObjectContext.PROP   => CVRLuaContextPolicy.PROP,
    CVRLuaObjectContext.WORLD  => CVRLuaContextPolicy.WORLD,
    _ => throw new ArgumentException("Invalid CVRLuaObjectContext in toPolicy()."),
};
```

Kontekst `EVENT_WHITELIST` doprowadziłby do zgłoszenia wyjątku w tym wyrażeniu, bo reguły dostępu są zdefiniowane tylko dla trzech typów zawartości.

## Przykłady

Wszystkie przykłady pochodzą z obiektu opakowującego `Camera` w grze (`_LUAINSTANCE_ScriptedCamera`).

### Odczyt właściwości `Camera.allowHDR` (get)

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

Odczyt działa w każdej maszynie wirtualnej, dla każdego rodzaju zawartości i właściciela. Wyjątkiem jest wywołanie w ramach listy dozwolonych zdarzeń. Domyślny zakres to `ANY`, więc możesz odczytać `allowHDR` nawet z kamery należącej do zewnętrznej zawartości, którą znajdziesz w hierarchii sceny.

### Zapis właściwości `Camera.allowHDR` (set)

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

Pierwsze trzy wymiary są takie same, a zakres musi mieć wartość `SELF`. Ustawienie HDR odczytasz z dowolnej kamery. *Zmienisz* je tylko w kamerze należącej do hierarchii głównego obiektu twojej zawartości.

Odczyt w dowolnym zakresie i zapis tylko w `SELF` to schemat, który spotkasz w całym module `UnityEngine`.

### Odczyt uchwytu do RenderTexture przez `Camera.activeTexture`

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

Przy odczycie niektórych właściwości gra też sprawdza zakres. Odczyt `activeTexture` zwraca uchwyt do działającego obiektu, więc obiekt opakowujący ogranicza dostęp do zakresu `SELF`. Nowy `_LUAINSTANCE_ScriptedRenderTexture` dziedziczy zakres z `Context`.

## Ograniczenia skryptu w poszczególnych kontekstach

| Gdzie znajduje się skrypt | `objContext` | Typowy `ownerContext` | Uwagi |
| --- | --- | --- | --- |
| Awatar, którego używasz | `AVATAR` | `LOCAL` | `IsWornByMe == true`. `PlayerAPI.LocalPlayer` wskazuje ciebie. Obiekty opakowujące wizemy i AAS dopuszczają zapis tylko w zakresie `SELF`. |
| Awatar innego gracza | `AVATAR` | `OTHER` | `IsWornByMe == false`. Przy próbie zmiany stanu twojego gracza przez API gracza (`SetFlight` i podobne metody) sprawdzanie kontekstu właściciela kończy się błędem. |
| Rekwizyt przywołany przez ciebie | `PROP` | `LOCAL` | `IsSpawnedByMe == true`. Możesz modyfikować transformacje i materiały swojego rekwizytu (zakres `SELF`). Przesuwanie rekwizytu innego gracza jest niedozwolone. |
| Rekwizyt przywołany przez kogoś innego | `PROP` | `OTHER` | Odczyt działa. Przy próbie zmiany stanu rekwizytu obsługiwanego przez skrypt sprawdzanie kontekstu właściciela kończy się błędem. |
| Główny obiekt świata | `WORLD` | `LOCAL` | Dla lokalnego gracza zawsze ma wartość `LOCAL` i daje największe możliwości z tych pięciu przypadków. |

Środowisko uruchomieniowe przekazuje te wartości do `CVRLuaContext` przy tworzeniu maszyny wirtualnej i później ich nie zmienia. Zmiana awatara uruchamia całą maszynę wirtualną od nowa.

## Błędy dostępu

`ScriptRuntimeException` to zwykły wyjątek MoonSharp. Zgłasza go obiekt opakowujący napisany w C#, a do Lua trafia jako błąd wykonania. Skrypty CVR nie mają funkcji obsługi błędów (`pcall`, `xpcall`, `error`), więc nie możesz go przechwycić. Sprawdź kontekst przed wywołaniem za pomocą `IsWornByMe`, `IsSpawnedByMe` lub `RunningIn*`. Gra zapisuje błąd w logu wraz ze śladem stosu skryptu.

Komunikat wskazuje wymiar, w którym sprawdzanie dostępu się nie powiodło.

```text
Access to property allowHDR (set) denied in a AVATAR object context.
Access to method SetPosition denied in a OTHER owner context.
Access to property activeTexture (get) denied in a EXTERNAL_CONTENT scope context.
Access to constructor (static) UnityEngine.Texture2D denied in a SERVER environment context.
```

Tuż przed zgłoszeniem wyjątku wykonywane jest `Debug.Log(Context)`, więc log gracza zawiera też pełny zestaw wartości kontekstu.

## Typowe reguły dostępu

Te schematy obejmują około 95% powiązań, choć poszczególne obiekty opakowujące mogą nakładać bardziej rygorystyczne ograniczenia.

| Rodzaj wywołania | Typowe wartości dla środowiska × obiektu × właściciela × zakresu |
| --- | --- |
| Odczyt właściwości wartości z Unity (na przykład `transform.position`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)` pozwala czytać dowolne obiekty na scenie. |
| Zapis właściwości wartości z Unity (na przykład `transform.position =`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)` pozwala zmieniać tylko własną zawartość. |
| Metoda instancji zmieniająca stan (`AudioSource:Play`, `Rigidbody:AddForce`) | `(ANY, ALL_BUT_EVENTS, ANY, SELF)`. |
| Statyczne metody pomocnicze (`UnityEngine.Mathf.Sin`, `UnityEngine.Physics.Raycast`) | `(ANY, ALL_BUT_EVENTS, ANY, ANY)`, ponieważ nie ma `this`, dla którego można sprawdzić zakres. |
| Konstruktory dostępne tylko w świecie (na przykład `UnityEngine.NewMesh()`) | `(ANY, WORLD, ANY, SELF)` pozwala na wywołanie tylko ze skryptu świata. |
| API udostępniane przez singletony (`PlayerAPI`, `InstancesAPI`, `AvatarAPI`, `SpawnableAPI`, `WorldAPI`, `DebugAPI`) | Zakres ma wartość `NOT_AVAILABLE`, więc gra pomija jego sprawdzanie. Większość składowych jest dostępna tylko w `CLIENT`. |

Obowiązuje ta sama zasada co w piaskownicy WASM. Możesz odczytywać dane z całej sceny, na przykład rzutować promień z awatara w świat, sprawdzać pozycję innego gracza lub pobrać listę rekwizytów. Zapis jest ograniczony do własnej zawartości.

Jeśli wywołanie zgłosi wyjątek `ScriptRuntimeException`, odszukaj w komunikacie nazwę wymiaru i sprawdź ją w tabeli.

| Wymiar podany w komunikacie | Znaczenie i rozwiązanie |
| --- | --- |
| `environment context` | Wywołanie jest w danym środowisku niedozwolone, czy to w `CLIENT`, czy w `SERVER`. To ograniczenie będzie miało znaczenie tylko wtedy, gdy pojawi się środowisko uruchomieniowe po stronie serwera. |
| `object context` | API jest dostępne tylko dla świata, awatara lub rekwizytu. Przenieś kod do skryptu działającego w odpowiednim typie zawartości. |
| `owner context` | Nie jesteś właścicielem tej zawartości. Przed wywołaniem sprawdź, czy nią zarządzasz, na przykład przez `if IsWornByMe then ...` lub `if IsSpawnedByMe then ...`. |
| `scope context` | Wywołanie dotyczy obiektu spoza hierarchii twojej zawartości. Użyj odwołania do obiektu z własnej hierarchii przez `BoundObjects`, Transform obiektu potomnego lub edytor CCK. Możesz też użyć API tylko do odczytu. |

## Źródło

Model definiują typy `CVRLuaContext`, `CVRLuaContextPolicy` i `CVRLuaContextTypeExtensions` oraz typy wyliczeniowe `CVRLuaEnvironmentContext`, `CVRLuaEnvironmentFlags`, `CVRLuaObjectContext`, `CVRLuaOwnerContext` i `CVRLuaScopeContext`. Samo sprawdzanie dostępu odbywa się w `BaseScriptedWrapper` (`CheckIfCanAccessConstructor`, `CheckIfCanAccessMethod`, `CheckIfCanAccessProperty`).

## Powiązane strony

W [katalogu powiązań](./bindings) znajdziesz wszystkie opakowane typy według modułu, a na stronie [Bezpieczeństwo](../security) ogólne wskazówki dla twórców. Środowisko uruchomieniowe WASM używa wersji tego samego modelu z trzema wymiarami, bez podziału na środowiska. Opis znajdziesz na stronie [Uprawnienia](/wasm/permissions).
