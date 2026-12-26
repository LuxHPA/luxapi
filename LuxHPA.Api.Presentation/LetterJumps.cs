// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The strip of the initial letters of a list of the library, <c>#</c> and A to Z, and where each of its letters
/// jumps to: a letter with items to its first item, a letter without items to the first item of the next letter
/// that has some, the letters after the last one to that one
/// </summary>
public static class LetterJumps
{
    #region Constants

    /// <summary>
    /// The letters of the strip, from the top
    /// </summary>
    public const string LETTERS = "#ABCDEFGHIJKLMNOPQRSTUVWXYZ";

    #endregion

    #region Public methods

    /// <summary>
    /// The index in the list each letter of the strip jumps to
    /// </summary>
    /// <param name="index">The letters with items and the index of the first item of each, in the order of the list,
    /// as the server tells them; not empty</param>
    /// <returns>The index of each letter of <see cref="LETTERS"/></returns>
    public static int[] Of(IReadOnlyList<IndexLetter> index)
    {
        int[] offsets = new int[LETTERS.Length];
        int next = index[index.Count - 1].Offset;

        // From the bottom, a letter without items takes the first item of the letter below it
        for (int letter = LETTERS.Length - 1; letter >= 0; letter--)
        {
            foreach (IndexLetter known in index)
            {
                if (known.Letter[0] == LETTERS[letter])
                    next = known.Offset;
            }
            offsets[letter] = next;
        }
        return offsets;
    }

    /// <summary>
    /// The letter of the strip of the item at <paramref name="offset"/>: the last letter with items that starts at it or
    /// before it, the first letter with items for an item before all of them
    /// </summary>
    /// <param name="index">The letters with items and the index of the first item of each, in the order of the list,
    /// as the server tells them; not empty</param>
    /// <param name="offset">The index in the list of the item</param>
    /// <returns>The index of the letter in <see cref="LETTERS"/></returns>
    public static int LetterOf(IReadOnlyList<IndexLetter> index, int offset)
    {
        IndexLetter found = index[0];

        foreach (IndexLetter known in index)
        {
            if (known.Offset <= offset && known.Offset >= found.Offset)
                found = known;
        }
        return Math.Max(0, LETTERS.IndexOf(found.Letter[0]));
    }

    /// <summary>
    /// The letter of the strip at a height of it: the strip is divided in equal parts, one per letter, and a height
    /// above or below it takes the first or the last letter
    /// </summary>
    /// <param name="y">The height from the top of the strip</param>
    /// <param name="height">The height of the strip</param>
    /// <returns>The index of the letter in <see cref="LETTERS"/></returns>
    public static int LetterAt(double y, double height)
    {
        return height <= 0 ? 0 : Math.Clamp((int)(y / height * LETTERS.Length), 0, LETTERS.Length - 1);
    }

    #endregion
}
