namespace Markpad.Application.Desktop.ViewModels;

using System;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Markpad.Adapter.Spelling.Contracts;
using Markpad.Application.Desktop.Bridge;

/// <summary>
/// Answers the page's spelling requests with Windows' spell checker (PRD EDIT-15, docs/SDD.md section 12.31): which of
/// the words in view are misspelled, for the page to underline; whether a right-clicked word is, with the words to
/// write instead, for the top of the page's menu; and Add to dictionary. Windows only, as the spell checker is.
/// </summary>
internal sealed class SpellingAdviser
{
    /// <summary>
    /// The document page, which asks and shows the answer.
    /// </summary>
    private readonly IDocumentPage _page;

    /// <summary>
    /// Windows' spell checker.
    /// </summary>
    private readonly ISpelling _spelling;

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="SpellingAdviser"/> class, which answers the page's requests from
    /// now on.
    /// </summary>
    /// <param name="page">The document page.</param>
    /// <param name="spelling">Windows' spell checker.</param>
    public SpellingAdviser(IDocumentPage page, ISpelling spelling)
    {
        ArgumentNullException.ThrowIfNull(page);
        ArgumentNullException.ThrowIfNull(spelling);
        this._page = page;
        this._spelling = spelling;
        page.MessageReceived += this.OnPageMessage;
    }

    #endregion Constructors

    #region Public Methods

    /// <summary>
    /// Answers a request for a word's spelling advice.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>A task that completes when the page has the answer.</returns>
    public async Task AnswerAsync(SpellingRequested request)
    {
        ArgumentNullException.ThrowIfNull(request);
        SpellingAdvice advice = this._spelling.Advise(request.Word);
        await this._page.ShowSpellingAsync(request.Request, advice).ConfigureAwait(true);
    }

    /// <summary>
    /// Answers a request to check the words in view with those that are misspelled.
    /// </summary>
    /// <param name="request">The request.</param>
    /// <returns>A task that completes when the page has the answer.</returns>
    public async Task AnswerAsync(WordsCheckRequested request)
    {
        ArgumentNullException.ThrowIfNull(request);
        ImmutableArray<SpelledWord> misspelled = [.. request.Words.Where(this._spelling.IsMisspelled)];
        await this._page.ShowMisspelledAsync(request.Request, misspelled).ConfigureAwait(true);
    }

    /// <summary>
    /// Adds a word to the user's dictionary.
    /// </summary>
    /// <param name="request">The word the user chose to add.</param>
    public void Add(DictionaryAddRequested request)
    {
        ArgumentNullException.ThrowIfNull(request);
        _ = this._spelling.Add(request.Word);
    }

    #endregion Public Methods

    #region Private Methods

    /// <summary>
    /// Answers the page's spelling messages, and leaves every other message to the window.
    /// </summary>
    /// <param name="sender">The page.</param>
    /// <param name="message">The message.</param>
    private void OnPageMessage(object? sender, PageMessage message)
    {
        switch (message)
        {
            case SpellingRequested request:
                _ = this.AnswerAsync(request);
                break;
            case WordsCheckRequested check:
                _ = this.AnswerAsync(check);
                break;
            case DictionaryAddRequested added:
                this.Add(added);
                break;
        }
    }

    #endregion Private Methods
}
