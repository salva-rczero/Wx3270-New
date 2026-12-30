// <copyright file="MoveWord.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Text.RegularExpressions;

    using Wx3270.Contracts;

    /// <summary>
    /// The move word action, which moves the cursor to the beginning of a word, in protected and unprotected fields alike.
    /// </summary>
    public class MoveWord
    {
        /// <summary>
        /// Argument to move to the next word.
        /// </summary>
        private const string Next = "next";

        /// <summary>
        /// Argument to move to the beginning of the current word, or to the previous one if already there.
        /// </summary>
        private const string Previous = "previous";

        /// <summary>
        /// Application context.
        /// </summary>
        private readonly Wx3270App app;

        /// <summary>
        /// Queue of requests.
        /// </summary>
        private readonly SerialPassthru serial;

        /// <summary>
        /// Initializes a new instance of the <see cref="MoveWord"/> class.
        /// </summary>
        /// <param name="app">Application context.</param>
        /// <param name="serial">Queue of requests.</param>
        public MoveWord(Wx3270App app, SerialPassthru serial)
        {
            this.app = app;
            this.serial = serial;
            app.BackEnd.RegisterPassthru(Constants.Action.MoveWord, this.UiMoveWord);
        }

        /// <summary>
        /// Find the beginning of the next or previous word, wrapping around the screen.
        /// </summary>
        /// <param name="image">Screen image.</param>
        /// <param name="row0">Starting row, 0-origin. Returns the row of the word.</param>
        /// <param name="column0">Starting column, 0-origin. Returns the column of the word.</param>
        /// <param name="forward">True to search forward.</param>
        /// <returns>True if a word was found.</returns>
        public static bool Find(ScreenImage image, ref int row0, ref int column0, bool forward)
        {
            var columns = image.LogicalColumns;
            var size = image.LogicalRows * columns;
            var start = (row0 * columns) + column0;
            for (var i = 1; i < size; i++)
            {
                var baddr = (start + (forward ? i : size - i)) % size;
                if (IsWordStart(image, baddr / columns, baddr % columns))
                {
                    row0 = baddr / columns;
                    column0 = baddr % columns;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Test a cell for being the beginning of a word. Words do not continue from one row to the next.
        /// </summary>
        /// <param name="image">Screen image.</param>
        /// <param name="row0">Row, 0-origin.</param>
        /// <param name="column0">Column, 0-origin.</param>
        /// <returns>True if a word starts there.</returns>
        private static bool IsWordStart(ScreenImage image, int row0, int column0)
        {
            return !IsSeparator(image.Image[row0, column0]) && (column0 == 0 || IsSeparator(image.Image[row0, column0 - 1]));
        }

        /// <summary>
        /// Test a cell for being a word separator: a blank or a comma.
        /// </summary>
        /// <param name="cell">Cell to test.</param>
        /// <returns>True if it is a separator.</returns>
        private static bool IsSeparator(Cell cell)
        {
            return !cell.IsDbcsRight && (cell.Text == '\0' || cell.Text == ',' || char.IsWhiteSpace(cell.Text));
        }

        /// <summary>
        /// UI pass-through move word action.
        /// </summary>
        /// <param name="commandName">Command name.</param>
        /// <param name="arguments">Command arguments.</param>
        /// <param name="result">Result string.</param>
        /// <param name="tag">Tag for asynchronous completion.</param>
        /// <returns>Pass-through result.</returns>
        private PassthruResult UiMoveWord(string commandName, IEnumerable<string> arguments, out string result, string tag)
        {
            var argsArray = arguments.ToArray();
            var direction = argsArray.Length == 1 ? argsArray[0].ToLowerInvariant() : string.Empty;
            if (direction != Next && direction != Previous)
            {
                result = Constants.Action.MoveWord + " takes 1 argument: Next or Previous";
                return PassthruResult.Failure;
            }

            return this.serial.Run(Constants.Action.MoveWord, tag, () => this.Start(direction == Next), out result);
        }

        /// <summary>
        /// Start moving the cursor.
        /// </summary>
        /// <param name="forward">True to move forward.</param>
        private void Start(bool forward)
        {
            // Ask the emulator for the cursor position, because the UI's copy might not reflect the previous move yet.
            this.app.BackEnd.RunAction(
                new BackEndAction(B3270.Action.Query, B3270.Query.Cursor1),
                (cookie, success, text, misc) =>
                {
                    var cursor = Regex.Match(text ?? string.Empty, @"row (\d+) column (\d+)");
                    if (!success || !cursor.Success)
                    {
                        this.serial.Complete(success, text);
                        return;
                    }

                    var image = this.app.ScreenImage;
                    var row0 = int.Parse(cursor.Groups[1].Value) - 1;
                    var column0 = int.Parse(cursor.Groups[2].Value) - 1;
                    if (row0 >= image.LogicalRows || column0 >= image.LogicalColumns || !Find(image, ref row0, ref column0, forward))
                    {
                        this.serial.Complete(true, string.Empty);
                        return;
                    }

                    this.app.BackEnd.RunAction(
                        new BackEndAction(B3270.Action.MoveCursor1, row0 + 1, column0 + 1),
                        (cookie2, success2, text2, misc2) => this.serial.Complete(success2, text2));
                });
        }
    }
}
