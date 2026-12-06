---
title: Buildy wydania CCK 4.0.0
description: Buildy wydania CCK 4.0.0 z obsługą WASM, od Release-WASM.28 do Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Dziennik obejmuje buildy `Release-WASM.N` pakietu CCK 4.0.0. Największą zmianą w tym cyklu była przebudowa serializatora w Release-WASM.32.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

To pierwszy build opublikowany pod nazwą `CCK_4.0.0_Release-WASM.28.unitypackage`, bez przedrostka `Preview.N`. W ogłoszeniu nie podano nazwy gałęzi ani identyfikatora buildu.

**Wpis deweloperów.** Komunikaty o wyjątkach powinny być czytelniejsze, ponieważ wszystkie wyjątki są teraz opakowywane w `ScriptException`, którego metoda `ToString` zwraca dokładniejszy opis. Komunikat podaje ścieżkę pliku źródłowego, numer wiersza, treść wiersza, w którym wystąpił błąd, oraz ślad stosu z informacjami o każdym wywołaniu.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[zweryfikowano]** Porównanie pakietów `CCK_4.0.0_Preview.27-WASM.27.unitypackage` i `CCK_4.0.0_Release-WASM.28.unitypackage` wykazało tylko jedną istotną zmianę w kodzie CCK, w `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

W samym CCK zmieniła się wyłącznie wymagana wersja modułu uruchomieniowego. Wyjątki opakowuje moduł WASM pobierany automatycznie do `%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`, dlatego źródła pakietu CCK nie zawierają `ScriptException`.

Pozostałe różnice w skrótach dotyczą około 194 plików `*Links` oraz `RegisterLinks.TMPro` i wynikają z ponownego generowania powiązań. Wszystkie wiersze są takie same jak w WASM.27, zmieniły się jedynie metadane plików. Między WASM.27 a WASM.28 nie dodano ani nie usunięto żadnego pliku, więc oba pakiety mają po 1135 pozycji.

**[nieopublikowane]** Nazwę pakietu `CCK_4.0.0_Preview.27-WASM.27.unitypackage` zastąpiła `CCK_4.0.0_Release-WASM.28.unitypackage`. Ogłoszenie nie wspominało o zmianie nazewnictwa, chociaż to pierwszy build w archiwum bez przedrostka `Preview.N`.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Build opublikował Exterrata 12 maja 2026 r. W ogłoszeniu nie podano gałęzi ani identyfikatora buildu.

**Wpis deweloperów.** Obsługa wyjątków działa już w projektach, w których duża ilość kodu powodowała wcześniej błąd.

Poprawka dotyczy mechanizmu `ScriptException` z WASM.28, który nie radził sobie z opakowywaniem wyjątków w dużych modułach WASM.

**[zweryfikowano]** Z porównania pakietów `CCK_4.0.0_Release-WASM.28.unitypackage` i `CCK_4.0.0_Release-WASM.29.unitypackage` wynika, że jedynym zmienionym plikiem jest `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Tym razem nie wygenerowano ponownie **żadnego** pliku `*Links`. Powiązania są identyczne bajt w bajt z WASM.28, co widać choćby po niezmienionym skrócie `AnimatorLinks`. Nie dodano ani nie usunięto plików, więc oba pakiety nadal zawierają po 1135 pozycji. Cała poprawka znajduje się w module uruchomieniowym `0.0.67`, którego wymaga CCK.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Build opublikował Exterrata 12 maja 2026 r., około trzy godziny po WASM.29. W ogłoszeniu nie podano gałęzi ani identyfikatora buildu.

**Wpis deweloperów.** Usunięto liczne błędy związane z działaniem typów matematycznych Unity.

Chodzi o typy z biblioteki `Unity.Mathematics`, takie jak `float3` czy `quaternion`, które trafiły do modułu w Preview.16-WASM.19. Regresja dotyczyła przygotowywania wartości tych typów do przekazania między modułem WASM a hostem.

**[zweryfikowano]** Porównanie `CCK_4.0.0_Release-WASM.29.unitypackage` z `CCK_4.0.0_Release-WASM.30.unitypackage` wykazało ten sam rodzaj zmiany co przejście z .28 na .29. Ponownie zmienił się tylko `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Powiązań nie generowano ponownie, a ponieważ nie dodano ani nie usunięto plików, oba pakiety mają po 1135 pozycji. Poprawkę zawiera moduł uruchomieniowy `0.0.68`.

**[zaobserwowane]** W buildach WASM.28, .29 i .30 jedyną zmianą w źródłach pakietu CCK, która wpływa na działanie, jest wiersz określający wymaganą wersję modułu uruchomieniowego (kolejno `0.0.66`, `0.0.67` i `0.0.68`). Dlatego [wykaz powiązań](/wasm/api/bindings-surface/) przygotowany dla WASM.28 zachowuje aktualność w .29 i .30. Dopiero opisany poniżej WASM.31 zmienia zakres powiązań API.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

Build z gałęzi `feature_wasm` o identyfikatorze **23402374** opublikował NotAKid.

**Wpis deweloperów.** Dodano powiązania typów `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` i `UnityEngine.WheelCollider` oraz atrybutu `UnityEngine.RequireComponent`. Przebudowano przepinanie wywołań zdarzeń Unity, tak aby działało również wtedy, gdy właściwość, której dotyczy wywołanie, należy bezpośrednio do docelowego komponentu `Behaviour`. W praktyce miało to znaczenie właściwie tylko dla `enabled`. Kilka nieobsługiwanych zdarzeń jest teraz pomijanych, dzięki czemu mechanizm nie tworzy niedziałających wywołań.

**[zweryfikowano]** Z porównania `CCK_4.0.0_Release-WASM.30.unitypackage` z `CCK_4.0.0_Release-WASM.31.unitypackage` wynika, że w pakiecie pojawiły się **trzy nowe pliki**.

| Plik | Uwagi |
| --- | --- |
| `JointSpringLinks` | Plik wygenerowany automatycznie. Powiązania rejestruje metoda `JointSpringLink.BindFunctions` w `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Plik napisany ręcznie, zawiera także powiązania dla `WheelFrictionCurve`, dlatego pakiet nie zawiera odrębnego pliku `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Plik napisany ręcznie, zawiera powiązania dla struktury zwracanej przez `WheelCollider.GetGroundHit`. Strukturę dołączono do buildu, choć we wpisie deweloperów o niej nie wspomniano. |

Do zestawu powiązań doszły więc **cztery** typy (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`), o jeden więcej, niż wymieniono we wpisie deweloperów. [Wykaz powiązań](/wasm/api/bindings-surface/) wzrósł z 285 do 289 typów.

**Istotne zmiany w kodzie** poza ponownym generowaniem powiązań objęły `WasmBuildProcessor` (przepinanie wywołań zdarzeń), `BindingManager`, `TypeMap` i `WasmAccessManager` (rejestracja nowych typów i atrybutu `RequireComponent` oraz dostęp do nich), a także `RegisterLinks.UnityEngine` i `RegisterLinks.CVR`. Pojawił się również komponent CCK `ABI.CCK.Components.CVRWheelController` w `Assembly-CSharp.dll`, który korzysta z `WheelFrictionCurve`.

Dodanie typów zmienia identyfikatory istniejących typów, więc generator zapisał ponownie 126 plików `*Links`. Nie usunięto żadnego pliku, a liczba pozycji w pakiecie wzrosła z 1135 do 1138. Wymaganą wersję modułu uruchomieniowego podniesiono z `0.0.68` do **`0.0.71`**, z pominięciem wewnętrznych wersji `0.0.69` i `0.0.70`.

**[zaobserwowane]** Typy `WheelCollider` i `WheelHit` korzystają z **ręcznie napisanej** warstwy pośredniej (`*LinksManual`), podobnie jak `Debug`, `GameObject`, `GraphicsBuffer` i `Object`. Generator kodu źródłowego nie potrafi automatycznie utworzyć ich powiązań. WheelCollider ma między innymi przeciążenia i metody z parametrami `out`, takie jak `GetGroundHit(out WheelHit)`. `RequireComponent` jest atrybutem, więc nie figuruje w wykazie typów. Od tego buildu CCK rozpoznaje go przy sprawdzaniu wymaganych komponentów podczas budowania.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

W ogłoszeniu nie podano `Build ID`, a wpis deweloperów nie zachował się w dosłownym brzmieniu. Opis odtworzono przez porównanie pakietu z WASM.31.

**Zaobserwowane zmiany** obejmują wszystkie różnice między `CCK_4.0.0_Release-WASM.31.unitypackage` a `CCK_4.0.0_Release-WASM.32.unitypackage`.

**Zmiana bazowej wersji CCK z `4.0.0` na `4.0.1`** obejmuje poniższe stałe w `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

Statyczną właściwość `CCK_UNITYPACKAGE_NAME` zastąpiła metoda `GetUnityPackageName(bool isWasm = false)`, która dodaje przyrostek `_WASM` przy wywołaniu z narzędzi WASM i przyrostek `.<PreviewNumber>` dla wydania typu `Preview`. Dzięki temu **kolejny build oznaczony jako testowy** może otrzymać nazwę `CCK_WASM_4.0.1_Preview.1.unitypackage` w miejsce dotychczasowego schematu `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Buildy typu `Release` pozostają przy nazwie `CCK_4.0.0_Release-WASM.<n>.unitypackage`, ponieważ przy `ReleaseType == Release` metoda pomija numer buildu testowego.

**Po przebudowie `WasmSerializer`** uwzględnia sposób, w jaki Unity porównuje obiekty z wartością null. Pola o typie obiektowym są teraz przetwarzane według poniższego kodu.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

Użyta tu instrukcja `return` zmieni się na `continue` w opisanym niżej buildzie WASM.33. W poprzedniej implementacji bezpośrednie rzutowanie na `UnityEngine.Object` i porównanie `obj == null` sprawiały, że serializator bez ostrzeżenia przepuszczał specjalną wartość oznaczającą w Unity obiekt, który został zniszczony, lecz nadal różnił się od null.

**Zmiana struktury `WasmSerializedObject`** obejmuje około 40 wierszy. Odwołania są teraz opakowane, co pokazuje poniższa zmiana w procesorze budowania.

**Przepisywanie odwołań w `WasmBuildProcessor`.** Wpisy tablicy dostępne przez `serializedObject.references[i]` są teraz opakowane i udostępniają właściwość `.Value`. Poniższy fragment pokazuje, jak procesor zapisuje w niej odwołanie.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Po zmianie kod odczytuje odwołanie jako ogólniejszy typ `object`, pobiera identyfikator instancji z rozpoznanego komponentu `WasmBehaviour b` i zapisuje nową wartość przez `.Value`. Środowisko uruchomieniowe, które wczytuje zserializowany obiekt, musi używać `.Value` również przy odczycie.

**Korekta etykiety komponentu `CVRLineRendererHelper` w menu**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Poprawka usuwa pomyłkę z wcześniejszego wydania, w którym pozostawiono etykietę skopiowaną z `CVRLeg`.

Zaktualizowano także plik binarny **`WasmSourceGenerator.dll`**, którego nie da się porównać wiersz po wierszu. Aktualizacja prawdopodobnie dostosowuje generator do nowego opakowania z właściwością `.Value` oraz zmian w serializatorze.

Po ponownym wygenerowaniu plików `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` i `CCK_CVRParameterStreamEditorEntries` zmieniły się ich skróty. Treść pozostała identyczna w każdym wierszu, więc w kodzie nic się nie zmieniło.

Wymagana wersja modułu uruchomieniowego wzrosła tym razem o jeden numer, z `0.0.71` do **`0.0.72`**. Ponownie wygenerowano 127 plików `*Links`, ale żadnego pliku nie dodano ani nie usunięto, więc pakiet nadal zawiera 1138 pozycji.

**[zaobserwowane]** Zakres powiązań API jest taki sam jak w WASM.31, ponieważ nie dodano ani nie usunięto plików `*Links`. [Wykaz powiązań](/wasm/api/bindings-surface/) dla WASM.31 nadal opisuje wszystkie 289 typów.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

Ten build zawiera doraźną poprawkę do WASM.32. Nie podano `Build ID`, a wpis deweloperów nie zachował się w dosłownym brzmieniu.

**Zaobserwowane zmiany** po porównaniu wiersz po wierszu dotyczą dwóch plików.

**Poprawka w `WasmSerializer` polega na zmianie `return` na `continue`.** W WASM.32 obsługa wartości null używała `return` wewnątrz pętli, które serializują kolejne elementy tablic i list.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Instrukcja `return` sprawiała, że pierwszy element listy o wartości null przerywał *całą* serializację, więc żaden dalszy element nie trafiał do zapisu i nie pojawiało się ostrzeżenie. Dane zawierające tablicę z wartością null również zapisywały się tylko do miejsca wystąpienia tej wartości. Instrukcja `continue` pomija wyłącznie bieżący element. **Spośród zmian w .32 i .33 tę użytkownicy odczują najbardziej.** Ten błąd odpowiadał za pozorne znikanie elementów z danych zapisu po aktualizacji do .32.

**`WasmBuildProcessor` serializuje każdy komponent skryptu raz i odszukuje zapisany wynik, gdy go potrzebuje.** Wcześniej poniższe wywołanie odbywało się osobno dla każdego komponentu docelowego.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Po zmianie procesor najpierw wypełnia słownik wynikami serializacji, a następnie pobiera z niego odpowiedni wpis.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Zapisany wynik serializacji każdego komponentu skryptu służy ponownie przy podmianie, co eliminuje powtarzanie pracy i wyklucza rozbieżności między komponentami docelowymi, gdy działanie serializatora zależy od niedeterministycznego stanu.

**[zweryfikowano]** Wymaganą wersją modułu uruchomieniowego **pozostaje `0.0.72`**, ponieważ `WasmBuildUtility` się nie zmienił. Poprawki w WASM.33 dotyczą wyłącznie części edytorowej CCK i działają z dotychczasowym modułem uruchomieniowym.

**[zaobserwowane]** Wykaz powiązań pozostaje aktualny, ponieważ zakres powiązań API jest taki sam jak w WASM.31 i .32.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Build opublikował Exterrata 13 czerwca 2026 r. bez podania jego identyfikatora.

**Wpis deweloperów.** Tym razem poprawka rzeczywiście przywraca prawidłową serializację `UnityEngine.AnimationCurve`. Jest niezgodna wstecznie, więc zbuduj ponownie całą zawartość korzystającą z WASM.

Zmiana obejmuje dwa pliki.

**[zweryfikowano]** **Prawidłowa serializacja odwołań do `AnimationCurve` i `Gradient`.** W `WasmSerializedObject.ReferenceEntry` dodano osobne pola z atrybutem `[SerializeField]` dla `AnimationCurve` i `Gradient` oraz dwie nowe wartości `ReferenceKind`. Wcześniej wartości tych typów trafiały do pola `[SerializeReference]` przeznaczonego na obiekty zarządzane, lecz Unity nie zapisuje ich w ten sposób. Komentarz w kodzie określa to jako „kolejne przypadki brzegowe Unity”. Poprawka usuwa problem pól krzywych i gradientów, które w komponencie `WasmBehaviour` pozostawały puste po uruchomieniu gry.

Wymaganą wersję modułu uruchomieniowego podniesiono z `0.0.72` do **`0.0.73`**.
