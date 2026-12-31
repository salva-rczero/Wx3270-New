// <copyright file="ISelectionManager.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270.Contracts
{
    using System.Drawing;

    /// <summary>
    /// Selection manager.
    /// </summary>
    public interface ISelectionManager
    {
        /// <summary>
        /// The containing form was activated.
        /// </summary>
        void Activated();

        /// <summary>
        /// Process a mouse button down event.
        /// </summary>
        /// <param name="row1">1-origin row.</param>
        /// <param name="column1">1-origin column.</param>
        /// <param name="shift">True if shift key is presses.</param>
        /// <param name="location">Untranslated location.</param>
        void MouseDown(int row1, int column1, bool shift, Point location);

        /// <summary>
        /// Process a mouse move event.
        /// </summary>
        /// <param name="cell">Cell measurer.</param>
        /// <param name="row1">1-origin row.</param>
        /// <param name="column1">1-origin column.</param>
        /// <param name="location">Untranslated location.</param>
        void MouseMove(ICell cell, int row1, int column1, Point location);

        /// <summary>
        /// Process a mouse up event.
        /// </summary>
        /// <param name="row1">1-origin row.</param>
        /// <param name="column1">1-origin column.</param>
        void MouseUp(int row1, int column1);

        /// <summary>
        /// Clear the selection.
        /// </summary>
        void Clear();

        /// <summary>
        /// Select the entire screen.
        /// </summary>
        void SelectAll();

        /// <summary>
        /// Copy to clipboard.
        /// </summary>
        /// <param name="result">Returned result.</param>
        /// <param name="append">True to add to the text on the clipboard instead of replacing it.</param>
        /// <returns>Pass-through result.</returns>
        PassthruResult Copy(out string result, bool append = false);

        /// <summary>
        /// Paste from clipboard.
        /// </summary>
        /// <param name="result">Returned result.</param>
        /// <param name="nomargin">True to disable margined paste.</param>
        /// <param name="keepCursor">True to leave the cursor where it was.</param>
        /// <param name="tag">Tag for asynchronous completion, or null if this is not a pass-through action.</param>
        /// <returns>Pass-through result.</returns>
        PassthruResult Paste(out string result, bool nomargin = false, bool keepCursor = false, string tag = null);

        /// <summary>
        /// Paste the text that did not fit the last time.
        /// </summary>
        /// <param name="result">Returned result.</param>
        /// <param name="keepCursor">True to leave the cursor where it was.</param>
        /// <param name="tag">Tag for asynchronous completion, or null if this is not a pass-through action.</param>
        /// <returns>Pass-through result.</returns>
        PassthruResult PasteNext(out string result, bool keepCursor = false, string tag = null);

        /// <summary>
        /// Cut to clipboard.
        /// </summary>
        /// <param name="result">Returned result.</param>
        /// <returns>Pass-through result.</returns>
        PassthruResult Cut(out string result);
    }
}
