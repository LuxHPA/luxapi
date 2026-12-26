// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Localization;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The labels of values the texts may not know, as the ones of a newer server
/// </summary>
public static class LocalizerExtensions
{
    #region Public methods

    /// <summary>
    /// The label of a value under <paramref name="prefix"/>, or the value itself when it has none
    /// </summary>
    /// <param name="texts">The texts</param>
    /// <param name="prefix">The prefix of the key of the label</param>
    /// <param name="value">The value</param>
    /// <returns>The label</returns>
    public static string Labelled(this IStringLocalizer texts, string prefix, string value)
    {
        LocalizedString label = texts[prefix + value];
        return label.ResourceNotFound ? value : label.Value;
    }

    #endregion
}
