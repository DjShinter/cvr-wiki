---
title: "Écriture des paramètres"
description: "Mécanismes d’écriture dans les paramètres de l’Animator des avatars en jeu (OSC, menu AAS, profils, flux de paramètres, pilotes de l’Animator, contacts, capteurs, Lua et WASM) et leurs effets sur la synchronisation."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "28064f39525c"
---

La synchronisation d’une modification de paramètre dépend du mécanisme qui écrit la valeur. La plupart des mécanismes passent par `AvatarAnimatorManager.SetParameter`, qui ignore les paramètres de base et ceux pilotés par une courbe d’animation, et qui alimente le bloc de données AAS sur le client du joueur qui porte l’avatar. Pour l’avatar local, `PlayerSetup.ChangeAnimatorParam` appelle cette méthode et se charge aussi de mettre à jour les menus. Les contacts, les capteurs et les scripts WASM écrivent directement dans l’`Animator` de Unity, de sorte que leurs modifications restent sur le client qui les exécute.

## Mécanismes d’écriture [#mechanisms]

| Mécanisme | Code du jeu | Chemin d’écriture | Synchronisation |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)` accepte les entiers, les nombres flottants et les booléens. Un message sans argument écrit `1.0`. Les valeurs flottantes alimentent aussi le suivi du visage, voir [Suivi du visage par OSC](/avatars/osc-face-tracking/). | oui |
| Menu AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` ou `ChangeAnimatorParam(..., MainMenu)`. | oui |
| Profils | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` appelle `SetParameter` pour chaque valeur enregistrée. | oui |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | La cible `AvatarAnimator` appelle `ChangeAnimatorParam` uniquement sur l’avatar du joueur local. Les autres cibles écrivent dans un `Animator` de Unity, un `CVRVariableBuffer` ou une valeur d’un objet que vous pouvez faire apparaître. Voir [Flux de paramètres](/avatars/parameter-streams/). | uniquement pour la cible `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Sur l’Animator de l’avatar local, il appelle `AvatarAnimatorManager.SetParameter`. Sur tout autre Animator, il appelle directement `Animator.SetFloat`/`SetInteger`/`SetBool`. | sur l’avatar local |
| [Comportement d’état Animator Driver](/cck/state-behaviours/animator-driver) | `ABI.CCK.Components.AnimatorDriver` | Sur l’Animator principal de l’avatar local, les tâches d’entrée et de sortie appellent `PlayerSetup.ChangeAnimatorParam`, comme le menu. Sur les copies distantes, les props et les Animator de monde, elles écrivent directement dans l’Animator. | Oui sur l’Animator principal de l’avatar local, sinon l’écriture reste propre à chaque client. |
| Contacts (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Écrit la valeur de contact avec `Animator.SetFloat`, `SetInteger` ou `SetBool`. | non |
| Capteurs (`Sensor`) | `Koneko.Sensors.Sensor` | Écrit `Distance`, `BoxDistance`, la distance signée, les composantes de rotation et les valeurs de chaque cible avec `Animator.Set*`. | non |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` appelle `ChangeAnimatorParam` sur l’avatar local et `AvatarAnimatorManager.SetParameter` sur les copies distantes (l’écriture reste locale). Voir [AvatarAPI](/lua/api/avatar-api#animator-parameters). | sur l’avatar local |
| WASM | espace de noms `WasmScripting.Bindings.UnityEngine` | Les scripts appellent les méthodes Unity `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` sur les composants Animator auxquels ils ont accès. | non |

La mention « non » indique que la modification reste en dehors du bloc de données AAS. En règle générale, les contacts et les capteurs peuvent s’en passer, puisqu’ils s’exécutent sur chaque client et que chacun calcule sa propre valeur.

## Point d’entrée commun [#the-central-dispatcher]

```csharp
public void ChangeAnimatorParam(string parameterName, float value,
                                ParameterChangeSource source = ParameterChangeSource.Default)
{
    AnimatorManager.SetParameter(parameterName, value);
    if (source != ParameterChangeSource.QuickMenu)
        CVR_MenuManager.Instance.SendAdvancedAvatarUpdate(parameterName, value);
    if (source != ParameterChangeSource.MainMenu)
    {
        ViewManager.Instance.OnAdvancedAvatarUpdate(parameterName, value);
        AvatarSettingsPreview.Instance.OnLocalParameterChanged(parameterName, value);
    }
}
```

`ParameterChangeSource` accepte les valeurs `Default`, `QuickMenu`, `MainMenu` et `OSC`. Son seul rôle est de déterminer quels menus reçoivent la notification, afin qu’un menu ne reçoive pas en retour la modification qu’il vient d’effectuer. L’écriture passe dans tous les cas par `AvatarAnimatorManager.SetParameter`.

## Protection des paramètres en lecture seule [#read-only-protection]

Dans le gestionnaire de l’Animator, `SetParameter(name, value)` écrit la valeur uniquement si le paramètre existe, est valide et autorise l’écriture.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Les paramètres pilotés par une courbe d’animation sont en lecture seule, tout comme les 25 [paramètres de base](/avatars/animator-parameters/). Parmi ces derniers figurent désormais `Swimming`, `AFK` et `IsAnimatorEnabled`. Dans les anciens builds, ceux qui existaient déjà pouvaient être modifiés. Pour renseigner les paramètres de base, le jeu passe par les propriétés typées d’`AvatarAnimatorManager` (par exemple `MovementX = 1f`), qui échappent à cette vérification.

## Effets sur la synchronisation [#sync-side-effects]

`AvatarAnimatorManager` redéfinit les méthodes qui écrivent les nombres flottants, les entiers et les booléens. Une fois la valeur écrite dans l’Animator, le gestionnaire déclenche `OnParameterChangedFloat`/`Int`/`Bool`, dont OSC se sert pour transmettre les nouvelles valeurs. Sur le client du joueur qui porte l’avatar, il met également à jour l’entrée du paramètre dans le bloc de données AAS et la marque comme modifiée. Cette opération n’a lieu que si le paramètre dispose d’un emplacement de synchronisation. Elle exclut les paramètres locaux dont le nom commence par `#`, les déclencheurs, les paramètres hors budget et tous les paramètres d’un avatar sur lequel Advanced Avatar Settings est désactivé. Aucune écriture dans un déclencheur ne touche le bloc de données. La page [Synchronisation AAS](/avatars/aas-bookkeeping/) décrit la structure de synchronisation.

## Écritures de valeurs répétées [#repeated-values-are-skipped]

Le jeu mémorise, pour chaque paramètre, la dernière valeur flottante, entière ou booléenne qu’il a écrite. Jusqu’à ce qu’il réinitialise lui-même l’Animator, par exemple après un remplacement de clip, le jeu ignore toute tentative de réécriture de cette valeur sans vérifier celle que contient l’Animator. Une écriture ignorée ne déclenche aucun événement de modification et ne touche pas au bloc de données AAS. Si un contact, un capteur ou une méthode d’écriture de l’`Animator` appelée depuis Lua modifie le paramètre entre-temps, une tentative de rétablir la valeur précédente avec `SetParameter`, `ChangeAnimatorParam` ou un pilote de l’Animator reste donc sans effet. Les déclencheurs s’activent à chaque écriture. Avant la version 2026.4.0, chaque écriture était transmise à l’Animator.

## Traitement des messages OSC [#osc-dispatch]

`OSCAvatarModule` enregistre une file d’attente par type de valeur. Le traitement associé à chaque file retrouve le paramètre à partir de l’empreinte de son nom, puis appelle `ChangeAnimatorParam` avec `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Les valeurs booléennes sont transmises sous la forme `1` ou `0`. Pour observer les écritures OSC entrantes dans un mod, utilisez les fonctions de rappel statiques `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` et `OnIncomingAvatarNullOSCParameter`.
