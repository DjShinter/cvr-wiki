---
title: "Écriture des paramètres"
description: "Tous les mécanismes qui écrivent dans les paramètres d’Animator des avatars en jeu (OSC, menu AAS, profils, flux de paramètres, pilotes d’Animator, contacts, capteurs, Lua et WASM) et ceux qui synchronisent les valeurs."
tags: [avatars, animator, runtime, scripting]
source: "ABI_RC.Core.Player.PlayerSetup (Assembly-CSharp.dll)"
sourceHash: "5d923478d984"
---

Vous pouvez écrire dans les paramètres d’un avatar de plusieurs façons. La synchronisation dépend du mécanisme utilisé. La plupart passent par `AvatarAnimatorManager.SetParameter`, qui ignore les paramètres de base et ceux pilotés par une courbe. Sur le client du joueur qui porte l’avatar, cette méthode alimente le bloc de données AAS. Pour l’avatar local, `PlayerSetup.ChangeAnimatorParam` appelle cette méthode et met aussi les menus à jour. Les écritures qui passent directement par l’`Animator` de Unity (contacts, capteurs, WASM) modifient uniquement l’Animator sur le client qui les exécute.

## Mécanismes d’écriture

| Mécanisme | Code du jeu | Chemin d’écriture | Synchronisation |
| --- | --- | --- | --- |
| OSC `/avatar/parameters/<name>` | `ABI_RC.Systems.OSC.Modules.OSCAvatarModule` | `ChangeAnimatorParam(..., OSC)` accepte les entiers, les nombres flottants et les booléens. Un message sans argument écrit `1.0`. Les valeurs flottantes alimentent aussi le suivi du visage, voir [Suivi du visage par OSC](/avatars/osc-face-tracking/). | oui |
| Menu AAS | `ABI_RC.Core.InteractionSystem.CVR_MenuManager` (Quick Menu), `ABI_RC.Core.InteractionSystem.ViewManager` (Main Menu) | `ChangeAnimatorParam(..., QuickMenu)` ou `ChangeAnimatorParam(..., MainMenu)`. | oui |
| Profils | `ABI_RC.Core.Util.AnimatorManager.AvatarAnimatorManager` | `ApplyAdvancedSettingsFileProfile` appelle `SetParameter` pour chaque valeur enregistrée. | oui |
| `CVRParameterStream` | `ABI.CCK.Components.CVRParameterStreamEntry` | La cible `AvatarAnimator` appelle `ChangeAnimatorParam` uniquement sur l’avatar du joueur local. Les autres cibles écrivent dans un `Animator` de Unity, un `CVRVariableBuffer` ou une valeur d’un objet que vous pouvez faire apparaître. Voir [Flux de paramètres](/avatars/parameter-streams/). | uniquement pour la cible `AvatarAnimator` |
| `CVRAnimatorDriver` | `ABI.CCK.Components.CVRAnimatorDriver` | Sur l’Animator de l’avatar local, il appelle `AvatarAnimatorManager.SetParameter`. Sur tout autre Animator, il appelle directement `Animator.SetFloat`/`SetInteger`/`SetBool`. | sur l’avatar local |
| Contacts (`ContactAnimator`) | `NAK.Contacts.ContactAnimator` | Écrit la valeur de contact avec `Animator.SetFloat`, `SetInteger` ou `SetBool`. | non |
| Capteurs (`Sensor`) | `Koneko.Sensors.Sensor` | Écrit `Distance`, `BoxDistance`, la distance signée, les composantes de rotation et les valeurs de chaque cible avec `Animator.Set*`. | non |
| Lua | `ABI_RC.API.Avatar` | `Avatar.SetParameter` appelle `ChangeAnimatorParam` sur l’avatar local et `AvatarAnimatorManager.SetParameter` sur les copies distantes (l’écriture reste locale). Voir [AvatarAPI](/lua/api/avatar-api#animator-parameters). | sur l’avatar local |
| WASM | espace de noms `WasmScripting.Bindings.UnityEngine` | Les scripts appellent les méthodes Unity `Animator.SetBool`/`SetFloat`/`SetInteger`/`SetTrigger` sur les composants Animator auxquels ils ont accès. | non |

« Non » signifie que l’écriture ne passe pas par le bloc de données AAS. En général, cela convient aux contacts et aux capteurs, car ils s’exécutent sur chaque client, qui calcule sa propre valeur.

## Point d’entrée commun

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

`ParameterChangeSource` peut valoir `Default`, `QuickMenu`, `MainMenu` ou `OSC`. Cette valeur détermine uniquement quels menus sont avertis du changement. Cela évite de renvoyer au menu une modification qu’il vient d’effectuer. L’écriture elle-même passe toujours par `AvatarAnimatorManager.SetParameter`.

## Protection des paramètres en lecture seule

Dans le gestionnaire d’Animator, `SetParameter(name, value)` écrit seulement si le paramètre existe, est valide et est modifiable.

```csharp
if (Parameters.TryGetValue(name, out var p) && p.isValid && !p.IsReadOnly)
{
    ParameterChanged = true;
    SetParameter_Internal(p, value);
}
```

Un paramètre est en lecture seule s’il est piloté par une courbe d’animation ou s’il fait partie des 25 [paramètres de base](/avatars/animator-parameters/). Ceux-ci comprennent désormais `Swimming`, `AFK` et `IsAnimatorEnabled`, que les versions précédentes du jeu laissaient modifiables. Le jeu écrit les paramètres de base via les propriétés typées d’`AvatarAnimatorManager` (par exemple `MovementX = 1f`), qui contournent cette vérification.

## Effets sur la synchronisation

`AvatarAnimatorManager` redéfinit les méthodes d’écriture des nombres flottants, des entiers et des booléens. Après avoir écrit dans l’Animator, il déclenche `OnParameterChangedFloat`/`Int`/`Bool`, qu’OSC utilise pour envoyer les valeurs sortantes. Sur le client du joueur qui porte l’avatar, il met aussi à jour l’emplacement du paramètre dans le bloc de données AAS et le marque comme modifié. Cette étape est omise pour les paramètres sans emplacement de synchronisation, dont les paramètres locaux préfixés par `#`, les déclencheurs, les paramètres qui dépassent le budget et tous les paramètres d’un avatar sur lequel Advanced Avatar Settings est désactivé. Les déclencheurs ne modifient jamais le bloc de données. Voir [Synchronisation AAS](/avatars/aas-bookkeeping/) pour la structure du bloc.

:::note[Coming in public-nightly]
Depuis la version 27075534 (2026-12-02), le jeu mémorise la dernière valeur flottante, entière ou booléenne qu’il a écrite pour chaque paramètre. Il ignore toute réécriture de cette même valeur sans consulter la valeur actuelle dans l’Animator, jusqu’à ce qu’il réinitialise lui-même l’Animator, par exemple après le remplacement d’un clip. Si un contact, un capteur ou une méthode d’écriture de l’`Animator` appelée depuis Lua modifie l’Animator entre-temps, réécrire l’ancienne valeur avec `SetParameter`, `ChangeAnimatorParam` ou un pilote d’Animator reste sans effet. Les déclencheurs font exception et s’activent à chaque écriture.
:::

## Traitement des messages OSC

`OSCAvatarModule` enregistre une file d’attente par type de valeur. Chaque file retrouve le paramètre à partir de l’empreinte de son nom et appelle `ChangeAnimatorParam` avec `ParameterChangeSource.OSC`.

```csharp
_avatarFloatParamQueue = OSCJobSystem.RegisterQueue(8192, payload =>
{
    if (AvatarAnimatorManager.ParametersHash.TryGetValue(payload.NameHash, out var p))
        PlayerSetup.Instance.ChangeAnimatorParam(p.name, payload.FloatValue, PlayerSetup.ParameterChangeSource.OSC);
});
```

Les booléens sont envoyés sous la forme `1` ou `0`. Pour observer les écritures OSC entrantes depuis un mod, utilisez les rappels statiques `OnIncomingAvatarFloatOSCParameter`, `OnIncomingAvatarIntOSCParameter`, `OnIncomingAvatarBoolOSCParameter` et `OnIncomingAvatarNullOSCParameter`.
