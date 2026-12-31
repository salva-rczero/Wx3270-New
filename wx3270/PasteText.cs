// <copyright file="PasteText.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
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
        /// Gets a value indicating whether the text has tabs, which move to the next input field.
        /// </summary>
        public bool HasTabs => this.text.Contains('\t');

        /// <summary>
        /// Find the end of the input field that contains the cursor.
        /// </summary>
        /// <param name="field">Output of ReadBuffer(Ascii,Field).</param>
        /// <param name="end">Returned offset of the first cell after the field. If the field wraps, it can be before the cursor.</param>
        /// <returns>True if the cursor is in an input field.</returns>
        public static bool TryGetFieldEnd(string field, out int end)
        {
            end = 0;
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

        /// <inheritdoc />
        public override string ToString()
        {
            return this.text;
        }

        /// <summary>
        /// Get the offset of the last character of a single line.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <returns>Offset, which can be past the end of the screen.</returns>
        public int GetLastCell(int cursor, int columns)
        {
            return this.GetCells(cursor, columns).Select(cell => cell.Offset).DefaultIfEmpty(cursor).Last();
        }

        /// <summary>
        /// Get the cells that decide whether the lines of a block fit: where each line starts, and its first character that is not blank.
        /// The text after a tab counts as another line.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <param name="size">Number of cells on the screen.</param>
        /// <param name="fields">Offsets of the input fields after the cursor, in order, where the tabs go. Null if there are no tabs.</param>
        /// <returns>Offsets.</returns>
        public IEnumerable<int> GetLineCells(int cursor, int columns, int size, int[] fields = null)
        {
            var isStart = true;
            var isBlank = true;
            foreach (var cell in this.GetCells(cursor, columns, fields).TakeWhile(cell => cell.Offset < size))
            {
                var c = this.text[cell.Index];
                var isEnd = c == '\n' || c == '\t';
                if (isStart || (isBlank && c != ' ' && !isEnd))
                {
                    yield return cell.Offset;
                }

                isStart = isEnd;
                isBlank = isStart || (isBlank && c == ' ');
            }
        }

        /// <summary>
        /// Split a single line into the part that fits and the rest.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <param name="size">Number of cells on the screen.</param>
        /// <param name="fieldEnd">Offset of the first cell after the field, or null if the end of the screen is the only limit.</param>
        /// <param name="rest">Returned rest of the text, or null if all of it fits.</param>
        /// <returns>Text that fits.</returns>
        public string SplitLine(int cursor, int columns, int size, int? fieldEnd, out PasteText rest)
        {
            var limit = size;
            if (fieldEnd.HasValue)
            {
                // The last field on the screen can continue at the top.
                var end = fieldEnd.Value > size && cursor < fieldEnd.Value - size ? fieldEnd.Value - size : fieldEnd.Value;
                limit = end < size ? end : size;
            }

            return this.SplitAt(this.GetCells(cursor, columns).TakeWhile(cell => cell.Offset < limit).Select(cell => cell.Index + 1).LastOrDefault(), out rest);
        }

        /// <summary>
        /// Split a block into the lines that fit and the rest.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <param name="screen">Text on the screen, with a blank or a null for each empty cell.</param>
        /// <param name="input">Which of the cells returned by <see cref="GetLineCells"/> accept input, or null if all of the screen does.</param>
        /// <param name="fields">Offsets of the input fields after the cursor, in order, where the tabs go. Null if there are no tabs.</param>
        /// <param name="rest">Returned rest of the text, or null if all of it fits.</param>
        /// <returns>Text that fits.</returns>
        public string SplitBlock(int cursor, int columns, string screen, ISet<int> input, int[] fields, out PasteText rest)
        {
            var fits = 0;
            var isStart = true;

            // True if the line starts in an input field. False if it has the same text as the screen, so it does not matter.
            bool? lineFits = null;
            foreach (var cell in this.GetCells(cursor, columns, fields))
            {
                var c = this.text[cell.Index];
                if (cell.Offset >= screen.Length && (isStart || c != '\n'))
                {
                    return this.SplitAt(lineFits == true ? cell.Index : fits, out rest);
                }

                if (c == '\t')
                {
                    // If the text after the tab does not fit, the tab is part of the rest.
                    fits = lineFits == true ? cell.Index : fits;
                    lineFits = null;
                    isStart = true;
                    continue;
                }

                if (lineFits == null && (c != '\n' || isStart))
                {
                    if (input == null || input.Contains(cell.Offset))
                    {
                        lineFits = true;
                    }
                    else if (c != '\n' && char.ToUpperInvariant(c) != char.ToUpperInvariant(screen[cell.Offset] == '\0' ? ' ' : screen[cell.Offset]))
                    {
                        return this.SplitAt(fits, out rest);
                    }
                    else if (c != ' ')
                    {
                        lineFits = false;
                    }
                }

                isStart = c == '\n';
                if (isStart)
                {
                    fits = lineFits == true ? cell.Index + 1 : fits;
                    lineFits = null;
                }
            }

            return this.SplitAt(this.text.Length, out rest);
        }

        /// <summary>
        /// Split the text.
        /// </summary>
        /// <param name="count">Number of characters that fit.</param>
        /// <param name="rest">Returned rest of the text, or null if there is nothing left.</param>
        /// <returns>Text that fits.</returns>
        private string SplitAt(int count, out PasteText rest)
        {
            var remaining = this.text.Substring(count);
            rest = remaining.Trim('\r', '\n').Length != 0 ? new PasteText(remaining, this.NoMargin, this.IsBlock) : null;
            return this.text.Substring(0, count);
        }

        /// <summary>
        /// Get the cell for each character, following the cursor in the same way that the emulator moves it.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <param name="fields">Offsets of the input fields after the cursor, in order, where the tabs go. Null if there are no tabs.</param>
        /// <returns>Index of each character and offset of its cell, which can be past the end of the screen.</returns>
        private IEnumerable<(int Index, int Offset)> GetCells(int cursor, int columns, int[] fields = null)
        {
            var margin = this.NoMargin ? 0 : cursor % columns;
            var wrapped = false;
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

                yield return (i, cursor);
                if (c == '\t' && fields != null)
                {
                    // Without another field, the tab goes back to the top.
                    cursor = fields.Where(field => field > cursor).DefaultIfEmpty(int.MaxValue - this.text.Length - columns).First();
                    wrapped = false;
                    continue;
                }

                if (c != '\n')
                {
                    cursor++;
                    wrapped = cursor % columns == 0;
                    continue;
                }

                // A new line does nothing if the text has just wrapped to the next row.
                if (!wrapped)
                {
                    cursor = ((cursor / columns) + 1) * columns;
                }

                wrapped = false;
            }
        }
    }
}
