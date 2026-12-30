// <copyright file="PasteMovesCursorUnitTest.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using Microsoft.VisualStudio.TestTools.UnitTesting;

    /// <summary>
    /// Unit test for the option to move the cursor when pasting.
    /// </summary>
    [TestClass]
    public class PasteMovesCursorUnitTest
    {
        /// <summary>
        /// Test the default, which is what wx3270 has always done, and merging the option.
        /// </summary>
        [TestMethod]
        public void PasteMovesCursorMerge()
        {
            var profile = new Profile();
            Assert.IsTrue(profile.PasteMovesCursor);
            Assert.IsTrue(OptionsCrossbar.Merge(profile, new Profile { PasteMovesCursor = false }, ImportType.OtherSettingsReplace));
            Assert.IsFalse(profile.PasteMovesCursor);
        }
    }
}
