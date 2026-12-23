// <copyright file="ProfileUnitTest.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    /// <summary>
    /// Unit test for the <see cref="Nickname"/> class.
    /// </summary>
    [TestClass]
    public class ProfileUnitTest
    {
        /// <summary>
        /// Test the <see cref="Nickname.ValidNickname"/> method.
        /// </summary>
        [TestMethod]
        public void ProfileEqualsTest()
        {
            var profile1 = new Profile();
            var profile2 = new Profile();
            Assert.IsTrue(profile1.Equals(profile2));

            profile1.Version.Major = 999;
            Assert.IsFalse(profile1.Equals(profile2));
        }

        /// <summary>
        /// Test the default mapping for selecting the entire screen, which must not hide the control character in NVT mode.
        /// </summary>
        [TestMethod]
        public void SelectAllKeyMap()
        {
            var map = new Profile().KeyboardMap;
            var key = KeyMap<KeyboardMap>.Key(System.Windows.Forms.Keys.A, KeyboardModifier.Ctrl | KeyboardModifier.Mode3270);
            Assert.AreEqual("uKeyboardSelect(all)", map[key].Actions);
            Assert.IsFalse(map.ContainsKey(KeyMap<KeyboardMap>.Key(System.Windows.Forms.Keys.A, KeyboardModifier.Ctrl)));
            Assert.IsFalse(map.ContainsKey(KeyMap<KeyboardMap>.Key(System.Windows.Forms.Keys.A, KeyboardModifier.Ctrl | KeyboardModifier.ModeNvt)));
        }

        /// <summary>
        /// Test the default mappings for moving by words.
        /// </summary>
        [TestMethod]
        public void WordKeyMap()
        {
            var map = new Profile().KeyboardMap;
            Assert.AreEqual("uMoveWord(previous)", map[KeyMap<KeyboardMap>.Key(System.Windows.Forms.Keys.Left, KeyboardModifier.Ctrl | KeyboardModifier.Mode3270)].Actions);
            Assert.AreEqual("uMoveWord(next)", map[KeyMap<KeyboardMap>.Key(System.Windows.Forms.Keys.Right, KeyboardModifier.Ctrl | KeyboardModifier.Mode3270)].Actions);
        }
    }
}
