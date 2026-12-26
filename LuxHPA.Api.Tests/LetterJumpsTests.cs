// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using LuxHPA.Api.Presentation;

namespace LuxHPA.Api.Tests;

/// <summary>
/// Where each letter of the strip of a list of the library jumps to
/// </summary>
public sealed class LetterJumpsTests
{
    #region Public methods

    /// <summary>
    /// A letter with items jumps to its first item
    /// </summary>
    [Fact]
    public void ALetterWithItemsJumpsToItsFirstItem()
    {
        int[] offsets = LetterJumps.Of(new IndexLetter[] { new IndexLetter("#", 0), new IndexLetter("A", 3), new IndexLetter("C", 10), new IndexLetter("M", 40) });

        Assert.Equal(0, offsets[LetterJumps.LETTERS.IndexOf('#')]);
        Assert.Equal(3, offsets[LetterJumps.LETTERS.IndexOf('A')]);
        Assert.Equal(10, offsets[LetterJumps.LETTERS.IndexOf('C')]);
        Assert.Equal(40, offsets[LetterJumps.LETTERS.IndexOf('M')]);
    }

    /// <summary>
    /// A letter without items jumps to the next letter with items
    /// </summary>
    [Fact]
    public void ALetterWithoutItemsJumpsToTheNextLetterWithItems()
    {
        int[] offsets = LetterJumps.Of(new IndexLetter[] { new IndexLetter("A", 0), new IndexLetter("C", 10), new IndexLetter("M", 40) });

        Assert.Equal(0, offsets[LetterJumps.LETTERS.IndexOf('#')]);
        Assert.Equal(10, offsets[LetterJumps.LETTERS.IndexOf('B')]);
        Assert.Equal(40, offsets[LetterJumps.LETTERS.IndexOf('D')]);
        Assert.Equal(40, offsets[LetterJumps.LETTERS.IndexOf('L')]);
    }

    /// <summary>
    /// The letters after the last one with items jump to it
    /// </summary>
    [Fact]
    public void TheLettersAfterTheLastJumpToIt()
    {
        int[] offsets = LetterJumps.Of(new IndexLetter[] { new IndexLetter("#", 0), new IndexLetter("B", 7), new IndexLetter("T", 90) });

        Assert.Equal(90, offsets[LetterJumps.LETTERS.IndexOf('U')]);
        Assert.Equal(90, offsets[LetterJumps.LETTERS.IndexOf('Z')]);
    }

    /// <summary>
    /// An item takes the last letter that starts at it or before it, and an item before all letters the first one
    /// </summary>
    [Fact]
    public void AnItemTakesTheLastLetterStartingAtItOrBefore()
    {
        IndexLetter[] index = new IndexLetter[] { new IndexLetter("B", 2), new IndexLetter("C", 10), new IndexLetter("M", 40) };

        Assert.Equal(LetterJumps.LETTERS.IndexOf('B'), LetterJumps.LetterOf(index, 0));
        Assert.Equal(LetterJumps.LETTERS.IndexOf('B'), LetterJumps.LetterOf(index, 9));
        Assert.Equal(LetterJumps.LETTERS.IndexOf('C'), LetterJumps.LetterOf(index, 10));
        Assert.Equal(LetterJumps.LETTERS.IndexOf('C'), LetterJumps.LetterOf(index, 39));
        Assert.Equal(LetterJumps.LETTERS.IndexOf('M'), LetterJumps.LetterOf(index, 500));
    }

    /// <summary>
    /// The strip is divided in equal parts, one per letter
    /// </summary>
    [Fact]
    public void TheStripIsDividedInEqualPartsOnePerLetter()
    {
        double height = LetterJumps.LETTERS.Length * 20.0;

        Assert.Equal(0, LetterJumps.LetterAt(0, height));
        Assert.Equal(0, LetterJumps.LetterAt(19.9, height));
        Assert.Equal(1, LetterJumps.LetterAt(20, height));
        Assert.Equal(LetterJumps.LETTERS.Length - 1, LetterJumps.LetterAt(height - 0.1, height));
        Assert.Equal(0, LetterJumps.LetterAt(-50, height));
        Assert.Equal(LetterJumps.LETTERS.Length - 1, LetterJumps.LetterAt(height + 50, height));
    }

    #endregion
}
