// SPDX-FileCopyrightText: 2026 Simone Filippini <info@simonefilippini.it>
// SPDX-License-Identifier: GPL-3.0-or-later

namespace LuxHPA.Api.Presentation;

/// <summary>
/// The texts the interfaces share: the formats, the signal path, the sections of the library, the commands, the causes
/// of the problems and the failures, in <c>PresentationTexts.resx</c> (English) and
/// <c>PresentationTexts.it.resx</c> (Italian): read them with <c>IStringLocalizer&lt;PresentationTexts&gt;</c>, which the
/// application registers with its own texts as <see cref="ApplicationTexts{TOwn, TAsked}"/> when it has some of the same
/// keys. A key is the dotted path of the text, as <c>formats.kilohertz</c>; a text with values takes them as composite
/// format items, <c>{0}</c> first.
/// </summary>
public sealed class PresentationTexts;
