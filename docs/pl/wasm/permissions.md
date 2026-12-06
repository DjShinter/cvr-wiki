---
title: Uprawnienia i kontrola dostępu
description: Zakres dostępu skryptów WASM w CVR, od wyboru linkera świata lub propa po sprawdzanie kontekstu właściciela i zakresu obiektu w każdym powiązaniu.
tags: [wasm, permissions, security]
source: "WasmScripting.WasmAccessManager (Assembly-CSharp.dll)"
sourceHash: "92bc3c43b6a5"
---

Dostęp skryptu WASM zależy od dwóch warstw kontroli. Typ zawartości określa linker, dlatego API dostępne tylko w światach nie wchodzi w skład zestawu powiązań dla propów i avatarów. Następnie w poszczególnych powiązaniach `WasmAccessManager.CheckAccess` sprawdza, czy kontekst właściciela skryptu i zakres obiektu docelowego odpowiadają maskom wpisanym na stałe w kodzie powiązania. Jeśli maski nie obejmują tych wartości, metoda zgłasza `WasmAccessDeniedException`.

## Warstwa 1. Wybór linkera [#layer-1-the-linker]

Od wersji CCK 4.0.2 Preview.3 gra nie sprawdza kontekstu obiektu w trakcie wykonywania skryptu. Przy tworzeniu instancji modułu gra korzysta z linkera świata dla światów, a dla propów i avatarów z linkera propa (zob. [Architektura](architecture.md#two-linkers-world-and-prop)). Linker propa nie definiuje funkcji dostępnych wyłącznie w światach, takich jak `Object.Instantiate`, `FileStorage.WriteFile` czy `RenderSettings.fog = ...`. Przy wczytywaniu modułu gra podstawia za taki import pustą implementację, dlatego wywołanie z propa lub avatara zwraca wartość domyślną i nie zgłasza wyjątku. Brak efektu łatwo wtedy przeoczyć.

| Zawartość | Linker | Dostęp do API zastrzeżonego dla światów |
| --- | --- | --- |
| Świat | Linker świata | Tak |
| Prop | Linker propa | Nie |
| Avatar | Linker propa | Nie |

Użyj symboli preprocesora `CVR_SCRIPTING_CONTEXT_WORLD`, `CVR_SCRIPTING_CONTEXT_PROP` i `CVR_SCRIPTING_CONTEXT_AVATAR`, aby już na etapie kompilacji wybrać kod odpowiedni dla danego kontekstu (zob. [Pisanie skryptów](authoring.md#compile-defines)).

## Warstwa 2. Kontekst skryptu [#layer-2-the-script-context]

`CVRScriptContext` ustala kontekst maszyny wirtualnej na podstawie komponentu `ICleanableContent` na obiekcie głównym.

| Komponent głównego obiektu | `ObjectContext` | `OwnerContext` |
| --- | --- | --- |
| `CVRWorld` | `World` | `Any` |
| `CVRSpawnable` propa przywołanego przez lokalnego gracza | `Prop` | `Self` |
| `CVRSpawnable` propa przywołanego przez innego gracza | `Prop` | `Other` |
| Każdy inny komponent, w tym `CVRAvatar` | `None` | `None` |

Konteksty opisuje typ wyliczeniowy `CVRScriptObjectContext` i pokrewne typy. W CCK mają one swoje odpowiedniki, między innymi `WasmScripting.CVRScriptObjectContext`.

```csharp
[Flags] public enum CVRScriptObjectContext : byte { None = 0, World = 1, Prop = 2, Any = World | Prop }
[Flags] public enum CVRScriptOwnerContext  : byte { None = 0, Self = 1, Other = 2, Any = Self | Other }
[Flags] public enum CVRScriptScopeContext  : byte { None = 0, Self = 1, ExternalContent = 2, GameInternal = 4,
                                                    Any = Self | ExternalContent | GameInternal }
```

Wartość `Avatar` nie należy już do typu `CVRScriptObjectContext`. Kontekst obiektu nadal decyduje jednak o budżecie czasu obliczeń (zob. [Limity](limits.md#compute-budget)).

:::caution[Skrypty avatarów w tym buildzie]
Dla obiektu głównego avatara kontekst właściciela ma wartość `None`. Żadna maska właściciela nie obejmuje `None`, nawet `Any`, więc w buildzie gry z gałęzi public-scripting z 2026-11-28 (identyfikator buildu 27001621) każde wywołanie powiązania, które korzysta z `CheckAccess`, kończy się w skrypcie avatara odmową dostępu. Nadal działają powiązania bez tej kontroli, w tym większość metod odczytu CVR, na przykład `Player.GetAllPlayers` i `Avatar.GetWearer`, oraz wywołania sieciowe. W wygenerowanych powiązaniach Unity nawet odczyt właściwości takiej jak `Transform.position` zgłasza `WasmAccessDeniedException`. Tryb testowy CCK w edytorze zawsze używa `Self` / `Any`, więc problem ujawnia się dopiero w kliencie gry.
:::

## Zakres obiektu docelowego [#scope-of-a-target-object]

Gdy host tworzy uchwyt do obiektu, `WasmAccessManager.GetWrappedObjectScope` zapisuje zakres zgodnie z pierwszą pasującą regułą.

1. Przypisz `None`, jeśli obiekt należy do prefabu zapisanego jako zasób projektu. Tego zakresu nie dopuszcza żadna reguła dostępu.
2. Jeśli to wewnętrzny obiekt CVR (`ContentTools.IsInternalObject`), przypisz `ExternalContent`.
3. Jeśli maszyna wirtualna należy do propa, przypisz `Self` obiektowi podrzędnemu głównego obiektu tego propa.
4. Jeśli maszyna wirtualna należy do świata, przypisz obiektowi ze sceny świata (poza `DontDestroyOnLoad`) zakres `Self`.
5. Przypisz `ExternalContent` wszystkim pozostałym obiektom, w tym innym graczom, avatarom i propom.

Gdy host przekazuje skryptowi uchwyty do komponentów skryptu, zawsze nadaje im zakres `Self`. Wartość `GameInternal` występuje w typie wyliczeniowym i w komunikatach o błędach, choć w tym buildzie gra nigdzie jej nie przypisuje.

Skrypt może odczytać zakres obiektu za pomocą `WasmUtils.GetScopeContext(obj)`, a własny kontekst właściciela za pomocą `WasmUtils.GetOwnerContext()`.

## CheckAccess [#checkaccess]

Za kontrolę dostępu odpowiada metoda w `WasmScripting.WasmAccessManager`.

```csharp
public void CheckAccess(CVRScriptOwnerContext ownerContextMask,
                        CVRScriptScopeContext scopeContextMask,
                        CVRScriptScopeContext targetScopeContext,
                        string member = null)
```

Metoda zaczyna od sprawdzenia zakresu. Jeśli wynik operacji `scopeContextMask & targetScopeContext` wynosi zero, zgłasza wyjątek. Następnie tak samo sprawdza kontekst właściciela, zgłaszając wyjątek, jeśli `ownerContextMask & OwnerContext` daje zero. Przy niezgodnym zakresie pojawia się komunikat taki jak `Transform_set_position_1 requires Self scope, the target object is ExternalContent.`, a przy niezgodnym kontekście właściciela na przykład `Prop_fn_Destroy_1 requires Self owner context, this script runs as Other.`

Powiązanie uruchamia kontrolę przez `WasmBindingUtils.CheckAccess`. Jeśli metoda zgłosi wyjątek, powiązanie przechwytuje go i przekazuje do modułu WASM za pomocą `WasmBindingUtils.RaiseException`, dzięki czemu skrypt może go obsłużyć za pomocą `try`/`catch`. Host odnotowuje każdy przekazany wyjątek w logu jako błąd.

## Przykłady kontroli dostępu [#worked-examples]

### Transform.position [#transformposition]

W `TransformLinks` obowiązują różne maski zakresu dla metody odczytu i metody zapisu właściwości.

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

Skrypt może więc odczytać pozycję każdej transformacji, do której ma uchwyt, z wyjątkiem transformacji należących do prefabów zapisanych jako zasoby projektu. Zmiana pozycji jest możliwa tylko w obrębie zawartości, do której należy skrypt.

### Prop.Destroy [#propdestroy]

`PropBindings` wymaga kontekstu właściciela `Self` i dopuszcza dowolny zakres. Wywołanie jest dostępne dla skryptu świata (kontekst właściciela `Any`) oraz skryptu propa na kliencie gracza, który go przywołał, ale pozostali klienci nie mogą go wykonać ze skryptu tego samego propa.

### LocalPlayer.Respawn [#localplayerrespawn]

`LocalPlayerBindings` sprawdza `(Any, Any, Any)`, a ponieważ oba linkery udostępniają tę funkcję, skrypty światów i propów mogą wywołać odrodzenie lokalnego gracza.

## Typowe reguły dostępu [#rules-of-thumb]

Reguły z tabeli obowiązują w większości wygenerowanych powiązań, choć poszczególne powiązania mogą stosować inne zasady.

| Rodzaj wywołania | Kontekst właściciela | Zakres |
| --- | --- | --- |
| Odczyt właściwości instancji | `Any` | `Self` lub `ExternalContent` |
| Zapis właściwości instancji i metody zmieniające stan | `Any` | `Self` |
| Parametry reprezentowane przez obiekty opakowujące | `Any` | Zazwyczaj obowiązuje ta sama maska co dla obiektu docelowego |
| Statyczne metody pomocnicze typów wartościowych (`Vector3`, `Mathf`, `Quaternion`) | Bez sprawdzania | Bez sprawdzania, ponieważ metody działają wewnątrz modułu WASM |
| Metody odczytu CVR (`Player`, `Avatar`, `Prop`, `Portal`, `Networking`) | Zazwyczaj bez sprawdzania | Zazwyczaj bez sprawdzania |
| Metody CVR zmieniające stan (`Portal.SetPosition`, `Prop.SetCollisionExcludeLayers`, `LocalPlayer.CharacterController.*`) | `Any`, dla `Prop.Destroy` obowiązuje `Self` | `Any` lub zakres obiektu docelowego |

Z reguły skrypt może swobodnie odczytywać dane, a zapisywać je tylko w obrębie zawartości, do której należy. Objaw nieudanego wywołania pozwala ustalić, na którym etapie gra je zablokowała.

| Objaw | Przyczyna i rozwiązanie |
| --- | --- |
| "requires Self scope" | Obiekt docelowy znajduje się poza hierarchią obiektu głównego zawartości, do której należy skrypt. Wskaż obiekt podrzędny tego obiektu głównego. |
| "requires Self owner context" | Funkcja działa wyłącznie na kliencie właściciela zawartości. Najpierw sprawdź kontekst właściciela za pomocą `WasmUtils.GetOwnerContext()`. |
| Wywołanie bez wyjątku i bez efektu | Skrypt działa w propie lub avatarze, a funkcja jest dostępna wyłącznie w światach. |

## Kod źródłowy [#source]

| Typ | Rola |
| --- | --- |
| `CVRScriptContext` | Wyznacza kontekst obiektu i kontekst właściciela na podstawie komponentu na obiekcie głównym. |
| `WasmAccessManager` | Zarządza tablicą uchwytów i udostępnia metody `GetWrappedObjectScope` oraz `CheckAccess`. |
| `WasmBindingUtils` | Udostępnia metodę opakowującą `CheckAccess`, metodę `RaiseException` oraz nazwy zakresów i kontekstów właściciela. |
| `WasmAccessDeniedException` | Typ wyjątku. |
| `WasmScripting.CVRScriptContext` | Odpowiednik w CCK z wartościami zastępczymi `Self` / `Any` dostępnymi tylko w edytorze. |

## Powiązane strony [#related]

[Uprawnienia świata](world-permissions.md) opisują dodatkowe możliwości, na które zgodę wyraża użytkownik. [Architektura](architecture.md) omawia podział na linkery, a [Funkcje hosta CVR](api/cvr-bindings.md) podają maski dostępu poszczególnych funkcji.
