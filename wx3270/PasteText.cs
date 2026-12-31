// <copyright file="PasteText.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Linq;
    using System.Text.RegularExpressions;

    /// <summary>
    /// Text to paste on a 3270 screen, which might not fit.
    /// </summary>
    /// <remarks>
    /// A single line fits in the current field. A block (several lines) overlays the
    /// protected fields, and fits up to the last line that has something in an input field.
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
        /// Find the cells that accept input.
        /// </summary>
        /// <param name="buffer">Output of ReadBuffer(Ascii).</param>
        /// <returns>For each cell on the screen, true if it accepts input. Field attributes do not.</returns>
        public static bool[] GetInputCells(string buffer)
        {
            var cells = new List<bool>();
            var isInput = true;
            var firstField = 0;
            foreach (var item in buffer.Split(new[] { ' ', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                // There is one item per cell, plus the character attributes.
                if (item.StartsWith("SA("))
                {
                    continue;
                }

                var field = Regex.Match(item, @"^SFE?\((?:.*,)?c0=([0-9a-f]{2})");
                if (field.Success)
                {
                    isInput = (int.Parse(field.Groups[1].Value, NumberStyles.HexNumber) & 0x20) == 0;
                    if (!cells.Contains(false))
                    {
                        firstField = cells.Count;
                    }
                }

                cells.Add(isInput && !field.Success);
            }

            // The last field continues at the top of the screen.
            for (var i = 0; i < firstField; i++)
            {
                cells[i] = isInput;
            }

            return cells.ToArray();
        }

        /// <summary>
        /// Split the text into the part that fits and the rest.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <param name="input">For each cell on the screen, true if it accepts input.</param>
        /// <param name="rest">Returned rest of the text, or null if all of it fits.</param>
        /// <returns>Text that fits.</returns>
        public string Split(int cursor, int columns, bool[] input, out PasteText rest)
        {
            // A tab moves to the next field, so text with tabs is meant for several fields.
            var count = this.text.Contains('\t') ? this.text.Length : this.CountFitting(cursor, columns, input);
            var remaining = this.text.Substring(count);
            rest = remaining.Trim('\r', '\n').Length != 0 ? new PasteText(remaining, this.NoMargin, this.IsBlock) : null;
            return this.text.Substring(0, count);
        }

        /// <summary>
        /// Count the characters that fit, following the cursor in the same way that the emulator moves it.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="columns">Number of columns on the screen.</param>
        /// <param name="input">For each cell on the screen, true if it accepts input.</param>
        /// <returns>Number of characters.</returns>
        private int CountFitting(int cursor, int columns, bool[] input)
        {
            // A single line that starts in an input field stops at the end of it. The end of the screen is always a limit.
            var limit = !this.IsBlock && input[cursor] ? Array.IndexOf(input, false, cursor) : -1;
            if (limit < 0)
            {
                limit = input.Length;
            }

            var margin = this.NoMargin ? 0 : cursor % columns;
            var wrapped = false;
            var lineStart = true;
            var lineFits = false;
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
                    return this.IsBlock && !lineFits ? fits : i;
                }

                if (c != '\n')
                {
                    lineFits |= input[cursor];
                    lineStart = false;
                    cursor++;
                    wrapped = cursor % columns == 0;
                    continue;
                }

                // A line fits if any of it is in an input field. So do the lines above it, which overlay the protected fields.
                if (lineFits || (lineStart && input[cursor]))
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
                lineFits = false;
            }

            return !this.IsBlock || lineFits ? this.text.Length : fits;
        }
    }
}
