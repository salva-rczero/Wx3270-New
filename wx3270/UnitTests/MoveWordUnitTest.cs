// <copyright file="MoveWordUnitTest.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    /// <summary>
    /// Unit test for the <see cref="MoveWord"/> class.
    /// </summary>
    [TestClass]
    public class MoveWordUnitTest
    {
        /// <summary>
        /// Test moving forward and backward, including wrapping around the screen.
        /// </summary>
        [TestMethod]
        public void NextAndPrevious()
        {
            var image = new ScreenImage();
            Write(image, 1, 0, "one two,three, A.B");
            Write(image, 1, 77, "end");
            Write(image, 2, 0, "begin");

            // Separators are blanks and commas, but not periods, and a new row starts a new word.
            var expected = new[] { "1,0", "1,4", "1,8", "1,15", "1,77", "2,0", "1,0" };
            for (var i = 0; i < expected.Length - 1; i++)
            {
                Assert.AreEqual(expected[i + 1], Move(image, expected[i], true));
                Assert.AreEqual(expected[i], Move(image, expected[i + 1], false));
            }

            // From the middle of a word, go back to its beginning.
            Assert.AreEqual("1,8", Move(image, "1,10", false));
            Assert.AreEqual("1,15", Move(image, "1,10", true));

            // From a separator.
            Assert.AreEqual("1,4", Move(image, "1,7", false));
            Assert.AreEqual("1,8", Move(image, "1,7", true));
        }

        /// <summary>
        /// Test a screen with no words.
        /// </summary>
        [TestMethod]
        public void NoWords()
        {
            var image = new ScreenImage();
            Assert.AreEqual("none", Move(image, "5,5", true));
            Write(image, 0, 0, " , ,");
            Assert.AreEqual("none", Move(image, "5,5", false));
        }

        /// <summary>
        /// Write text on the screen.
        /// </summary>
        /// <param name="image">Screen image.</param>
        /// <param name="row0">Row, 0-origin.</param>
        /// <param name="column0">Column, 0-origin.</param>
        /// <param name="text">Text to write.</param>
        private static void Write(ScreenImage image, int row0, int column0, string text)
        {
            foreach (var c in text)
            {
                image.Image[row0, column0++].Text = c;
            }
        }

        /// <summary>
        /// Move by one word.
        /// </summary>
        /// <param name="image">Screen image.</param>
        /// <param name="from">Starting row and column.</param>
        /// <param name="forward">True to move forward.</param>
        /// <returns>Ending row and column.</returns>
        private static string Move(ScreenImage image, string from, bool forward)
        {
            var row0 = int.Parse(from.Split(',')[0]);
            var column0 = int.Parse(from.Split(',')[1]);
            return MoveWord.Find(image, ref row0, ref column0, forward) ? $"{row0},{column0}" : "none";
        }
    }
}
