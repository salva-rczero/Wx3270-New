// <copyright file="PasteTextUnitTest.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System.Collections.Generic;
    using System.Linq;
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
            Assert.AreEqual(172, FieldEnd(169, "SFE(41=f0,c0=c0) SA(42=f1) 41 c3b1 SA(42=00) -"));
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
            Assert.AreEqual("ABC", new PasteText("ABC\r\n", false).SplitLine(10, 80, 1920, 13, out PasteText rest));
            Assert.IsNull(rest);
            Assert.AreEqual(12, new PasteText("ABC\r\n", false).GetLastCell(10, 80));

            // Three fields.
            Assert.AreEqual("ABC", new PasteText("ABCDEFG", false).SplitLine(10, 80, 1920, 13, out rest));
            Assert.AreEqual("DEF", rest.SplitLine(90, 80, 1920, 93, out rest));
            Assert.AreEqual("G", rest.SplitLine(170, 80, 1920, 173, out rest));
            Assert.IsNull(rest);

            // A field with two rows, with and without a margin.
            Assert.AreEqual("ABCD", new PasteText("ABCDEFG", false).SplitLine(78, 80, 1920, 160, out rest));
            Assert.AreEqual("ABCDEFG", new PasteText("ABCDEFG", true).SplitLine(78, 80, 1920, 160, out rest));

            // A field that wraps from the end of the screen to the top, and no fields.
            Assert.AreEqual("AB", new PasteText("ABC", false).SplitLine(1918, 80, 1920, 1925, out rest));
            Assert.AreEqual("AB", new PasteText("ABC", false).SplitLine(3, 80, 1920, 1925, out rest));
            Assert.AreEqual("AB", new PasteText("ABC", false).SplitLine(1918, 80, 1920, null, out rest));
        }

        /// <summary>
        /// Test a block, which is limited by the screen.
        /// </summary>
        [TestMethod]
        public void PasteBlock()
        {
            // Two of four lines fit, at the bottom of the screen.
            Check("1\r\n2\r\n3\r\n4", 13, "1\r\n2\r\n", "3\r\n4", "      ", " IIII ", " IIII ", " IIII ");
            Check("3\r\n4", 7, "3\r\n4", null, "      ", " IIII ", " IIII ", " IIII ");

            // Blank lines are not lost. The last line of a block is still a block.
            var rest = Check("1\n\n2", 19, "1\n", "\n2", "      ", " IIII ", " IIII ", " IIII ");
            Assert.IsTrue(rest.IsBlock);

            // Lines that exactly fill the row do not skip the next one.
            Check("ABCDE\nFGHIJ\nK", 13, "ABCDE\nFGHIJ\n", "K", "      ", " IIII ", " IIIII", " IIIII");

            // A line that continues past the end of the screen.
            Check("1\nABCDEFG", 13, "1\nABCDE", "FG", "      ", " IIIII", " IIIII", " IIIII");

            // Only blank lines are left.
            Check("1\n2\n\n\n", 13, "1\n2\n", null, "      ", " IIII ", " IIII ", " IIII ");

            // No fields.
            Assert.AreEqual("1\n2\n", new PasteText("1\n2\n3", false).SplitBlock(1, 6, "ABCDEFABCDEF", null, null, out rest));
        }

        /// <summary>
        /// Test a block on a screen with protected lines, such as an editor with a short file.
        /// </summary>
        [TestMethod]
        public void PasteBlockProtected()
        {
            Check("1\n2\n3\n4\n5", 1, "1\n2\n", "3\n4\n5", " IIII ", " IIII ", " *END*", "      ");

            // An input field below the protected lines, such as a command line, does not count. Neither if the line is indented.
            Check("1\n  2\n3 4 5\n6 7 8", 1, "1\n", "  2\n3 4 5\n6 7 8", " IIII ", " *END*", "      ", " => II");
            Check("1\n   8", 1, "1\n", "   8", " IIII ", " => II");

            // A copy of the screen has the same protected text, so it is pasted as a whole.
            Check(" A: 12\n B:\n\n C: 34", 0, " A: 12\n B:\n\n C: 34", null, " A: II", " B:   ", "      ", " C: II");
            Check(" X\n    12", 0, " X\n    12", null, " x    ", "    II");

            // Blank lines on protected rows are not lost.
            Check("1\n\n3", 1, "1\n", "\n3", " IIII ", "      ", " *END*");

            // Nothing fits.
            Check("1\n2", 7, string.Empty, "1\n2", " IIII ", "      ", " *END*");
        }

        /// <summary>
        /// Test a block with tabs, which move to the next field. In an editor, that is on the next row.
        /// </summary>
        [TestMethod]
        public void PasteBlockTabs()
        {
            // The margin moves the text from the line command to the data.
            Check("1\n\t2\n3\n4", 4, "1\n\t2\n", "3\n4", " II II", " II II", " II II");
            Check("1\n\t2\n\t3\n4", 4, "1\n\t2\n", "\t3\n4", " II II", " II II", " II II", " II II", " *END*");
            Check("1\n\n\t2", 4, "1\n\n", "\t2", " II II", " II II");

            // Several fields on a row, and a tab after the last one.
            Check("1\t2\n3\t4", 1, "1\t2\n3\t4", null, " I I  ", " I I  ");
            Check("1\t2\n3\t4", 1, "1\t2\n3", "\t4", " I I  ", " I    ");
            Check("1\t2\t3\n4", 1, "1\t2", "\t3\n4", " I I  ");
        }

        /// <summary>
        /// Paste a block on a picture of the screen.
        /// </summary>
        /// <param name="text">Text to paste.</param>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="fits">Text that is expected to fit.</param>
        /// <param name="left">Text that is expected to be left, or null.</param>
        /// <param name="rows">Rows of the screen, with an I for each cell that accepts input.</param>
        /// <returns>Rest of the text.</returns>
        private static PasteText Check(string text, int cursor, string fits, string left, params string[] rows)
        {
            var screen = string.Concat(rows);
            var paste = new PasteText(text, false);
            var fields = Enumerable.Range(cursor + 1, screen.Length - cursor - 1).Where(cell => screen[cell] == 'I' && screen[cell - 1] != 'I').ToArray();
            var input = new HashSet<int>(paste.GetLineCells(cursor, rows[0].Length, screen.Length, fields).Where(cell => screen[cell] == 'I'));
            Assert.AreEqual(fits, paste.SplitBlock(cursor, rows[0].Length, screen, input, fields, out PasteText rest));
            Assert.AreEqual(left, rest?.ToString());
            return rest;
        }

        /// <summary>
        /// Get the end of a field.
        /// </summary>
        /// <param name="cursor">Cursor offset.</param>
        /// <param name="contents">Field contents.</param>
        /// <returns>End of the field, or null.</returns>
        private static int? FieldEnd(int cursor, string contents)
        {
            var field = $"Start1: 3 9\nStartOffset: 168\nCursor1: 3 10\nCursorOffset: {cursor}\nContents: {contents}";
            return PasteText.TryGetFieldEnd(field, out int end) ? end : (int?)null;
        }
    }
}
