---
title: Versions Release 4.0.0
description: Versions WASM du CCK, de 4.0.0 Release-WASM.28 à Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Voici les versions `Release-WASM.N` du CCK 4.0.0. Le changement principal de cette série est la refonte du sérialiseur dans Release-WASM.32.

## 4.0.0-Release-WASM.28

Première version publiée sous le nom `CCK_4.0.0_Release-WASM.28.unitypackage` (sans préfixe `Preview.N`). L’annonce ne précisait ni la branche ni l’identifiant de build.

**Annonce de l’équipe.** Les exceptions devraient être plus faciles à comprendre. Elles sont désormais toutes encapsulées dans une `ScriptException` dont la méthode `ToString` donne plus de détails. La sortie indique le chemin du fichier source, le numéro et le contenu de la ligne en cause, ainsi que le détail de chaque appel dans la pile.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[Vérifié]** La comparaison entre `CCK_4.0.0_Preview.27-WASM.27.unitypackage` et `CCK_4.0.0_Release-WASM.28.unitypackage` montre qu’un seul changement dans le code source du CCK a un effet. Il se trouve dans `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

Le CCK impose simplement la nouvelle version du module d’exécution. Le code qui encapsule les exceptions se trouve dans le module WASM téléchargé automatiquement (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`). La classe `ScriptException` est donc absente du code source du paquet CCK.

Les autres écarts d’empreinte (environ 194 fichiers `*Links`, plus `RegisterLinks.TMPro`) viennent de la régénération des liaisons. Le contenu est identique à WASM.27 ligne par ligne. Seules les métadonnées des fichiers ont changé. WASM.27 et WASM.28 comptent toutes deux 1 135 entrées, sans ajout ni suppression de fichier.

**[Non annoncé]** Le paquet `CCK_4.0.0_Preview.27-WASM.27.unitypackage` a laissé place à `CCK_4.0.0_Release-WASM.28.unitypackage`. L’équipe n’a pas signalé ce changement dans son annonce. C’est la première version archivée sans préfixe `Preview.N`.

## 4.0.0-Release-WASM.29

Publiée par Exterrata le 2026-05-12. La branche et l’identifiant de build ne sont pas indiqués.

**Annonce de l’équipe.** Le traitement des exceptions fonctionne de nouveau dans les projets qui contiennent beaucoup de code.

Ce correctif fait suite à l’introduction de `ScriptException` dans WASM.28. Le nouveau mécanisme d’encapsulation des exceptions échouait avec les gros modules invités.

**[Vérifié]** La comparaison entre `CCK_4.0.0_Release-WASM.28.unitypackage` et `CCK_4.0.0_Release-WASM.29.unitypackage` montre que seul `WasmBuildUtility` a changé.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

**Aucun** fichier `*Links` n’a été régénéré cette fois. L’API exposée par les liaisons est identique octet pour octet à celle de WASM.28. L’empreinte de `AnimatorLinks`, par exemple, est identique. Les deux versions comptent 1 135 entrées, sans ajout ni suppression de fichier. Le correctif se trouve entièrement dans le module d’exécution `0.0.67`, dont le CCK impose la version.

## 4.0.0-Release-WASM.30

Publiée par Exterrata le 2026-05-12, environ trois heures après WASM.29. La branche et l’identifiant de build ne sont pas indiqués.

**Annonce de l’équipe.** Correction de plusieurs problèmes qui affectaient les types mathématiques de Unity.

Ces correctifs concernent les types de `Unity.Mathematics` (`float3`, `quaternion`, etc.), ajoutés au module dans Preview.16-WASM.19. Une régression affectait la conversion de ces types lors des transferts entre le module invité et l’hôte.

**[Vérifié]** La comparaison entre `CCK_4.0.0_Release-WASM.29.unitypackage` et `CCK_4.0.0_Release-WASM.30.unitypackage` donne le même résultat que le passage de .28 à .29. Seul `WasmBuildUtility` change.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Aucune liaison régénérée, aucun fichier ajouté ni supprimé, et 1 135 entrées au total. Le correctif se trouve dans le module d’exécution `0.0.68`.

**[Observé]** Les versions WASM.28, .29 et .30 ne changent que la version du module d’exécution, qui passe de `0.0.66` à `0.0.67`, puis à `0.0.68`. Dans le paquet CCK, la seule modification qui influe sur son fonctionnement est la constante de version. La liste des [liaisons disponibles](/wasm/api/bindings-surface/) pour WASM.28 reste donc valable pour .29 et .30. WASM.31, décrite ci-dessous, est la première version depuis .28 qui modifie les types exposés.

## 4.0.0-Release-WASM.31

Branche `feature_wasm`, identifiant de build **23402374**. Publication par NotAKid.

**Annonce de l’équipe.** Ajout de liaisons pour les types `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` et `UnityEngine.WheelCollider`, ainsi que l’attribut `UnityEngine.RequireComponent`. La redirection des événements Unity gère désormais le cas où la propriété appartient au `Behaviour` ciblé lui-même. En pratique, cela concernait surtout `enabled`. Plusieurs événements non pris en charge restent désormais sans effet au lieu d’être redirigés vers une cible invalide.

**[Vérifié]** La comparaison entre `CCK_4.0.0_Release-WASM.30.unitypackage` et `CCK_4.0.0_Release-WASM.31.unitypackage` fait apparaître **trois nouveaux fichiers**.

| Fichier | Remarques |
| --- | --- |
| `JointSpringLinks` | Généré automatiquement et enregistré par `JointSpringLink.BindFunctions` dans `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Écrit à la main. Il contient aussi les liaisons de `WheelFrictionCurve`. Il n’existe donc pas de fichier distinct pour `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Écrit à la main. Contient les liaisons de la structure renvoyée par `WheelCollider.GetGroundHit`. L’annonce ne la mentionnait pas, mais elle est incluse dans cette version. |

Quatre types sont donc ajoutés aux [liaisons disponibles](/wasm/api/bindings-surface/) (`JointSpring`, `WheelCollider`, `WheelFrictionCurve`, `WheelHit`). Le total passe de 285 à 289.

**Changements dans le code source.** Outre la régénération des liaisons, les modifications concernent `WasmBuildProcessor` (refonte de la redirection des événements), `BindingManager`, `TypeMap` et `WasmAccessManager` (enregistrement et accès pour les nouveaux types et l’attribut `RequireComponent`), ainsi que `RegisterLinks.UnityEngine` et `RegisterLinks.CVR`. Le CCK reçoit aussi un nouveau composant, `ABI.CCK.Components.CVRWheelController` dans `Assembly-CSharp.dll`, qui utilise `WheelFrictionCurve`.

Le générateur de liaisons a régénéré 126 fichiers `*Links` parce que l’insertion de nouveaux types décale leurs identifiants. Aucun fichier n’a été supprimé et le total passe de 1 135 à 1 138 entrées. Le module d’exécution imposé passe de `0.0.68` à **`0.0.71`**. Les versions `0.0.69` et `0.0.70` étaient internes.

**[Observé]** Les liaisons de `WheelCollider` et `WheelHit` sont des adaptateurs **écrits à la main** (`*LinksManual`), comme pour `Debug`, `GameObject`, `GraphicsBuffer` et `Object`. Le générateur de code ne peut pas les créer automatiquement. WheelCollider a notamment des surcharges et des méthodes à paramètre `out`, comme `GetGroundHit(out WheelHit)`. L’attribut `RequireComponent` ne figure pas dans la liste des types utilisables dans les appels. La vérification des dépendances entre composants le reconnaît désormais à la compilation.

## 4.0.0-Release-WASM.32

L’annonce ne donnait aucun `Build ID`. Le texte exact de l’annonce n’a pas été conservé. Cette section reprend les différences entre le paquet et celui de WASM.31.

**Changements observés** lors de la comparaison complète entre `CCK_4.0.0_Release-WASM.31.unitypackage` et `CCK_4.0.0_Release-WASM.32.unitypackage`.

**La version de base du CCK passe de `4.0.0` à `4.0.1`.** Voici le changement dans `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

L’ancienne propriété statique `CCK_UNITYPACKAGE_NAME` est remplacée par la méthode `GetUnityPackageName(bool isWasm = false)`. Elle ajoute le suffixe `_WASM` lorsque les outils WASM l’appellent, et le suffixe `.<PreviewNumber>` pour les versions de type `Preview`. La **prochaine version Preview** pourrait donc s’appeler `CCK_WASM_4.0.1_Preview.1.unitypackage` au lieu de reprendre la forme historique `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Les versions `Release` actuelles conservent la forme `CCK_4.0.0_Release-WASM.<n>.unitypackage`, car le cas `ReleaseType == Release` n’ajoute aucun numéro de Preview.

**Réécriture de `WasmSerializer`** pour respecter les règles de comparaison de Unity avec les valeurs nulles. Les champs de type objet passent désormais par ce code.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

WASM.33 remplace le `return` ci-dessus par `continue`. L’ancienne version convertissait directement la valeur en `UnityEngine.Object` et utilisait `obj == null`. Elle laissait ainsi passer sans avertissement la référence spéciale qui représente un objet Unity détruit et dont la valeur réelle est non nulle.

**Restructuration de `WasmSerializedObject`** (environ 40 lignes de différences). Les références sont désormais encapsulées, comme le montre le changement du processeur de compilation ci-dessous.

**Redirection des références dans `WasmBuildProcessor`.** Le tableau `serializedObject.references[i]` expose désormais des entrées encapsulées qui possèdent une propriété `.Value`. Le code de redirection change comme suit.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Le type de la référence devient `object`. Le code lit l’identifiant d’instance sur le `WasmBehaviour b` résolu et passe par `.Value` pour l’affectation. L’environnement d’exécution qui charge l’objet sérialisé doit lui aussi passer par `.Value` pour lire le champ.

**Correction du libellé de menu de `CVRLineRendererHelper`**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Le libellé provenait d’un copier-coller de `CVRLeg` dans une version précédente.

**`WasmSourceGenerator.dll`** a été mis à jour. Le fichier étant binaire, il est impossible de comparer son contenu ligne par ligne. La mise à jour accompagne probablement l’ajout de la propriété `.Value` et les changements du sérialiseur.

Les fichiers suivants ont des empreintes différentes, mais leur contenu est identique ligne par ligne après régénération. Il s’agit de `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` et `CCK_CVRParameterStreamEditorEntries`.

Le module d’exécution imposé passe de `0.0.71` à **`0.0.72`** en un seul incrément. Le générateur a régénéré 127 fichiers `*Links`. Aucun fichier n’a été ajouté ni retiré. Le total reste à 1 138 entrées.

**[Observé]** L’API exposée est identique à celle de WASM.31. Aucun fichier `*Links` n’a été ajouté ni retiré. La liste des [liaisons disponibles](/wasm/api/bindings-surface/) pour WASM.31 reste valable, avec 289 types.

## 4.0.0-Release-WASM.33

Correctif de WASM.32. Aucun `Build ID` n’a été publié et le texte exact de l’annonce n’a pas été conservé.

**Changements observés** lors de la comparaison ligne par ligne de deux fichiers.

**Correction dans `WasmSerializer` avec le passage de `return` à `continue`.** Pour gérer les valeurs nulles, WASM.32 utilisait `return` dans les boucles de sérialisation des éléments de tableaux et de listes.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Avec `return`, le premier élément nul d’une liste interrompait **toute** la sérialisation. Les éléments suivants n’étaient jamais écrits et aucune erreur n’était signalée. Dans une sauvegarde, un tableau contenant un élément nul était tronqué à cet endroit. Avec `continue`, seul l’élément nul est ignoré. **C’est le changement le plus visible pour les utilisateurs** dans .32 et .33. Ce défaut explique les entrées manquantes dans les sauvegardes après le passage à .32.

**`WasmBuildProcessor` sérialise chaque comportement à l’avance et réutilise le résultat.** Avant le correctif, il exécutait ce code pour chaque cible.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Il utilise maintenant le code suivant.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

Chaque comportement est sérialisé une seule fois et ses données sont réutilisées. Cela évite de répéter le travail et garantit un résultat identique pour toutes les cibles, même si l’état du sérialiseur peut varier d’un appel à l’autre.

**[Vérifié]** Le CCK **conserve le module d’exécution `0.0.72`**. Le code de `WasmBuildUtility` est identique. WASM.33 corrige uniquement l’éditeur du CCK et fonctionne avec le module d’exécution déjà installé.

**[Observé]** L’API exposée est identique à celle de WASM.31 et .32. La liste des liaisons exposées reste valable.

## 4.0.0-Release-WASM.34

Publiée par Exterrata le 2026-06-13, sans identifiant de build.

**Annonce de l’équipe.** La sérialisation de `UnityEngine.AnimationCurve` est bien corrigée cette fois. Ce changement est incompatible et vous devez recompiler tous les contenus WASM.

Deux fichiers ont changé.

**[Vérifié]** **Les références à `AnimationCurve` et à `Gradient` sont désormais sérialisées correctement.** `WasmSerializedObject.ReferenceEntry` reçoit des champs `[SerializeField]` réservés à `AnimationCurve` et à `Gradient`, ainsi que deux nouvelles valeurs de `ReferenceKind`. Auparavant, ces valeurs passaient par le champ d’objet managé `[SerializeReference]`, que Unity ne sait pas utiliser pour stocker ces types. Le commentaire dans le code décrit le problème par « yet more unity edge cases ». Si les champs de courbe ou de dégradé de votre `WasmBehaviour` étaient vides en jeu, ce changement corrige le problème.

Le module d’exécution imposé passe de `0.0.72` à **`0.0.73`**.
