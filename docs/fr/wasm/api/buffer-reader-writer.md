---
title: BufferReader et BufferWriter
description: "BufferWriter et BufferReader codent les valeurs en octets et les relisent pour messages réseau et fichiers de sauvegarde : format binaire exact et erreurs."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "43a646d50921"
---

Les données à transmettre dans un message réseau ou à enregistrer dans un fichier doivent être converties en octets. `WasmScripting.BufferWriter` écrit des nombres, des vecteurs, des tableaux et des chaînes dans un tampon d’octets extensible. `WasmScripting.BufferReader` les relit dans le même ordre. Les deux fonctionnent directement dans le script, sans appel au jeu, et sont donc disponibles dans les scripts de monde, de prop et d’avatar. Une surcharge de `Networking.SendMessage` accepte directement un `BufferWriter`.

## Membres [#members]

```csharp
public class BufferWriter : IDisposable
{
    public BufferWriter(int initialSize = 64);
    public byte[] Buffer { get; }      // the rented array, usually longer than what you wrote
    public Span<byte> Span { get; }    // bytes 0..Position, what you send or save
    public int Length { get; }         // size of Buffer, not the bytes written
    public int Position { get; set; }

    public void Write<T>(T value) where T : unmanaged;
    public void Write<T>(T? value) where T : unmanaged;
    public void Write<T>(ReadOnlySpan<T> value) where T : unmanaged;
    public void Write<T>(T[]? value) where T : unmanaged;
    public void Write(string? value, Encoding? encoding = null);
    public void Write(string[]? value, Encoding? encoding = null);
    public void WriteRaw(ReadOnlySpan<byte> value);
    public void Advance(int byteCount);
    public void Dispose();
}

public ref struct BufferReader
{
    public BufferReader(byte[] data);
    public BufferReader(ReadOnlySpan<byte> data);
    public BufferReader(ReadOnlyMemory<byte> data);
    public ReadOnlySpan<byte> Span { get; }
    public int Length { get; }
    public int Position { get; }
    public int Remaining { get; }
    public bool EndOfMessage { get; }

    public void Read<T>(out T value) where T : unmanaged;
    public void Read<T>(out T? value) where T : unmanaged;
    public void Read<T>(out ReadOnlySpan<T> value) where T : unmanaged;
    public void Read<T>(out T[]? value) where T : unmanaged;
    public void Read(out string? value, Encoding? encoding = null);
    public void Read(out string[]? value, Encoding? encoding = null);
    public void Advance(int byteCount);
}
```

`T` doit être un type non managé : un type numérique, `bool`, `char`, une énumération ou une structure simple comme `Vector3`, `Quaternion` et `Color`. Les références à des objets comme `Player` ou `GameObject` ne peuvent pas être écrites et n’auraient de toute façon aucun sens sur un autre client. Écrivez plutôt un identifiant de l’objet, par exemple `Player.GetNetworkId()`.

Pour transmettre les octets, utilisez `writer.Span`. Évitez `writer.Buffer` et `writer.Length`, car le tampon est emprunté à une réserve partagée et sa taille dépasse généralement celle des données écrites.

## Format binaire [#byte-layout]

Le code d’envoi et celui de lecture doivent utiliser les mêmes types dans le même ordre, car les octets ne contiennent aucune indication sur leur type.

| Valeur écrite | Octets |
| --- | --- |
| `T` (non managé) | `sizeof(T)` octets, dans l’ordre petit-boutiste. Un `bool` occupe 1 octet |
| `T?` | Indicateur de présence `bool`, puis `T` si la valeur est présente |
| `ReadOnlySpan<T>` | Nombre d’octets `int`, puis les octets |
| `T[]?` | Indicateur de présence `bool`, puis les données au format du span |
| `string?` | Indicateur de présence `bool`, nombre d’octets `int`, puis les octets encodés (UTF-8 par défaut, sauf si un autre encodage est fourni) |
| `string[]?` | Indicateur de présence `bool`, nombre d’éléments `int`, puis chaque élément au format `string?` |
| `WriteRaw` | Les octets seuls, sans indicateur ni longueur |

Les spans et les tableaux ont des formats différents : un tableau comporte un indicateur de présence absent du format des spans. Après avoir écrit un `ReadOnlySpan<T>`, relisez-le sous forme de `ReadOnlySpan<T>` et non de `T[]`.

Une lecture qui dépasse la fin du tampon lève une `IndexOutOfRangeException` avec le message `Cannot read 4 byte(s) at position 10; only 2 byte(s) remain.` (les nombres varient selon le cas). Un message provenant d’un autre client peut être plus court que prévu, par exemple après une modification du format. Vérifiez donc `Remaining` avant la lecture, ou placez les lectures dans un bloc `try` et interceptez `Exception` (dans une compilation de débogage, un `catch (IndexOutOfRangeException)` n’intercepte jamais cette erreur, voir [Erreurs qu’un script peut intercepter](index.md#errors-you-can-catch)).

## Envoi et réception [#sending-and-receiving]

Ce script fonctionne dans les mondes, les props et les avatars. Il envoie un message d’état muni d’un marqueur et le relit sur les autres clients :

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PositionSync : WasmBehaviour
{
    const byte StateTag = 1;

    void Start()
    {
        Networking.OnReceiveMessage += OnMessage;
    }

    void SendState(Vector3 position, string status)
    {
        using var w = new BufferWriter(64);
        w.Write(StateTag);            // message tag
        w.Write(position);            // Vector3 is unmanaged
        w.Write(status);              // bool + length + UTF-8
        Networking.SendMessage(w, null, SendType.Unreliable);
    }

    void OnMessage(Player sender, Span<byte> bytes)
    {
        var r = new BufferReader(bytes);
        r.Read(out byte tag);
        if (tag != StateTag) return;
        r.Read(out Vector3 position);
        r.Read(out string status);
        // Copy what you need into fields here: the bytes are only valid during this call.
    }
}
```

`SendMessage(BufferWriter, ...)` envoie `writer.Span`. Le jeu copie les octets pendant l’appel, ce qui permet de libérer l’objet d’écriture dès le retour de la méthode. `Dispose` rend le tableau à la réserve partagée et supprime la référence que l’objet d’écriture conserve vers ce tableau. N’utilisez plus cet objet après l’appel.

`BufferReader` est une `ref struct`. Il ne peut donc pas être stocké dans un champ, converti en objet par boxing ou conservé au-delà d’un `await`. Créez-le dans le gestionnaire, terminez la lecture dans celui-ci et copiez les données utiles dans des champs ordinaires. Le span du message lui-même reste valide uniquement pendant l’exécution du gestionnaire.

## Agrandissement, retour en arrière et réservation d’octets [#growing-rewinding-and-reserving]

L’objet d’écriture dispose au départ d’un tableau d’au moins `initialSize` octets. Lorsqu’une écriture doit atteindre la fin du tableau, il emprunte un nouveau tableau deux fois plus grand que la taille nécessaire, y copie les données et rend l’ancien. Indiquez la taille habituelle des messages dans `initialSize` pour éviter ces copies.

Modifier `Position` déplace le point de la prochaine écriture. Comme `Span` s’arrête toujours à `Position`, revenir en arrière réduit la taille des données envoyées. `Advance(int byteCount)` saute des octets sans les effacer. La réserve peut fournir un tableau qui contient d’anciennes données. Remplissez donc les octets laissés de côté, par exemple en y inscrivant une longueur une fois celle-ci connue.

Limitez la taille des messages réseau. Le jeu ignore sans erreur tout message de plus de 8 113 octets et tout message qui ferait dépasser 262 144 octets à la file d’attente d’envoi (voir [Réseau](../networking.md)).

## Enregistrement de fichiers [#saving-files]

`FileStorage.WriteFile(string, Span<byte>)` accepte le même span. L’objet d’écriture convient donc aussi aux fichiers de sauvegarde d’un monde :

```csharp
using System;
using CVR;
using UnityEngine;
using WasmScripting;

public partial class SaveGame : WasmBehaviour
{
    const int SaveVersion = 1;
    public int[] highScores = new int[10];

    void Save()
    {
        using var w = new BufferWriter(256);
        w.Write(SaveVersion);
        w.Write(highScores);                      // int[]: has-value flag, byte count, bytes
        FileStorage.WriteFile("save.bin", w.Span);
    }

    void Load()
    {
        if (!FileStorage.FileExists("save.bin")) return;
        CVRFile file = FileStorage.ReadFile("save.bin");
        var r = new BufferReader(file.Bytes);
        r.Read(out int version);
        if (version != SaveVersion) return;
        r.Read(out int[] scores);
        if (scores != null) highScores = scores;
    }
}
```

Écrivez d’abord un numéro de version, comme dans cet exemple, pour qu’une version ultérieure du monde puisse encore lire les anciennes sauvegardes. Le joueur doit autoriser le stockage de fichiers pour que ces opérations fonctionnent. Dans la version actuelle du jeu, le premier appel à `WriteFile` avec un nouveau nom nécessite aussi `FileStorageReadRawFiles`. Consultez [Stockage de fichiers](../file-storage.md) pour les autorisations et les quotas.

## Pages associées [#related]

Voir [Réseau](../networking.md) et [Stockage de fichiers](../file-storage.md). La page [Sérialisation](../serialization.md) décrit le système distinct qui gère les champs de l’Inspector.
