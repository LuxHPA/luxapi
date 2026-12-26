// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

using Microsoft.Extensions.Localization;

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The texts of an application together with the ones the applications share: a text of the application comes before
/// the shared one of the same key. The application registers it as the localizer of its own texts, and of
/// <see cref="PresentationTexts"/> for what the shared code words
/// </summary>
/// <typeparam name="TOwn">The texts of the application</typeparam>
/// <typeparam name="TAsked">The texts the localizer is asked for: the ones of the application or <see cref="PresentationTexts"/></typeparam>
/// <param name="factory">Reads the resources</param>
public sealed class ApplicationTexts<TOwn, TAsked>(IStringLocalizerFactory factory) : IStringLocalizer<TAsked>
{
    #region Fields

    /// <summary>
    /// The texts of the application
    /// </summary>
    private readonly StringLocalizer<TOwn> _own = new StringLocalizer<TOwn>(factory);

    /// <summary>
    /// The texts the applications share
    /// </summary>
    private readonly StringLocalizer<PresentationTexts> _shared = new StringLocalizer<PresentationTexts>(factory);

    #endregion

    #region Public methods

    /// <inheritdoc />
    public IEnumerable<LocalizedString> GetAllStrings(bool includeParentCultures) =>
        this._own.GetAllStrings(includeParentCultures).Concat(this._shared.GetAllStrings(includeParentCultures)).DistinctBy(text => text.Name);

    #endregion

    #region Properties

    /// <inheritdoc />
    public LocalizedString this[string name]
    {
        get
        {
            LocalizedString own = this._own[name];
            return own.ResourceNotFound ? this._shared[name] : own;
        }
    }

    /// <inheritdoc />
    public LocalizedString this[string name, params object[] arguments]
    {
        get
        {
            LocalizedString own = this._own[name, arguments];
            return own.ResourceNotFound ? this._shared[name, arguments] : own;
        }
    }

    #endregion
}
