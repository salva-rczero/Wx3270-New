// <copyright file="PasteText.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Text to paste on a 3270 screen, which might not fit.
    /// </summary>
    /// <remarks>
    /// A single line fits in the current field. A block (several lines) fits until a line starts on protected text, unless the
    /// text is the same, as in a copy of the whole screen. Then it overlays the protected fields.
    /// </remarks>
    public class PasteText
    {
        /// <summary>
        /// Cell with a field attribute, or anything else that is not a character.
        /// </summary>
        private const char Attribute = '\0';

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
        /// Get the cells of the screen, to know where text can be pasted.
        /// </summary>
        /// <param name="buffer">Output of ReadBuffer(Ascii).</param>
        /// <returns>For each cell, null if it accepts input, NUL for a field attribute, or else the protected character.</returns>
        public static char?[] GetCells(string buffer)
        {
            // There is one item per cell, plus the character attributes.
            var items = buffer.Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Where(item => !item.StartsWith("SA(")).ToArray();
            var fields = items.Select(item => Regex.Match(item, @"^SFE?\((?:.*,)?c0=([0-9a-f]{2})")).ToArray();

            // The last field continues at the top of the screen.
            var lastField = fields.LastOrDefault(field => field.Success);
            var isProtected = lastField != null && IsProtected(lastField);
            var cells = new char?[items.Length];
            for (var i = 0; i < items.Length; i++)
            {
                if (fields[i].Success)
                {
                    isProtected = IsProtected(fields[i]);
                    cells[i] = Attribute;
                }
                else if (isProtected)
                {
                    cells[i] = Decode(items[i]);
                }
            }

            return cells;
        }

        /// <summary>
        /// Split the text into the part that fits and the rest.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <param name="cells">Cells of the screen, from <see cref="GetCells"/>.</param>
        /// <param name="rest">Returned rest of the text, or null if all of it fits.</param>
        /// <returns>Text that fits.</returns>
        public string Split(int cursor, int columns, char?[] cells, out PasteText rest)
        {
            // A tab moves to the next field, so text with tabs is meant for several fields.
            var count = this.text.Contains('\t') ? this.text.Length : this.CountFitting(cursor, columns, cells);
            var remaining = this.text.Substring(count);
            rest = remaining.Trim('\r', '\n').Length != 0 ? new PasteText(remaining, this.NoMargin, this.IsBlock) : null;
            return this.text.Substring(0, count);
        }

        /// <summary>
        /// Test a field attribute for being protected.
        /// </summary>
        /// <param name="field">Match for the field attribute.</param>
        /// <returns>True if the field is protected.</returns>
        private static bool IsProtected(Match field)
        {
            return (int.Parse(field.Groups[1].Value, NumberStyles.HexNumber) & 0x20) != 0;
        }

        /// <summary>
        /// Decode the character in a cell.
        /// </summary>
        /// <param name="item">UTF-8 character in hexadecimal, or a dash for the right half of a DBCS character.</param>
        /// <returns>Decoded character. A null is displayed as a blank.</returns>
        private static char Decode(string item)
        {
            if (!Regex.IsMatch(item, "^([0-9a-f]{2})+$"))
            {
                return Attribute;
            }

            var bytes = Enumerable.Range(0, item.Length / 2).Select(i => byte.Parse(item.Substring(i * 2, 2), NumberStyles.HexNumber)).ToArray();
            return bytes[0] == 0 ? ' ' : Encoding.UTF8.GetString(bytes)[0];
        }

        /// <summary>
        /// Test a character for being accepted by a cell.
        /// </summary>
        /// <param name="c">Character.</param>
        /// <param name="cell">Cell.</param>
        /// <returns>True if it is accepted, false if it is lost, null if it makes no difference.</returns>
        private static bool? Fits(char c, char? cell)
        {
            if (cell == null)
            {
                return true;
            }

            return cell == Attribute || cell == c ? (bool?)null : false;
        }

        /// <summary>
        /// Count the characters that fit, following the cursor in the same way that the emulator moves it.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <param name="cells">Cells of the screen.</param>
        /// <returns>Number of characters.</returns>
        private int CountFitting(int cursor, int columns, char?[] cells)
        {
            // A single line that starts in an input field stops at the end of it. The end of the screen is always a limit.
            var limit = !this.IsBlock && cells[cursor] == null ? Array.FindIndex(cells, cursor, cell => cell != null) : -1;
            if (limit < 0)
            {
                limit = cells.Length;
            }

            var margin = this.NoMargin ? 0 : cursor % columns;
            var wrapped = false;
            var lineStart = true;

            // True if the line starts in an input field, false if it starts on different protected text, null if not known yet.
            bool? lineFits = null;

            // Number of characters up to the last line that fits.
            var fits = 0;
            for (var i = 0; i < this.text.Length; i++)
            {
                var c = this.text[i];
                if (c == '\r' || char.IsLowSurrogate(c))
                {
                    continue;
                }

                if (cursor % columns < margin)
                {
                    cursor += margin - (cursor % columns);
                }

                if (cursor >= limit && !(c == '\n' && wrapped))
                {
                    return this.IsBlock && lineFits != true ? fits : i;
                }

                if (c != '\n')
                {
                    lineFits = lineFits ?? Fits(c, cells[cursor]);
                    if (this.IsBlock && lineFits == false)
                    {
                        return fits;
                    }

                    lineStart = false;
                    cursor++;
                    wrapped = cursor % columns == 0;
                    continue;
                }

                if (lineFits == true || (lineStart && cells[cursor] == null))
                {
                    fits = i + 1;
                }

                // A new line does nothing if the text has just wrapped to the next row.
                if (!wrapped)
                {
                    cursor = ((cursor / columns) + 1) * columns;
                }

                wrapped = false;
                lineStart = true;
                lineFits = null;
            }

            return this.text.Length;
        }
    }
}
