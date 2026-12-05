---
title: BufferReader et BufferWriter
description: "WasmScripting.BufferWriter et BufferReader convertissent des valeurs en octets et les relisent pour les messages réseau et les données stockées dans des fichiers."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Pour envoyer un message réseau ou écrire un fichier de sauvegarde, vous devez convertir vos données en octets. `WasmScripting.BufferWriter` écrit des valeurs non managées, des tableaux et des chaînes dans un tampon d’octets extensible. La classe emprunte son tableau à une réserve de tableaux réutilisables. `WasmScripting.BufferReader` est une `ref struct` qui relit les valeurs dans le même ordre. Les deux s’exécutent entièrement dans votre module, sans appel à l’hôte, et une surcharge de `Networking.SendMessage` accepte directement un `BufferWriter`. L’ancien type `BufferReaderWriter` qui réunissait les deux a été supprimé.

## Membres publics

Voici les membres publics de `WasmScripting.BufferWriter` et `WasmScripting.BufferReader`.

```csharp
public class BufferWriter : IDisposable
{
    public BufferWriter(int initialSize = 64);
    public byte[] Buffer { get; }      // the rented array, larger than what you wrote
    public Span<byte> Span { get; }    // bytes 0..Position, what you send
    public int Length { get; }         // capacity of Buffer, not bytes written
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

Pour transmettre les octets, utilisez `writer.Span`. `writer.Buffer` et `writer.Length` correspondent au tableau emprunté et à sa capacité. Le tableau `Buffer` est généralement plus grand que les données écrites.

## Format binaire

Pour relire les données, utilisez exactement les mêmes types dans le même ordre qu’à l’écriture. Chaque type a le format suivant.

| Valeur écrite | Octets |
| --- | --- |
| `T` (non managé) | `sizeof(T)` octets bruts dans l’ordre des octets de l’hôte (petit-boutiste en WASM) |
| `T?` | Indicateur de présence `bool`, suivi de `T` si la valeur est présente |
| `ReadOnlySpan<T>` | Nombre d’octets `int`, suivi des octets bruts |
| `T[]?` | Indicateur de présence `bool`, suivi des données au format du span |
| `string?` | Indicateur de présence `bool`, nombre d’octets `int`, puis les octets encodés (UTF-8 par défaut) |
| `string[]?` | Indicateur de présence `bool`, nombre d’éléments `int`, puis chaque chaîne |
| `WriteRaw` | Les octets seuls, sans préfixe |

Un tableau comporte un indicateur de présence, absent du format des spans. Si vous écrivez un `ReadOnlySpan<T>`, relisez-le comme un `ReadOnlySpan<T>`. Une lecture en `T[]` attendrait cet indicateur.

Toute lecture au-delà de la fin du tampon lève une exception `IndexOutOfRangeException` qui indique la position et le nombre d’octets restants.

## Écrire et envoyer

```csharp
using CVR;
using UnityEngine;
using WasmScripting;

public partial class PositionSync : WasmBehaviour
{
    void SendState(Vector3 position, string status)
    {
        using var w = new BufferWriter(64);
        w.Write((byte)1);                 // message tag
        w.Write(position);                // Vector3 is unmanaged
        w.Write(status);                  // bool + length + UTF-8
        Networking.SendMessage(w, null, SendType.Unreliable);
    }
}
```

`SendMessage(BufferWriter, ...)` transmet `writer.Span`. L’hôte copie les octets depuis la mémoire du module invité pendant l’appel, vous pouvez donc libérer l’objet d’écriture aussitôt après. `Dispose` rend le tableau à `ArrayPool<byte>.Shared`. Cessez d’utiliser l’objet d’écriture après cet appel.

## Lire

```csharp
void Start()
{
    Networking.OnReceiveMessage += OnMessage;
}

void OnMessage(Player sender, Span<byte> bytes)
{
    var r = new BufferReader(bytes);
    r.Read(out byte tag);
    if (tag != 1) return;
    r.Read(out Vector3 position);
    r.Read(out string? status);
    // apply ...
}
```

Comme `BufferReader` est une `ref struct`, vous ne pouvez ni le stocker dans un champ, ni le boxer, ni le conserver au-delà d’un `await` ou d’un `yield`. Créez-le dans le gestionnaire et terminez la lecture sur place. Pour réutiliser les données plus tard, copiez-les dans des champs ordinaires.

## Agrandissement et capacité

L’objet d’écriture commence par emprunter un tableau d’une capacité de `initialSize` octets. Lorsqu’une écriture atteindrait la fin du tampon, il emprunte un tableau deux fois plus grand que la taille nécessaire, y copie le contenu et rend l’ancien tableau. Donnez à `initialSize` la taille habituelle de vos messages pour éviter ces copies.

Limitez la taille de vos messages réseau. L’hôte rejette les messages de plus de 8 113 octets et limite la file d’attente de chaque machine virtuelle à 262 144 octets. Consultez la page [Réseau](../networking.md).

## Stockage de fichiers

`FileStorage.WriteFile(string, Span<byte>)` accepte le même span. Vous pouvez donc aussi utiliser le même objet d’écriture pour écrire un fichier de sauvegarde.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

Consultez la page [Stockage de fichiers](../file-storage.md) pour les autorisations et les quotas.

## Voir aussi

Consultez les pages [Réseau](../networking.md) et [Stockage de fichiers](../file-storage.md). La page [Sérialisation](../serialization.md) traite d’un autre système, celui qui sérialise les champs de l’Inspector.
