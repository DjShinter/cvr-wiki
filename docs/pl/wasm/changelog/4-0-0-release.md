---
title: Kompilacje wydania 4.0.0
description: Kompilacje CCK z obsługą WASM od 4.0.0 Release-WASM.28 do Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

To kompilacje `Release-WASM.N` CCK 4.0.0. Największą zmianę wprowadziła kompilacja Release-WASM.32, w której przebudowano serializator.

## 4.0.0-Release-WASM.28

Pierwsza kompilacja wydana jako `CCK_4.0.0_Release-WASM.28.unitypackage` (bez przedrostka `Preview.N`). W ogłoszeniu pominięto gałąź i identyfikator kompilacji.

**Wpis deweloperów.** Komunikaty o wyjątkach powinny być teraz czytelniejsze. Wszystkie wyjątki są opakowywane w `ScriptException` z dokładniejszą metodą `ToString`. Komunikat zawiera teraz ścieżkę pliku źródłowego, numer wiersza, wiersz kodu, w którym wystąpił błąd, oraz ślad stosu z informacjami o każdej ramce.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[zweryfikowano]** Porównanie `CCK_4.0.0_Preview.27-WASM.27.unitypackage` z `CCK_4.0.0_Release-WASM.28.unitypackage` wykazało jedną istotną zmianę w kodzie CCK. Jest w `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

CCK wskazuje tylko nową wersję modułu uruchomieniowego. Opakowywanie wyjątków odbywa się w automatycznie pobieranym module WASM (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`). Dlatego w kodzie źródłowym pakietu CCK nie znajdziesz `ScriptException`.

Pozostałe różnice w skrótach plików (około 194 plików `*Links` oraz `RegisterLinks.TMPro`) wynikają z ponownego generowania powiązań. Treść plików jest identyczna jak w WASM.27, a zmieniły się tylko metadane. Między WASM.27 a WASM.28 nie dodano ani nie usunięto żadnego pliku. Oba pakiety mają po 1135 pozycji.

**[nieopublikowane]** Nazwa pakietu zmieniła się z `CCK_4.0.0_Preview.27-WASM.27.unitypackage` na `CCK_4.0.0_Release-WASM.28.unitypackage`. Ogłoszenie tego nie odnotowało, ale to pierwsza kompilacja w archiwum bez przedrostka `Preview.N`.

## 4.0.0-Release-WASM.29

Exterrata opublikował tę kompilację 2026-05-12, bez informacji o gałęzi i identyfikatorze kompilacji.

**Wpis deweloperów.** Naprawiono błąd obsługi wyjątków występujący w projektach z dużą ilością kodu.

To poprawka do `ScriptException` z WASM.28. Nowy mechanizm opakowywania wyjątków zawodził przy dużych modułach WASM.

**[zweryfikowano]** Porównanie `CCK_4.0.0_Release-WASM.28.unitypackage` z `CCK_4.0.0_Release-WASM.29.unitypackage` wykazało zmianę tylko w `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Tym razem **żaden** plik `*Links` nie został wygenerowany ponownie. Wykaz powiązań jest identyczny z WASM.28 co do bajtu (np. skrót `AnimatorLinks` się nie zmienił). Nie dodano ani nie usunięto żadnych plików. Każdy pakiet ma 1135 pozycji. Cała poprawka jest w module uruchomieniowym w wersji `0.0.67`, na którą wskazuje CCK.

## 4.0.0-Release-WASM.30

Exterrata opublikował tę kompilację 2026-05-12 (około 3 godziny po WASM.29), bez informacji o gałęzi i identyfikatorze kompilacji.

**Wpis deweloperów.** Naprawiono wiele błędów w obsłudze typów matematycznych Unity.

Poprawki dotyczą typów `Unity.Mathematics` (`float3`, `quaternion` itp.), dodanych do modułu w Preview.16-WASM.19. Błąd dotyczył przygotowania tych wartości do przekazania między modułem WASM a hostem.

**[zweryfikowano]** Porównanie `CCK_4.0.0_Release-WASM.29.unitypackage` z `CCK_4.0.0_Release-WASM.30.unitypackage` daje taki sam wynik jak przy przejściu z .28 na .29. Zmienił się tylko `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Nie wygenerowano ponownie powiązań, nie dodano ani nie usunięto plików. Pakiety mają po 1135 pozycji. Poprawka jest w module uruchomieniowym w wersji `0.0.68`.

**[zaobserwowane]** W kompilacjach WASM.28, .29 i .30 zmienia się wyłącznie wersja modułu uruchomieniowego (kolejno `0.0.66`, `0.0.67` i `0.0.68`). W kodzie pakietu CCK jedyną zmianą wpływającą na działanie jest wiersz określający wersję modułu. Dlatego [wykaz powiązań](/wasm/api/bindings-surface/) dla WASM.28 pozostaje aktualny dla .29 i .30. WASM.31, opisany niżej, to pierwsza kompilacja od .28, która zmienia zestaw powiązań.

## 4.0.0-Release-WASM.31

Gałąź `feature_wasm`, identyfikator kompilacji **23402374**. Kompilację opublikował NotAKid.

**Wpis deweloperów.** Dodano powiązania dla typów `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` i `UnityEngine.WheelCollider` oraz atrybutu `UnityEngine.RequireComponent`. Przebudowano przepinanie zdarzeń Unity, aby poprawnie obsługiwać przypadki, gdy właściwość należy bezpośrednio do docelowego `Behaviour`. W praktyce zmiana dotyczyła głównie właściwości `enabled`. Kilka nieobsługiwanych zdarzeń jest teraz pomijanych, co zapobiega tworzeniu niedziałających wywołań.

**[zweryfikowano]** Porównanie `CCK_4.0.0_Release-WASM.30.unitypackage` z `CCK_4.0.0_Release-WASM.31.unitypackage` wykazało **3 nowe pliki**.

| Plik | Uwagi |
| --- | --- |
| `JointSpringLinks` | Wygenerowany automatycznie. Rejestrowany przez `JointSpringLink.BindFunctions` w `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Napisany ręcznie. Ten plik zawiera również powiązania dla `WheelFrictionCurve`, więc osobny plik `WheelFrictionCurve` jest zbędny. |
| `WheelHitLinksManual` | Napisany ręcznie. Zawiera powiązania dla struktury zwracanej przez `WheelCollider.GetGroundHit`. Pominięto ją w ogłoszeniu, ale trafiła do tej kompilacji. |

Zestaw powiązań zyskał **4** typy (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`). [Wykaz powiązań](/wasm/api/bindings-surface/) obejmuje teraz 289 typów, wcześniej 285.

Poza ponownym wygenerowaniem powiązań **istotne zmiany w kodzie** obejmują `WasmBuildProcessor` (przebudowane przepinanie zdarzeń), `BindingManager`, `TypeMap` i `WasmAccessManager` (rejestracja i dostęp dla nowych typów oraz atrybutu `RequireComponent`), a także `RegisterLinks.UnityEngine` i `RegisterLinks.CVR`. Dodano też komponent CCK `ABI.CCK.Components.CVRWheelController` w `Assembly-CSharp.dll`, który korzysta z `WheelFrictionCurve`.

Ponownie wygenerowano 126 plików `*Links`. Gdy dochodzą nowe typy, zmieniają się identyfikatory istniejących typów, więc generator ponownie zapisuje powiązania. Nie usunięto żadnego pliku. Liczba pozycji wzrosła z 1135 do 1138. Moduł uruchomieniowy zaktualizowano z `0.0.68` do **`0.0.71`** (pominięto wewnętrzne wersje `0.0.69`/`0.0.70`).

**[zaobserwowane]** Powiązania dla `WheelCollider` i `WheelHit` używają **ręcznie napisanej** warstwy pośredniej (`*LinksManual`), tak jak `Debug`, `GameObject`, `GraphicsBuffer` i `Object`. Generator kodu źródłowego nie może ich powiązać automatycznie (WheelCollider ma przeciążone metody i metody z parametrami `out`, np. `GetGroundHit(out WheelHit)`). Atrybut `RequireComponent` nie ma metod dostępnych do wywołania, więc nie pojawia się w wykazie typów. Jest teraz uwzględniany przy sprawdzaniu wymaganych komponentów podczas kompilacji.

## 4.0.0-Release-WASM.32

W ogłoszeniu nie podano `Build ID`. Treść ogłoszenia nie zachowała się w całości. Opis odtworzono na podstawie porównania pakietu z WASM.31.

**Zaobserwowane zmiany** (pełna lista z porównania `CCK_4.0.0_Release-WASM.31.unitypackage` z `CCK_4.0.0_Release-WASM.32.unitypackage`).

**Bazowa wersja CCK zmieniła się z `4.0.0` na `4.0.1`.** Zmiana w `CVRCommon` wygląda tak.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Statyczną właściwość `CCK_UNITYPACKAGE_NAME` zastąpiono metodą `GetUnityPackageName(bool isWasm = false)`. Metoda dodaje przyrostek `_WASM`, gdy wywołują ją narzędzia WASM, oraz przyrostek `.<PreviewNumber>` dla wydań typu `Preview`. Dzięki temu **kolejna kompilacja testowa** może otrzymać nazwę `CCK_WASM_4.0.1_Preview.1.unitypackage` zamiast dotychczasowej `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Bieżące kompilacje typu `Release` zachowują nazwę `CCK_4.0.0_Release-WASM.<n>.unitypackage`, bo przy `ReleaseType == Release` metoda wybiera wariant bez numeru kompilacji testowej.

**Przebudowano `WasmSerializer`**, aby uwzględniał sposób porównywania obiektów Unity z wartością null. Pola przechowujące obiekty przechodzą teraz przez poniższy kod.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

Zwróć uwagę na `return`. W opisanej niżej kompilacji WASM.33 zastąpiono go przez `continue`. Poprzednia implementacja rzutowała bezpośrednio na `UnityEngine.Object` i sprawdzała `obj == null`, przez co serializator przepuszczał bez ostrzeżenia specjalną wartość Unity oznaczającą obiekt zniszczony, ale wciąż różny od null.

**Zmieniono strukturę `WasmSerializedObject`** (różnica obejmuje około 40 wierszy). Odwołania mają teraz obiekty opakowujące, co widać w zmianie procesora kompilacji poniżej.

**Przepisywanie odwołań w `WasmBuildProcessor`.** Elementy dostępne przez `serializedObject.references[i]` zawierają teraz opakowane odwołania z właściwością `.Value`. Kod zmienia się tak.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Kod używa ogólniejszego typu `object`, odczytuje identyfikator instancji ze znalezionego `WasmBehaviour b` i przypisuje wartość za pośrednictwem `.Value`. Środowisko uruchomieniowe wczytujące zserializowany obiekt także musi odczytać to pole przez `.Value`.

**Poprawiono etykietę menu komponentu `CVRLineRendererHelper`.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

W poprzednim wydaniu przez pomyłkę pozostawiono etykietę skopiowaną z `CVRLeg`.

Zaktualizowano **`WasmSourceGenerator.dll`**. To plik binarny, więc nie można porównać tekstu. Aktualizacja prawdopodobnie uwzględnia nową właściwość `.Value` i zmiany w serializatorze.

W poniższych plikach zmieniły się skróty po ponownym generowaniu, ale wszystkie wiersze są identyczne: `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream`, `CCK_CVRParameterStreamEditorEntries`.

Moduł uruchomieniowy zaktualizowano z `0.0.71` do **`0.0.72`** (tym razem o jedną wersję). Ponownie wygenerowano 127 plików `*Links`. Nie dodano ani nie usunięto żadnego pliku. Pakiet nadal ma 1138 pozycji.

**[zaobserwowane]** Zestaw powiązań jest taki sam jak w WASM.31. Nie dodano ani nie usunięto plików `*Links`. [Wykaz powiązań](/wasm/api/bindings-surface/) dla WASM.31 (289 typów) pozostaje aktualny.

## 4.0.0-Release-WASM.33

Poprawka do WASM.32. Nie podano `Build ID`, a treść ogłoszenia nie zachowała się w całości.

**Zaobserwowane zmiany** (2 pliki, na podstawie porównania wierszy).

**Poprawka w `WasmSerializer`. Instrukcję `return` zastąpiono przez `continue`.** W WASM.32 obsługa wartości null używała `return` wewnątrz pętli serializujących elementy tablic i list.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Przy `return` pierwszy element o wartości null na liście przerywał *całą* serializację, więc kolejne elementy znikały z zapisu bez ostrzeżenia. Zapis danych z tablicą zawierającą null urywał się w tym miejscu. `continue` pomija tylko bieżący element. **To najbardziej odczuwalna zmiana w .32 i .33.** Jeśli po aktualizacji do .32 z zapisu znikały elementy, odpowiadał za to ten błąd.

**`WasmBuildProcessor` serializuje wszystkie komponenty skryptowe z wyprzedzeniem, a potem odczytuje gotowe dane.** Wcześniej dla każdego docelowego komponentu wykonywał poniższy kod.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Teraz robi to tak.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Procesor serializuje każdy komponent skryptowy dokładnie raz i wykorzystuje gotowy wynik. Eliminuje to powtarzanie tej samej pracy oraz ryzyko rozbieżności między docelowymi komponentami, gdy stan serializatora nie jest deterministyczny.

**[zweryfikowano]** Moduł uruchomieniowy **pozostaje w wersji `0.0.72`**. `WasmBuildUtility` się nie zmienił. WASM.33 wprowadza poprawki wyłącznie w części edytorowej CCK, więc działają one z dotychczasowym modułem.

**[zaobserwowane]** Zestaw powiązań jest taki sam jak w WASM.31 i .32. Wykaz powiązań pozostaje aktualny.

## 4.0.0-Release-WASM.34

Exterrata opublikował tę kompilację 2026-06-13, bez identyfikatora kompilacji.

**Wpis deweloperów.** Tym razem serializacja `UnityEngine.AnimationCurve` faktycznie działa. To zmiana niezgodna wstecznie. Musisz ponownie skompilować całą zawartość korzystającą z WASM.

Zmieniono dwa pliki.

**[zweryfikowano]** **Odwołania do `AnimationCurve` i `Gradient` serializują się poprawnie.** W `WasmSerializedObject.ReferenceEntry` dodano osobne pola `[SerializeField]` dla typów `AnimationCurve` i `Gradient` oraz dwie nowe wartości `ReferenceKind`. Wcześniej te wartości trafiały do pola `[SerializeReference]` na obiekty zarządzane, ale Unity nie zapisuje w ten sposób tych typów (komentarz w kodzie nazywa to „kolejnymi przypadkami brzegowymi Unity”). Ta poprawka rozwiązuje problem pustych pól krzywych i gradientów w `WasmBehaviour` podczas działania gry.

Moduł uruchomieniowy zaktualizowano z `0.0.72` do **`0.0.73`**.
