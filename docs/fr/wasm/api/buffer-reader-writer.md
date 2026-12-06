---
title: BufferReader et BufferWriter
description: "WasmScripting.BufferWriter et BufferReader servent à écrire et à relire les données binaires échangées par message réseau ou stockées dans des fichiers."
tags: [wasm, api, serialization, networking]
source: "WasmScripting.BufferWriter (Assembly-CSharp.dll)"
sourceHash: "68aa9c2177d7"
---

Les données d’un message réseau ou d’un fichier de sauvegarde doivent d’abord être converties en octets. Pour écrire les valeurs non managées, les tableaux et les chaînes dans un tampon d’octets extensible, la classe `WasmScripting.BufferWriter` emprunte des tableaux à une réserve. Le type `WasmScripting.BufferReader` est une `ref struct` qui relit les valeurs dans leur ordre d’écriture.

La lecture et l’écriture s’effectuent entièrement dans le module invité, sans appel à l’hôte, et une surcharge de `Networking.SendMessage` accepte directement un `BufferWriter`. L’ancien type `BufferReaderWriter`, qui réunissait les deux opérations, a été supprimé.

## Membres publics [#shape]

Les signatures ci-dessous sont celles des membres publics de `WasmScripting.BufferWriter` et de `WasmScripting.BufferReader`.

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

Pour transmettre les seuls octets écrits, utilisez `writer.Span`. La propriété `writer.Buffer` expose le tableau emprunté, dont `writer.Length` indique la capacité. Le tableau `Buffer` est généralement plus grand que nécessaire pour contenir les octets écrits.

## Format binaire [#wire-format]

Le format binaire dépend du type de la valeur écrite. Le code qui reçoit les données doit donc les relire avec exactement les mêmes types et dans le même ordre que le code qui les envoie.

| Valeur écrite | Octets |
| --- | --- |
| `T` (non managé) | `sizeof(T)` octets bruts dans l’ordre des octets de l’hôte (petit-boutiste en WASM) |
| `T?` | Indicateur de présence `bool`, suivi de `T` si la valeur est présente |
| `ReadOnlySpan<T>` | Nombre d’octets `int`, suivi des octets bruts |
| `T[]?` | Indicateur de présence `bool`, suivi des données au format du span |
| `string?` | Indicateur de présence `bool`, nombre d’octets `int`, puis les octets encodés (UTF-8 par défaut) |
| `string[]?` | Indicateur de présence `bool`, nombre d’éléments `int`, puis chaque chaîne |
| `WriteRaw` | Les octets seuls, sans préfixe |

Le format d’un tableau comporte un indicateur de présence que celui d’un span omet. Relisez donc un `ReadOnlySpan<T>` sous la forme d’un `ReadOnlySpan<T>`, car une lecture en `T[]` s’attendrait à trouver cet indicateur.

Si une lecture dépasse la fin du tampon, elle lève une exception `IndexOutOfRangeException` qui précise la position de lecture et le nombre d’octets restants.

## Écriture et envoi [#writing-and-sending]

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

`SendMessage(BufferWriter, ...)` transmet `writer.Span`. Comme l’hôte copie les octets depuis la mémoire du module invité pendant l’appel, l’objet d’écriture peut être libéré dès le retour de la fonction. `Dispose` rend le tableau à `ArrayPool<byte>.Shared`, ce qui interdit toute utilisation ultérieure de l’objet d’écriture.

## Lecture [#reading]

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

Comme `BufferReader` est une `ref struct`, le langage interdit de stocker le lecteur dans un champ, de le convertir en objet par boxing ou de le conserver au-delà d’un `await` ou d’un `yield`. Créez le lecteur dans le gestionnaire et terminez la lecture avant d’en sortir. Si les données doivent servir plus tard, copiez-les dans des champs ordinaires.

## Capacité et redimensionnement du tampon [#growth-and-capacity]

À sa création, l’objet d’écriture emprunte un tableau dont la capacité est de `initialSize` octets. Si une écriture doit atteindre la fin du tampon, l’objet emprunte un nouveau tableau d’une capacité égale au double de la taille nécessaire, y copie le contenu, puis rend l’ancien tableau. Indiquez dans `initialSize` la taille d’un message type pour éviter ces copies.

Limitez la taille des messages réseau, car l’hôte rejette tout message de plus de 8 113 octets et plafonne la file d’attente de chaque machine virtuelle à 262 144 octets. La page [Réseau](../networking.md) détaille ces limites.

## Stockage de fichiers [#file-storage]

Comme `FileStorage.WriteFile(string, Span<byte>)` accepte le même span, l’objet d’écriture convient aussi aux fichiers de sauvegarde.

```csharp
using var w = new BufferWriter(256);
w.Write(saveVersion);
w.Write(highScores);                      // int[]
FileStorage.WriteFile("save.bin", w.Span);
```

La page [Stockage de fichiers](../file-storage.md) détaille les autorisations et les quotas.

## Pages associées [#related]

Les pages [Réseau](../networking.md) et [Stockage de fichiers](../file-storage.md) complètent cette référence. La page [Sérialisation](../serialization.md) décrit le système distinct qui prend en charge les champs de l’Inspector.
