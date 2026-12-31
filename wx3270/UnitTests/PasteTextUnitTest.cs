// <copyright file="PasteTextUnitTest.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System.Linq;
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    /// <summary>
    /// Unit test for the <see cref="PasteText"/> class.
    /// </summary>
    [TestClass]
    public class PasteTextUnitTest
    {
        /// <summary>
        /// Test getting the cells of the screen.
        /// </summary>
        [TestMethod]
        public void PasteCells()
        {
            // Extended and character attributes, and a last field that continues at the top of the screen.
            Assert.AreEqual("II. A.II", Cells("00 41 SF(c0=e0)\n00 41 SFE(41=f0,c0=c0,42=f2) SA(42=f1) c3b1 SA(42=00) -"));
            Assert.AreEqual(" A.I.A  ", Cells("00 41 SF(c0=c0)\n00 SF(c0=e0) 41 00 00"));

            // No fields.
            Assert.AreEqual("III", Cells("00 41 00"));
        }

        /// <summary>
        /// Test a single line, which is limited by the field.
        /// </summary>
        [TestMethod]
        public void PasteSingleLine()
        {
            // Two fields with 3 cells and one with 2 rows, on a screen with 6 columns.
            var cells = Picture(".III--", ".III--", "--.III", "III.--", "---.II", "IIIIII");

            // Everything fits. A trailing end of line does not count.
            Assert.AreEqual("ABC", new PasteText("ABC\r\n", false).Split(1, 6, cells, out PasteText rest));
            Assert.IsNull(rest);

            // Several fields.
            Assert.AreEqual("ABC", new PasteText("ABCDEFG", false).Split(1, 6, cells, out rest));
            Assert.AreEqual("DEF", rest.Split(7, 6, cells, out rest));
            Assert.AreEqual("G", rest.Split(15, 6, cells, out rest));
            Assert.IsNull(rest);

            // A field with two rows, with and without a margin.
            Assert.AreEqual("ABC", new PasteText("ABCDEFG", false).Split(15, 6, cells, out rest));
            Assert.AreEqual("ABCDEF", new PasteText("ABCDEFG", true).Split(15, 6, cells, out rest));

            // The end of the screen.
            Assert.AreEqual("ABCDEF", new PasteText("ABCDEFG", false).Split(30, 6, cells, out rest));
        }

        /// <summary>
        /// Test a block, which is limited by the screen.
        /// </summary>
        [TestMethod]
        public void PasteBlock()
        {
            // Two of four lines fit, at the bottom of the screen.
            var cells = Picture("......", ".IIII.", ".IIII.", ".IIII.");
            Assert.AreEqual("1\r\n2\r\n", new PasteText("1\r\n2\r\n3\r\n4", false).Split(13, 6, cells, out PasteText rest));
            Assert.AreEqual("3\r\n4", rest.Split(7, 6, cells, out rest));
            Assert.IsNull(rest);

            // The last line of a block is still a block. Blank lines are not lost.
            Assert.AreEqual("1\n", new PasteText("1\n\n2", false).Split(19, 6, cells, out rest));
            Assert.IsTrue(rest.IsBlock);
            Assert.AreEqual("\n2", rest.Split(7, 6, cells, out _));

            // Lines that exactly fill the row do not skip the next one.
            Assert.AreEqual("ABCDE\nFGHIJ\n", new PasteText("ABCDE\nFGHIJ\nK", false).Split(13, 6, cells, out rest));
        }

        /// <summary>
        /// Test a block on a screen with protected lines, such as an editor with a short file.
        /// </summary>
        [TestMethod]
        public void PasteBlockProtected()
        {
            // The last two rows are protected.
            var cells = Picture(".IIII.", ".IIII.", ".-----", "------");
            Assert.AreEqual("1\n2\n", new PasteText("1\n2\n3\n4\n5", false).Split(1, 6, cells, out PasteText rest));
            Assert.AreEqual("3\n4\n", rest.Split(1, 6, cells, out rest));
            Assert.AreEqual("5", rest.Split(1, 6, cells, out rest));
            Assert.IsNull(rest);

            // An input field below the protected lines, such as a command line, does not count.
            cells = Picture(".IIII.", ".*END*", "      ", ".=>.II");
            Assert.AreEqual("1\n", new PasteText("1\n  2\n3 4 5\n6 7 8", false).Split(1, 6, cells, out rest));
            Assert.AreEqual("  2\n3 4 5\n6 7 8", rest.Split(1, 6, Picture("IIIIII", "IIIIII", "IIIIII"), out _));

            // A copy of the screen has the same protected text, so it is pasted as a whole.
            cells = Picture(".A:.II", ".B:...", "      ", ".C:.II");
            Assert.AreEqual(" A: 12\n B:\n\n C: 34", new PasteText(" A: 12\n B:\n\n C: 34", false).Split(0, 6, cells, out rest));
            Assert.IsNull(rest);

            // Blank lines on protected rows are not lost.
            cells = Picture(".IIII.", "      ", "*END* ");
            Assert.AreEqual("1\n", new PasteText("1\n\n3", false).Split(1, 6, cells, out rest));
            Assert.AreEqual("\n3", rest.Split(1, 6, Picture("IIIIII", "IIIIII"), out _));

            // Nothing fits.
            Assert.AreEqual(string.Empty, new PasteText("1\n2", false).Split(13, 6, cells, out rest));
            Assert.AreEqual("1\n2", rest.Split(1, 6, Picture("IIIIII", "IIIIII"), out _));

            // Only blank lines are left.
            new PasteText("1\n\n\n", false).Split(1, 6, cells, out rest);
            Assert.IsNull(rest);
        }

        /// <summary>
        /// Test text with tabs, which the emulator distributes across fields.
        /// </summary>
        [TestMethod]
        public void PasteTabs()
        {
            Assert.AreEqual("ABCDEF\tG", new PasteText("ABCDEF\tG", false).Split(1, 6, Picture(".III.I"), out PasteText rest));
            Assert.IsNull(rest);
        }

        /// <summary>
        /// Convert a picture of the screen to cells.
        /// </summary>
        /// <param name="rows">Rows, with an I for each cell that accepts input and a dot for each field attribute.</param>
        /// <returns>Cells.</returns>
        private static char?[] Picture(params string[] rows)
        {
            return string.Concat(rows).Select(c => c == 'I' ? (char?)null : c == '.' ? '\0' : c).ToArray();
        }

        /// <summary>
        /// Get a picture of the cells of the screen.
        /// </summary>
        /// <param name="buffer">Output of ReadBuffer(Ascii).</param>
        /// <returns>Picture, in the same format.</returns>
        private static string Cells(string buffer)
        {
            return string.Concat(PasteText.GetCells(buffer).Select(c => c == null ? 'I' : c == '\0' ? '.' : c));
        }
    }
}
