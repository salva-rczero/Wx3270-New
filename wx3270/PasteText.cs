// <copyright file="PasteText.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System.Globalization;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Text to paste on a 3270 screen, which might not fit.
    /// </summary>
    /// <remarks>
    /// A single line fits in the current field. A block (several lines) fits on the screen, and overlays the protected fields.
    /// </remarks>
    public class PasteText
    {
        /// <summary>
        /// The text.
        /// </summary>
        private readonly string text;

        /// <summary>
        /// Initializes a new instance of the <see cref="PasteText"/> class.
        /// </summary>
        /// <param name="text">Text to paste.</param>
        /// <param name="noMargin">True to disable margined paste.</param>
        public PasteText(string text, bool noMargin)
            : this(text, noMargin, text.TrimEnd('\r', '\n').Contains('\n'))
        {
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="PasteText"/> class.
        /// </summary>
        /// <param name="text">Text to paste.</param>
        /// <param name="noMargin">True to disable margined paste.</param>
        /// <param name="isBlock">True if the text is a block, or the rest of one.</param>
        private PasteText(string text, bool noMargin, bool isBlock)
        {
            this.text = isBlock ? text : text.TrimEnd('\r', '\n');
            this.NoMargin = noMargin;
            this.IsBlock = isBlock;
        }

        /// <summary>
        /// Gets a value indicating whether margined paste is disabled.
        /// </summary>
        public bool NoMargin { get; }

        /// <summary>
        /// Gets a value indicating whether the text is a block of several lines.
        /// </summary>
        public bool IsBlock { get; }

        /// <summary>
        /// Find the end of the input field that contains the cursor.
        /// </summary>
        /// <param name="field">Output of ReadBuffer(Ascii,Field).</param>
        /// <param name="end">Returned offset of the first cell after the field, or null. If the field wraps, it can be before the cursor.</param>
        /// <returns>True if the cursor is in an input field.</returns>
        public static bool TryGetFieldEnd(string field, out int? end)
        {
            end = null;
            var match = Regex.Match(field, @"StartOffset: (\d+)\s+Cursor1: .*\s+CursorOffset: (\d+)\s+Contents: SFE?\((?:[^)]*,)?c0=([0-9a-f]{2})[^)]*\)(.*)");
            if (!match.Success ||
                match.Groups[1].Value == match.Groups[2].Value ||
                (int.Parse(match.Groups[3].Value, NumberStyles.HexNumber) & 0x20) != 0)
            {
                return false;
            }

            // There is one item per cell, plus the character attributes.
            var cells = match.Groups[4].Value.Split(' ').Count(item => item.Trim().Length != 0 && !item.StartsWith("SA("));
            end = int.Parse(match.Groups[1].Value) + 1 + cells;
            return true;
        }

        /// <summary>
        /// Split the text into the part that fits and the rest.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="rows">Number of rows on the screen.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <param name="fieldEnd">Offset of the first cell after the field, or null if the end of the screen is the only limit.</param>
        /// <param name="rest">Returned rest of the text, or null if all of it fits.</param>
        /// <returns>Text that fits.</returns>
        public string Split(int cursor, int rows, int columns, int? fieldEnd, out PasteText rest)
        {
            var size = rows * columns;
            var limit = size;
            if (fieldEnd.HasValue)
            {
                // The last field on the screen can continue at the top.
                var end = fieldEnd.Value > size && cursor < fieldEnd.Value - size ? fieldEnd.Value - size : fieldEnd.Value;
                limit = end < size ? end : size;
            }

            var count = this.CountFitting(cursor, columns, size, limit);
            rest = count < this.text.Length ? new PasteText(this.text.Substring(count), this.NoMargin, this.IsBlock) : null;
            return this.text.Substring(0, count);
        }

        /// <summary>
        /// Count the characters that fit, following the cursor in the same way that the emulator moves it.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <param name="size">Number of cells on the screen.</param>
        /// <param name="limit">Offset of the first cell that cannot be used.</param>
        /// <returns>Number of characters.</returns>
        private int CountFitting(int cursor, int columns, int size, int limit)
        {
            if (this.text.Contains('\t'))
            {
                // A tab moves to the next field, so the text is meant for several fields.
                return this.text.Length;
            }

            var margin = this.NoMargin ? 0 : cursor % columns;
            var wrapped = false;
            for (var i = 0; i < this.text.Length; i++)
            {
                var c = this.text[i];
                if (c == '\r' || char.IsLowSurrogate(c))
                {
                    continue;
                }

                if (c == '\n')
                {
                    // A new line does nothing if the text has just wrapped to the next row.
                    if (!wrapped)
                    {
                        if (cursor >= size)
                        {
                            return i;
                        }

                        cursor = ((cursor / columns) + 1) * columns;
                        if (cursor >= size)
                        {
                            return i + 1;
                        }
                    }

                    wrapped = false;
                    continue;
                }

                if (cursor % columns < margin)
                {
                    cursor += margin - (cursor % columns);
                }

                if (cursor >= limit)
                {
                    return i;
                }

                cursor++;
                wrapped = cursor % columns == 0;
            }

            return this.text.Length;
        }
    }
}
