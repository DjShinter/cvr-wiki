---
title: Builds Release du CCK 4.0.0
description: Historique des builds WASM du CCK, de 4.0.0 Release-WASM.28 à Release-WASM.34.
tags: [wasm, changelog, history]
sourceHash: "e03ccdc838fc"
---

Cette série couvre les builds `Release-WASM.N` du CCK 4.0.0. La refonte du sérialiseur dans Release-WASM.32 en constitue le changement principal.

## 4.0.0-Release-WASM.28 [#400-release-wasm28]

C’est le premier build publié sous le nom `CCK_4.0.0_Release-WASM.28.unitypackage`, avec l’abandon du préfixe `Preview.N`. L’annonce ne précisait ni la branche ni l’identifiant de build.

**Annonce de l’équipe.** Les exceptions devraient être plus lisibles, puisque chacune est désormais encapsulée dans une `ScriptException` dont la méthode `ToString` fournit davantage de détails. La trace de la pile d’appels indique, pour chaque appel, le chemin du fichier source, le numéro de ligne et le contenu de la ligne en cause.

```text
KeyNotFoundException: Given key was not present in the dictionary
  at Namespace.Script.DoUpdate (C:/Projects/Game/Assets/Script.cs:45)
    'int value = dict[key];'
  at Namespace.Script.Update (C:/Projects/Game/Assets/Script.cs:23)
    'DoUpdate();'
```

**[Vérifié]** Entre `CCK_4.0.0_Preview.27-WASM.27.unitypackage` et `CCK_4.0.0_Release-WASM.28.unitypackage`, la seule modification significative du code source du CCK se trouve dans `WasmBuildUtility`.

```diff
- private const string CCKWasmModuleVersion = "0.0.65";
+ private const string CCKWasmModuleVersion = "0.0.66";
```

Le CCK se borne à fixer la nouvelle version du module d’exécution. L’encapsulation des exceptions se fait dans le module WASM téléchargé automatiquement (`%LOCALAPPDATA%/ChilloutVR/CVRBuildTools/`), ce qui explique l’absence de `ScriptException` dans le code source du paquet CCK.

Les autres écarts d’empreinte, qui touchent environ 194 fichiers `*Links` ainsi que `RegisterLinks.TMPro`, proviennent de la régénération des liaisons. Le contenu de ces fichiers est identique ligne par ligne à celui de WASM.27, puisque seules les métadonnées ont changé. Le paquet contient toujours 1 135 entrées, sans ajout ni suppression de fichier.

**[Non annoncé]** Le nom du paquet passe de `CCK_4.0.0_Preview.27-WASM.27.unitypackage` à `CCK_4.0.0_Release-WASM.28.unitypackage`. L’annonce ne relève pas cette modification, qui fait de WASM.28 le premier build archivé sans préfixe `Preview.N`.

## 4.0.0-Release-WASM.29 [#400-release-wasm29]

Exterrata a annoncé ce build le 12 mai 2026 sans préciser la branche ni l’identifiant de build.

**Annonce de l’équipe.** Le traitement des exceptions fonctionne de nouveau même lorsqu’un projet contient beaucoup de code.

Ce correctif prolonge le travail sur `ScriptException` amorcé dans WASM.28, où le nouveau mécanisme d’encapsulation des exceptions échouait avec les modules invités volumineux.

**[Vérifié]** Entre `CCK_4.0.0_Release-WASM.28.unitypackage` et `CCK_4.0.0_Release-WASM.29.unitypackage`, seul le fichier qui contient `WasmBuildUtility` a changé.

```diff
- private const string CCKWasmModuleVersion = "0.0.66";
+ private const string CCKWasmModuleVersion = "0.0.67";
```

Cette fois, aucun fichier `*Links` n’a été régénéré. Les liaisons sont identiques à celles de WASM.28 octet pour octet, comme le montre par exemple l’empreinte inchangée de `AnimatorLinks`. Les deux paquets comptent 1 135 entrées, sans ajout ni suppression. Le correctif se trouve entièrement dans le module d’exécution `0.0.67`, dont le CCK fixe la version.

## 4.0.0-Release-WASM.30 [#400-release-wasm30]

Exterrata a annoncé ce build le 12 mai 2026, environ trois heures après WASM.29, sans préciser la branche ni l’identifiant de build.

**Annonce de l’équipe.** Plusieurs dysfonctionnements affectant les types mathématiques de Unity ont été corrigés.

Les types de `Unity.Mathematics` (`float3`, `quaternion`, etc.) sont présents dans le module depuis Preview.16-WASM.19, mais une régression perturbait leur conversion lors des échanges entre le module invité et l’hôte.

**[Vérifié]** La comparaison entre `CCK_4.0.0_Release-WASM.29.unitypackage` et `CCK_4.0.0_Release-WASM.30.unitypackage` donne le même résultat que le passage de .28 à .29, puisque seul `WasmBuildUtility` a changé.

```diff
- private const string CCKWasmModuleVersion = "0.0.67";
+ private const string CCKWasmModuleVersion = "0.0.68";
```

Aucune liaison n’a été régénérée et le paquet compte toujours 1 135 entrées, sans ajout ni suppression. Le module d’exécution `0.0.68` contient le correctif.

**[Observé]** Dans WASM.28, .29 et .30, seul le numéro de version fixé pour le module d’exécution change. Il passe de `0.0.66` à `0.0.67`, puis à `0.0.68`. Le code du paquet CCK garde le même comportement hormis cette ligne, si bien que la liste des [liaisons disponibles](/wasm/api/bindings-surface/) établie pour WASM.28 vaut aussi pour .29 et .30. WASM.31, décrit ci-dessous, est le premier build depuis .28 qui modifie cette liste.

## 4.0.0-Release-WASM.31 [#400-release-wasm31]

NotAKid a annoncé ce build pour la branche `feature_wasm`, avec l’identifiant **23402374**.

**Annonce de l’équipe.** Des liaisons ont été ajoutées pour les types `UnityEngine.JointSpring`, `UnityEngine.WheelFrictionCurve` et `UnityEngine.WheelCollider` ainsi que pour l’attribut `UnityEngine.RequireComponent`. La redirection des événements Unity fonctionne désormais quand la propriété visée appartient au `Behaviour` cible lui-même, un cas qui concernait surtout `enabled`. Plusieurs événements non pris en charge restent désormais sans effet, ce qui évite les redirections qui les laissaient dans un état invalide.

**[Vérifié]** La comparaison entre `CCK_4.0.0_Release-WASM.30.unitypackage` et `CCK_4.0.0_Release-WASM.31.unitypackage` fait ressortir les **trois ajouts** du tableau.

| Fichier | Remarques |
| --- | --- |
| `JointSpringLinks` | Généré automatiquement et enregistré par `JointSpringLink.BindFunctions` dans `RegisterLinks.UnityEngine`. |
| `WheelColliderLinksManual` | Écrit à la main. Il contient aussi les liaisons de `WheelFrictionCurve`. Il n’existe donc pas de fichier distinct pour `WheelFrictionCurve`. |
| `WheelHitLinksManual` | Écrit à la main. Contient les liaisons de la structure renvoyée par `WheelCollider.GetGroundHit`. L’annonce ne la mentionnait pas, mais elle est incluse dans cette version. |

La liste des [liaisons disponibles](/wasm/api/bindings-surface/) gagne ainsi quatre types (`JointSpring`, `WheelCollider`, `WheelFrictionCurve` et `WheelHit`), ce qui porte le total de 285 à 289.

**Changements dans le code source.** En plus de régénérer les liaisons, le CCK revoit la redirection des événements dans `WasmBuildProcessor`. Les changements apportés à `BindingManager`, `TypeMap` et `WasmAccessManager` concernent l’enregistrement et les contrôles d’accès pour les nouveaux types et l’attribut `RequireComponent`. Le code de `RegisterLinks.UnityEngine` et de `RegisterLinks.CVR` a également changé. Le CCK ajoute `ABI.CCK.Components.CVRWheelController` dans `Assembly-CSharp.dll`, un composant qui utilise `WheelFrictionCurve`.

Comme l’insertion de types décale leurs identifiants, le générateur de liaisons a régénéré 126 fichiers `*Links`. Le total passe de 1 135 à 1 138 entrées sans suppression de fichier. La version du module d’exécution fixée par le CCK passe de `0.0.68` à **`0.0.71`**. Les builds `0.0.69` et `0.0.70` correspondaient à des itérations internes.

**[Observé]** Les liaisons de `WheelCollider` et `WheelHit` reposent sur des adaptateurs écrits à la main (`*LinksManual`), comme celles de `Debug`, `GameObject`, `GraphicsBuffer` et `Object`. Le générateur de code ne sait pas produire ces liaisons automatiquement. WheelCollider comporte notamment des surcharges et des méthodes à paramètre `out`, comme `GetGroundHit(out WheelHit)`. En tant qu’attribut, `RequireComponent` est absent de la liste des types utilisables dans les appels, mais le CCK en tient désormais compte lorsqu’il valide les dépendances entre composants à la compilation.

## 4.0.0-Release-WASM.32 [#400-release-wasm32]

La comparaison avec le paquet de WASM.31 permet de reconstituer les changements, puisque l’annonce ne précisait aucun `Build ID` et que son texte exact n’a pas été conservé.

**Changements observés** à l’issue de la comparaison complète entre `CCK_4.0.0_Release-WASM.31.unitypackage` et `CCK_4.0.0_Release-WASM.32.unitypackage`.

**Version de base du CCK.** Le passage de `4.0.0` à `4.0.1` apparaît dans `CVRCommon`.

```diff
- public const string BaseVersion = "4.0.0";
- public const string ReleaseType = ReleaseTypes.Release /*+ ".26"*/;
+ public const string BaseVersion = "4.0.1";
+ public const string ReleaseType = ReleaseTypes.Release;
+ public const int PreviewNumber = 1;
```

L’ancienne propriété statique `CCK_UNITYPACKAGE_NAME` cède la place à la méthode `GetUnityPackageName(bool isWasm = false)`. Elle ajoute le suffixe `_WASM` lorsqu’elle est appelée par les outils WASM, ainsi que le suffixe `.<PreviewNumber>` pour les versions de type `Preview`. Le prochain build en préversion pourrait donc porter le nom `CCK_WASM_4.0.1_Preview.1.unitypackage`, qui succéderait au format historique `CCK_4.0.0_Preview.N-WASM.M.unitypackage`. Les builds actuels de type `Release` conservent le format `CCK_4.0.0_Release-WASM.<n>.unitypackage`, puisque le cas `ReleaseType == Release` omet le numéro de préversion.

**Réécriture de `WasmSerializer`.** Les champs de type objet sont désormais sérialisés selon les règles de comparaison de Unity avec une valeur nulle, comme le montre le code ci-dessous.

```csharp
bool isNull = obj is UnityEngine.Object unityObj ? unityObj == null : obj == null;
data.AddRange(BitConverter.GetBytes(isNull));
if (isNull) return;
```

WASM.33 remplace ce `return` par `continue`. L’implémentation précédente convertissait directement la référence en `UnityEngine.Object` avant d’évaluer `obj == null`, ce qui laissait passer sans avertissement la référence spéciale qu’Unity conserve pour un objet détruit et dont la valeur réelle est non nulle.

**Restructuration de `WasmSerializedObject`.** Le changement porte sur une quarantaine de lignes et introduit l’encapsulation des références, visible dans la modification du processeur de compilation ci-dessous.

**Redirection des références dans `WasmBuildProcessor`.** Les éléments du tableau, accessibles par `serializedObject.references[i]`, encapsulent désormais leurs références, que la propriété `.Value` permet de lire et d’écrire.

```diff
- Object reference = serializedObject.references[i];
- if (reference is WasmBehaviour && replacementMap.TryGetValue(reference.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
-     serializedObject.references[i] = runtimeBehaviour.Item2;
+ object reference = serializedObject.references[i].Value;
+ if (reference is WasmBehaviour b && replacementMap.TryGetValue(b.GetInstanceID(), out (Type, WasmRuntimeBehaviour) runtimeBehaviour))
+     serializedObject.references[i].Value = runtimeBehaviour.Item2;
```

Le type de la variable qui reçoit la référence est élargi à `object`, tandis que l’identifiant d’instance provient du `WasmBehaviour b` obtenu lors de la vérification du type. L’affectation passe par `.Value`. L’environnement d’exécution qui charge ensuite l’objet sérialisé doit lui aussi passer par `.Value` pour lire la référence.

**Libellé de menu de `CVRLineRendererHelper` corrigé.**

```diff
- [AddComponentMenu("ChilloutVR/CVR Leg")]
+ [AddComponentMenu("ChilloutVR/CVR Line Renderer Helper")]
```

Le libellé erroné provenait d’un copier-coller de `CVRLeg` dans une version antérieure.

**Générateur de code source.** Le fichier binaire `WasmSourceGenerator.dll` a été mis à jour. Une comparaison textuelle est impossible, mais la mise à jour accompagne probablement l’introduction de l’enveloppe accessible par `.Value` et les changements du sérialiseur.

La régénération a modifié les empreintes sans changer une ligne de code dans `RegisterLinks.UnityEngine`, `RegisterLinks.CVR`, `TypeMap`, `WheelColliderLinksManual`, `WheelHitLinksManual`, `CVRParameterStream` et `CCK_CVRParameterStreamEditorEntries`.

La version du module d’exécution fixée par le CCK avance d’un seul incrément, de `0.0.71` à **`0.0.72`**. La régénération touche 127 fichiers `*Links` et le paquet compte toujours 1 138 entrées, sans ajout ni suppression.

**[Observé]** Les mêmes liaisons sont exposées que dans WASM.31, sans ajout ni suppression de fichier `*Links`. La liste des [liaisons disponibles](/wasm/api/bindings-surface/) pour WASM.31 reste donc valable avec ses 289 types.

## 4.0.0-Release-WASM.33 [#400-release-wasm33]

Ce correctif s’applique à WASM.32. Aucun `Build ID` n’a été publié et le texte exact de l’annonce de l’équipe n’a pas été conservé.

**Changements observés** dans les deux fichiers modifiés, comparés ligne par ligne.

**Correction dans `WasmSerializer`.** Le passage de `return` à `continue` corrige le traitement des valeurs nulles. Dans WASM.32, les boucles qui sérialisent les éléments des tableaux et des listes utilisaient `return` dans ce cas.

```diff
- if (isNull) return;
- if (element == null) return;
+ if (isNull) continue;
+ if (element == null) continue;
```

Avec `return`, le premier élément nul d’une liste interrompait **toute** la sérialisation, si bien que les éléments suivants n’étaient jamais écrits et qu’aucune erreur n’était signalée. Les tableaux sauvegardés étaient eux aussi tronqués à la première valeur nulle. Avec `continue`, le sérialiseur ignore uniquement l’élément nul. C’est le changement le plus visible pour les utilisateurs entre .32 et .33, car ce défaut explique les entrées manquantes après le passage à .32.

**Sérialisation des comportements dans `WasmBuildProcessor`.** Avant le correctif, le processeur exécutait le code ci-dessous pour chaque cible.

```csharp
// Pass eventContext to serializer
dst.serializationData = WasmSerializer.SerializeBehaviour(src as IWasmSerialized, eventContext);
```

Le processeur prépare désormais les résultats en amont et les relit pour chaque cible.

```csharp
Dictionary<int, WasmSerializedObject> serializedData = new();
foreach (WasmBehaviour behaviour in GetAllComponents<WasmBehaviour>())
    serializedData[behaviour.GetInstanceID()] = WasmSerializer.SerializeBehaviour(behaviour as IWasmSerialized, eventContext);
...
dst.serializationData = serializedData[src.GetInstanceID()];
```

En sérialisant chaque comportement une seule fois et en réutilisant le résultat, le processeur évite le travail redondant et garantit des données identiques pour toutes les cibles, même si l’état du sérialiseur varie d’un appel à l’autre.

**[Vérifié]** La version du module d’exécution reste fixée à `0.0.72` dans `WasmBuildUtility`, dont le code n’a pas changé. WASM.33 corrige uniquement le CCK côté éditeur, si bien que le module d’exécution existant suffit pour utiliser les correctifs.

**[Observé]** Les liaisons exposées restent les mêmes que dans WASM.31 et .32, de sorte que le relevé des liaisons disponibles reste valable.

## 4.0.0-Release-WASM.34 [#400-release-wasm34]

Exterrata a annoncé ce build le 13 juin 2026 sans préciser l’identifiant de build.

**Annonce de l’équipe.** Cette fois, le correctif rétablit bien la sérialisation de `UnityEngine.AnimationCurve`. Ce changement incompatible exige de recompiler tous les contenus WASM.

Le correctif porte sur deux fichiers.

**[Vérifié]** Les références à `AnimationCurve` et à `Gradient` sont désormais sérialisées correctement. `WasmSerializedObject.ReferenceEntry` reçoit des champs `[SerializeField]` propres aux types `AnimationCurve` et `Gradient`, ainsi que deux nouvelles valeurs de `ReferenceKind`. Auparavant, ces valeurs aboutissaient au champ d’objet managé `[SerializeReference]`, avec lequel Unity ne sait pas stocker ces types. Le commentaire dans le code évoque « encore des cas particuliers de Unity ». Le correctif concerne les champs de courbe ou de dégradé d’un `WasmBehaviour` qui se retrouvaient vides en jeu.

La version du module d’exécution fixée par le CCK passe de `0.0.72` à **`0.0.73`**.
