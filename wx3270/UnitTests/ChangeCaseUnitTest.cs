// <copyright file="ChangeCaseUnitTest.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System.Linq;
    using System.Windows.Forms;

    using Microsoft.VisualStudio.TestTools.UnitTesting;

    /// <summary>
    /// Unit test for the <see cref="ChangeCase"/> class.
    /// </summary>
    [TestClass]
    public class ChangeCaseUnitTest
    {
        /// <summary>
        /// Test switching the case of letters, and of characters that have no case.
        /// </summary>
        [TestMethod]
        public void SwitchLetters()
        {
            foreach (var pair in new[] { "aA", "zZ", "\u00f1\u00d1", "\u00e1\u00c1", "\u00e7\u00c7" })
            {
                Assert.IsTrue(ChangeCase.TrySwitch(pair[0], out char c));
                Assert.AreEqual(pair[1], c);
                Assert.IsTrue(ChangeCase.TrySwitch(pair[1], out c));
                Assert.AreEqual(pair[0], c);
            }

            foreach (var same in " 1.@#\u00df")
            {
                Assert.IsFalse(ChangeCase.TrySwitch(same, out _));
            }
        }

        /// <summary>
        /// Test the actions sent to the emulator.
        /// </summary>
        [TestMethod]
        public void Actions()
        {
            Assert.AreEqual("MoveCursor1(2,5) PasteString(0x48) MoveCursor1(2,5) Right()", Encode("h\nrow 2 column 5 offset 84\nfalse", out bool insertMode));
            Assert.IsFalse(insertMode);
            Assert.AreEqual("Set(insertMode,false) MoveCursor1(2,5) PasteString(0xc391) MoveCursor1(2,5) Right()", Encode("\u00f1\nrow 2 column 5 offset 84\ntrue", out insertMode));
            Assert.IsTrue(insertMode);
            Assert.AreEqual("Right()", Encode(" \nrow 2 column 5 offset 84\ntrue", out insertMode));
            Assert.IsFalse(insertMode);
        }

        /// <summary>
        /// Test the default mapping, which must not hide the control character in NVT mode.
        /// </summary>
        [TestMethod]
        public void KeyMap()
        {
            var map = new Profile().KeyboardMap;
            Assert.AreEqual("uChangeCase()", map[KeyMap<KeyboardMap>.Key(Keys.M, KeyboardModifier.Ctrl | KeyboardModifier.Mode3270)].Actions);
            Assert.IsFalse(map.ContainsKey(KeyMap<KeyboardMap>.Key(Keys.M, KeyboardModifier.Ctrl)));
        }

        /// <summary>
        /// Get the encoded actions for an emulator state.
        /// </summary>
        /// <param name="state">Emulator state.</param>
        /// <param name="insertMode">Returned true if insert mode needs to be restored.</param>
        /// <returns>Encoded actions.</returns>
        private static string Encode(string state, out bool insertMode)
        {
            return string.Join(" ", ChangeCase.GetActions(state, out insertMode).Select(a => a.Encoding));
        }
    }
}
