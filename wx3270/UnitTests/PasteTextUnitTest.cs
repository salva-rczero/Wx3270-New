// <copyright file="PasteTextUnitTest.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    /// <summary>
    /// Unit test for the <see cref="PasteText"/> class.
    /// </summary>
    [TestClass]
    public class PasteTextUnitTest
    {
        /// <summary>
        /// Test finding the end of a field.
        /// </summary>
        [TestMethod]
        public void PasteFieldEnd()
        {
            Assert.AreEqual(172, FieldEnd(169, "SF(c0=c0) 00 41 00"));
            Assert.AreEqual(172, FieldEnd(169, "SFE(c0=c0,41=f0) SA(42=f1) 41 c3b1 SA(42=00) -"));
            Assert.IsNull(FieldEnd(169, "SF(c0=e0) 00 41 00"));
            Assert.IsNull(FieldEnd(168, "SF(c0=c0) 00 41 00"));
        }

        /// <summary>
        /// Test a single line, which is limited by the field.
        /// </summary>
        [TestMethod]
        public void PasteSingleLine()
        {
            // Everything fits. A trailing end of line does not count.
            Assert.AreEqual("ABC", new PasteText("ABC\r\n", false).Split(10, 24, 80, 13, out PasteText rest));
            Assert.IsNull(rest);

            // Three fields.
            Assert.AreEqual("ABC", new PasteText("ABCDEFG", false).Split(10, 24, 80, 13, out rest));
            Assert.AreEqual("DEF", rest.Split(90, 24, 80, 93, out rest));
            Assert.AreEqual("G", rest.Split(170, 24, 80, 173, out rest));
            Assert.IsNull(rest);

            // A field with two rows, with and without a margin.
            Assert.AreEqual("ABCD", new PasteText("ABCDEFG", false).Split(78, 24, 80, 160, out rest));
            Assert.AreEqual("ABCDEFG", new PasteText("ABCDEFG", true).Split(78, 24, 80, 160, out rest));

            // A field that wraps from the end of the screen to the top.
            Assert.AreEqual("AB", new PasteText("ABC", false).Split(1918, 24, 80, 1925, out rest));
            Assert.AreEqual("AB", new PasteText("ABC", false).Split(3, 24, 80, 1925, out rest));
        }

        /// <summary>
        /// Test a block, which is limited by the screen.
        /// </summary>
        [TestMethod]
        public void PasteBlock()
        {
            // Two of four lines fit, at the bottom of the screen.
            Assert.AreEqual("1\r\n2\r\n", new PasteText("1\r\n2\r\n3\r\n4", false).Split(1770, 24, 80, null, out PasteText rest));
            Assert.AreEqual("3\r\n4", rest.Split(10, 24, 80, null, out rest));
            Assert.IsNull(rest);

            // The last line of a block is still a block. Blank lines are not lost.
            new PasteText("1\n\n2", false).Split(1850, 24, 80, null, out rest);
            Assert.IsTrue(rest.IsBlock);
            Assert.AreEqual("\n2", rest.Split(10, 24, 80, null, out _));

            // Lines that exactly fill the row do not skip the next one.
            Assert.AreEqual("AB\nCD\n", new PasteText("AB\nCD\nEF", false).Split(1838, 24, 80, null, out rest));
        }

        /// <summary>
        /// Test text with tabs, which the emulator distributes across fields.
        /// </summary>
        [TestMethod]
        public void PasteTabs()
        {
            Assert.AreEqual("ABCDEF\tG", new PasteText("ABCDEF\tG", false).Split(10, 24, 80, 13, out PasteText rest));
            Assert.IsNull(rest);
        }

        /// <summary>
        /// Get the end of a field.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="contents">Field contents.</param>
        /// <returns>End of the field, or null.</returns>
        private static int? FieldEnd(int cursor, string contents)
        {
            PasteText.TryGetFieldEnd($"Start1: 3 9\nStartOffset: 168\nCursor1: 3 10\nCursorOffset: {cursor}\nContents: {contents}", out int? end);
            return end;
        }
    }
}
