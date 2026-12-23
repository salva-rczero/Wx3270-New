// <copyright file="ChangeCase.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System.Collections.Generic;
    using System.Linq;
    using System.Text;
    using System.Text.RegularExpressions;

    using Wx3270.Contracts;

    /// <summary>
    /// The change case action, which switches the letter under the cursor between upper and lower case and moves the cursor right.
    /// </summary>
    public class ChangeCase
    {
        /// <summary>
        /// Application context.
        /// </summary>
        private readonly Wx3270App app;

        /// <summary>
        /// Queue of requests.
        /// </summary>
        private readonly SerialPassthru serial;

        /// <summary>
        /// Initializes a new instance of the <see cref="ChangeCase"/> class.
        /// </summary>
        /// <param name="app">Application context.</param>
        /// <param name="serial">Queue of requests.</param>
        public ChangeCase(Wx3270App app, SerialPassthru serial)
        {
            this.app = app;
            this.serial = serial;
            app.BackEnd.RegisterPassthru(Constants.Action.ChangeCase, this.UiChangeCase);
        }

        /// <summary>
        /// Switch the case of a letter.
        /// </summary>
        /// <param name="c">Character to switch.</param>
        /// <param name="switched">Returned character with the opposite case.</param>
        /// <returns>True if the character has an opposite case.</returns>
        public static bool TrySwitch(char c, out char switched)
        {
            switched = char.IsUpper(c) ? char.ToLowerInvariant(c) : char.ToUpperInvariant(c);
            return switched != c;
        }

        /// <summary>
        /// Construct the actions to change the case of one character and move right.
        /// </summary>
        /// <param name="state">State of the emulator: the character, the cursor position and the insert mode, one per line.</param>
        /// <param name="insertMode">Returned true if insert mode needs to be restored afterwards.</param>
        /// <returns>Set of actions.</returns>
        public static IEnumerable<BackEndAction> GetActions(string state, out bool insertMode)
        {
            insertMode = false;
            var actions = new List<BackEndAction>();
            var lines = state.Split('\n');
            var cursor = Regex.Match(state, @"row (\d+) column (\d+)");
            if (lines.Length == 3 && lines[0].Length == 1 && cursor.Success && TrySwitch(lines[0][0], out char switched))
            {
                // Pasting ignores protected fields instead of locking the keyboard, but it needs to overwrite the character.
                insertMode = lines[2] == B3270.Value.True;
                if (insertMode)
                {
                    actions.Add(new BackEndAction(B3270.Action.Set, B3270.Setting.InsertMode, B3270.Value.False));
                }

                // Something else might have moved the cursor since the character was read.
                var moveBack = new BackEndAction(B3270.Action.MoveCursor1, cursor.Groups[1].Value, cursor.Groups[2].Value);
                actions.Add(moveBack);

                var hexData = "0x" + string.Join(string.Empty, Encoding.UTF8.GetBytes(new[] { switched }).Select(b => b.ToString("x2")));
                actions.Add(new BackEndAction(B3270.Action.PasteString, hexData));

                // Where a paste leaves the cursor depends on the field and the margin, so start again from the original position.
                actions.Add(moveBack);
            }

            actions.Add(new BackEndAction(B3270.Action.Right));
            return actions;
        }

        /// <summary>
        /// UI pass-through change case action.
        /// </summary>
        /// <param name="commandName">Command name.</param>
        /// <param name="arguments">Command arguments.</param>
        /// <param name="result">Result string.</param>
        /// <param name="tag">Tag for asynchronous completion.</param>
        /// <returns>Pass-through result.</returns>
        private PassthruResult UiChangeCase(string commandName, IEnumerable<string> arguments, out string result, string tag)
        {
            result = string.Empty;
            if (arguments.Any())
            {
                result = Constants.Action.ChangeCase + " takes 0 arguments";
                return PassthruResult.Failure;
            }

            return this.serial.Run(Constants.Action.ChangeCase, tag, this.Start, out result);
        }

        /// <summary>
        /// Start changing the case of the character under the cursor.
        /// </summary>
        private void Start()
        {
            // Ask the emulator, because the UI's copy of the screen might not be up to date.
            var query = new[]
            {
                new BackEndAction(B3270.Action.Ascii, 1),
                new BackEndAction(B3270.Action.Query, B3270.Query.Cursor1),
                new BackEndAction(B3270.Action.Set, B3270.Setting.InsertMode),
            };
            this.app.BackEnd.RunActions(
                query,
                (cookie, success, text, misc) =>
                {
                    if (success)
                    {
                        this.Modify(text);
                    }
                    else
                    {
                        this.serial.Complete(false, text);
                    }
                });
        }

        /// <summary>
        /// Modify the screen.
        /// </summary>
        /// <param name="state">State of the emulator.</param>
        private void Modify(string state)
        {
            var actions = GetActions(state, out bool insertMode);
            this.app.BackEnd.RunActions(
                actions,
                (cookie, success, text, misc) =>
                {
                    if (!insertMode)
                    {
                        this.serial.Complete(success, text);
                        return;
                    }

                    // Restore insert mode, even if something failed.
                    this.app.BackEnd.RunAction(
                        new BackEndAction(B3270.Action.Set, B3270.Setting.InsertMode, B3270.Value.True),
                        (cookie2, success2, text2, misc2) => this.serial.Complete(success && success2, success ? text2 : text));
                });
        }
    }
}
