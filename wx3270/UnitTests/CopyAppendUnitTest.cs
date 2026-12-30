// <copyright file="CopyAppendUnitTest.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    /// <summary>
    /// Unit test for appending to the clipboard.
    /// </summary>
    [TestClass]
    public class CopyAppendUnitTest
    {
        /// <summary>
        /// Test combining the text on the clipboard with a new selection.
        /// </summary>
        [TestMethod]
        public void AppendLines()
        {
            Assert.AreEqual("new", SelectionManager.AppendLines(string.Empty, "new"));
            Assert.AreEqual("old\r\nnew", SelectionManager.AppendLines("old", "new"));
            Assert.AreEqual("old\r\nnew", SelectionManager.AppendLines("old\r\n", "new"));
            Assert.AreEqual("1\r\n2\r\n3\r\n4", SelectionManager.AppendLines("1\r\n2", "3\r\n4"));
        }
    }
}
