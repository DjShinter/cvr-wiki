---
title: Uprawnienia i kontrola dostępu
description: Jak CVR ogranicza dostęp skryptów WASM za pomocą linkerów świata i rekwizytu, kontekstu właściciela, zakresu obiektu oraz sprawdzania dostępu w poszczególnych powiązaniach.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

O tym, do czego skrypt WASM ma dostęp, decydują dwie warstwy. Najpierw typ zawartości określa linker, więc API dostępne tylko w światach w ogóle nie istnieje dla rekwizytów ani awatarów. Następnie w każdym powiązaniu `WasmAccessManager.CheckAccess` porównuje kontekst właściciela skryptu i zakres obiektu docelowego z maskami zapisanymi w kodzie powiązania. Przy braku dopasowania zgłasza `WasmAccessDeniedException`.

## Warstwa 1. Linker [#layer-1-the-linker]

Od CCK 4.0.2 Preview.3 gra nie sprawdza kontekstu obiektu podczas wykonywania skryptu. Moduły światów korzystają z linkera świata, a moduły rekwizytów i awatarów z linkera rekwizytu (zobacz [Architektura](architecture.md#two-linkers-world-and-prop)). Linker rekwizytu nie definiuje funkcji dostępnych tylko w światach, takich jak `Object.Instantiate`, `FileStorage.WriteFile` czy `RenderSettings.fog = ...`. Podczas ładowania import dostaje pustą implementację. Wywołanie w rekwizycie lub awatarze zwraca więc wartość domyślną i nie zgłasza wyjątku, przez co łatwo przeoczyć, że nic nie zrobiło.

| Zawartość | Linker | Dostęp do API przeznaczonego tylko dla światów |
| --- | --- | --- |
| Świat | Linker świata | Tak |
| Rekwizyt | Linker rekwizytu | Nie |
| Awatar | Linker rekwizytu | Nie |

Aby wybrać kod zależnie od kontekstu już podczas kompilacji, użyj symboli preprocesora `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` i `CVR_SCRIPTING_CONTEXT_AVATAR` (zobacz [Pisanie skryptów](authoring.md#compile-defines)).

## Warstwa 2. Kontekst skryptu [#layer-2-the-script-context]

`CVRScriptContext` klasyfikuje maszynę wirtualną na podstawie komponentu `ICleanableContent` głównego obiektu.

| Komponent głównego obiektu | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` przywołany przez lokalnego gracza | `Prop` | `Self` |
| `CVRSpawnable` przywołany przez innego gracza | `Prop` | `Other` |
| każdy inny komponent, w tym `CVRAvatar` | `None` | `None` |

Konteksty opisuje typ wyliczeniowy `CVRScriptObjectContext` i pozostałe typy z tej grupy. Kopie używane w CCK znajdziesz w `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

`Avatar` nie jest już wartością typu `CVRScriptObjectContext`. Kontekst obiektu nadal określa budżet czasu wykonywania (zobacz [Limity](limits.md#compute-budget)).

:::caution[Avatar scripts in this build]
Dla głównego obiektu awatara kontekst właściciela to `None`. Żadna maska właściciela nie pasuje do `None`, nawet `Any`. Dlatego w kompilacji gry public-scripting z 2026-11-28 (identyfikator 27001621) skrypty awatarów nie przechodzą sprawdzania dostępu w żadnym powiązaniu, które wywołuje `CheckAccess`. Skrypty awatarów wciąż mogą używać powiązań, które pomijają to sprawdzenie. Należy do nich większość metod odczytu CVR, takich jak `Player.GetAllPlayers` i `Avatar.GetWearer`, oraz wywołania sieciowe. W wygenerowanych powiązaniach Unity nawet zwykły odczyt, taki jak `Transform.position`, zgłasza `WasmAccessDeniedException`. Tryb testowy CCK w edytorze zawsze korzysta z `Self` / `Any`, więc zobaczysz ten problem dopiero podczas testu w kliencie gry.
:::

## Zakres obiektu docelowego

Gdy host tworzy uchwyt do obiektu opakowywanego, `WasmAccessManager.GetWrappedObjectScope` zapisuje jego zakres według pierwszej pasującej reguły.

1. Część zasobu typu prefab otrzymuje `None`. Żadne sprawdzenie dostępu jej nie przepuści.
2. Wewnętrzny obiekt CVR (`ContentTools.IsInternalObject`) otrzymuje `ExternalContent`.
3. Jeśli maszyna wirtualna należy do rekwizytu, obiekt potomny jego głównego obiektu otrzymuje `Self`.
4. Jeśli maszyna wirtualna należy do świata, obiekt w scenie świata (poza `DontDestroyOnLoad`) otrzymuje `Self`.
5. Wszystkie pozostałe obiekty, na przykład inni gracze, awatary i rekwizyty, otrzymują `ExternalContent`.

Uchwyty do komponentów skryptu przekazywane do twojego skryptu są zawsze opakowane z zakresem `Self`. Wartość `GameInternal` jest w typie wyliczeniowym i pojawia się w komunikatach o błędach, ale w tej kompilacji żadna ścieżka kodu jej nie przypisuje.

Ze skryptu sprawdzisz zakres obiektu przez `WasmUtils.GetScopeContext(obj)`, a własny kontekst właściciela przez `WasmUtils.GetOwnerContext()`.

## CheckAccess

Sprawdzanie dostępu wykonuje metoda w `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Metoda najpierw sprawdza zakres i zgłasza wyjątek, jeśli `scopeContextMask & targetScopeContext` daje zero. Potem sprawdza kontekst właściciela i zgłasza wyjątek, jeśli `ownerContextMask & OwnerContext` daje zero. Jeśli zakres się nie zgadza, możesz zobaczyć komunikat `Transform_set_position_1 requires Self scope, the target object is ExternalContent.` Przy niezgodnym kontekście właściciela zobaczysz na przykład `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Powiązania wywołują tę metodę przez `WasmBindingUtils.CheckAccess`. Powiązanie przechwytuje wyjątek i przekazuje go do gościa przez `WasmBindingUtils.RaiseException`, więc możesz go obsłużyć przez `try`/`catch`. Host zapisuje też każdy przekazany wyjątek jako błąd w logu.

## Przykłady

### Transform.position

W `TransformLinks` odczyt i zapis właściwości używają różnych masek zakresu.

```csharp
// Transform_get_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self | CVRScriptScopeContext.ExternalContent,
    current.AccessManager.GetScope(selfId), "Transform_get_position_1");

// Transform_set_position_1
WasmBindingUtils.CheckAccess(current, CVRScriptOwnerContext.Any,
    CVRScriptScopeContext.Self,
    current.AccessManager.GetScope(selfId), "Transform_set_position_1");
```

Możesz więc odczytać pozycję każdej transformacji, do której masz uchwyt, z wyjątkiem zasobów typu prefab. Przesuwać możesz tylko obiekty we własnej zawartości.

### Prop.Destroy

`PropBindings` wymaga kontekstu właściciela `Self` i dopuszcza dowolny zakres. Metodę mogą wywołać skrypty świata (kontekst właściciela `Any`) oraz skrypt rekwizytu na kliencie gracza, który go przywołał. Kopie tego samego rekwizytu na pozostałych klientach nie mogą jej wywołać.

### LocalPlayer.Respawn

`LocalPlayerBindings` sprawdza `(Any, Any, Any)`. Funkcja jest w obu linkerach, więc zarówno skrypty świata, jak i skrypty rekwizytu mogą odrodzić lokalnego gracza.

## Typowe reguły dostępu [#rules-of-thumb]

Poniższa tabela opisuje większość wygenerowanych powiązań. Poszczególne powiązania mogą stosować inne reguły.

| Rodzaj wywołania | Kontekst właściciela | Zakres |
| --- | --- | --- |
| Odczyt właściwości instancji | `Any` | `Self` lub `ExternalContent` |
| Zapis właściwości instancji i metody zmieniające stan | `Any` | `Self` |
| Parametry będące opakowanymi obiektami | `Any` | Zwykle sprawdzane według tej samej maski co obiekt docelowy |
| Statyczne metody pomocnicze typów wartościowych (`Vector3`, `Mathf`, `Quaternion`) | Bez sprawdzania | Bez sprawdzania, działają po stronie gościa |
| Metody odczytu CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Zwykle bez sprawdzania | Zwykle bez sprawdzania |
| Metody CVR zmieniające stan (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, dla `Prop.Destroy` obowiązuje `Self` | `Any` lub zakres obiektu docelowego |

Zwykle możesz swobodnie odczytywać dane, a zapis jest możliwy tylko we własnej zawartości. Po objawach nieudanego wywołania rozpoznasz, która reguła je blokuje.

| Objaw | Przyczyna i rozwiązanie |
| --- | --- |
| "requires Self scope" | Wywołanie dotyczy obiektu spoza hierarchii twojej zawartości. Użyj obiektu potomnego głównego obiektu swojej zawartości. |
| "requires Self owner context" | Wywołanie działa tylko na kliencie właściciela zawartości. Najpierw sprawdź `WasmUtils.GetOwnerContext()`. |
| Brak wyjątku i brak efektu | Funkcja jest dostępna tylko w światach, a twój skrypt działa w rekwizycie lub awatarze. |

## Źródła

| Typ | Rola |
| --- | --- |
| `CVRScriptContext` | Ustala kontekst obiektu i właściciela na podstawie komponentu głównego obiektu. |
| `WasmAccessManager` | Tablica uchwytów, `GetWrappedObjectScope`, `CheckAccess`. |
| `WasmBindingUtils` | Otacza wywołanie `CheckAccess`, udostępnia `RaiseException` oraz nazwy zakresów i kontekstów właściciela. |
| `WasmAccessDeniedException` | Typ wyjątku. |
| `WasmScripting.CVRScriptContext` | Wersja CCK z wartościami zastępczymi `Self` / `Any` używanymi tylko w edytorze. |

## Zobacz też

[Uprawnienia świata](world-permissions.md) opisują funkcje wymagające dodatkowej zgody użytkownika. [Architektura](architecture.md) wyjaśnia podział na linkery, a [Funkcje hosta CVR](api/cvr-bindings.md) podają maski dla każdej funkcji.
