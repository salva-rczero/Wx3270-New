// <copyright file="DisplayOptionsUnitTest.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using Microsoft.VisualStudio.TestTools.UnitTesting;
    using Newtonsoft.Json;

    /// <summary>
    /// Unit test for the display options in the <see cref="Profile"/> class.
    /// </summary>
    [TestClass]
    public class DisplayOptionsUnitTest
    {
        /// <summary>
        /// Test the defaults, which also apply to profiles that pre-date the options.
        /// </summary>
        [TestMethod]
        public void DisplayOptionsDefaults()
        {
            foreach (var profile in new[] { new Profile(), JsonConvert.DeserializeObject<Profile>("{}") })
            {
                Assert.IsTrue(profile.ShowSelectionSize);
                Assert.IsFalse(profile.ShadeUnusedArea);
                Assert.IsFalse(profile.CenterScreen);
                Assert.IsFalse(profile.FitScreen);
                Assert.IsTrue(profile.DisableAnimations);
            }
        }

        /// <summary>
        /// Test saving and restoring the options.
        /// </summary>
        [TestMethod]
        public void DisplayOptionsSerialize()
        {
            var profile = JsonConvert.DeserializeObject<Profile>(JsonConvert.SerializeObject(Inverted()));
            VerifyInverted(profile);
        }

        /// <summary>
        /// Test merging the options.
        /// </summary>
        [TestMethod]
        public void DisplayOptionsMerge()
        {
            var profile = new Profile();
            Assert.IsFalse(OptionsCrossbar.Merge(profile, new Profile(), ImportType.OtherSettingsReplace));
            Assert.IsTrue(OptionsCrossbar.Merge(profile, Inverted(), ImportType.OtherSettingsReplace));
            VerifyInverted(profile);

            // Each option by itself needs a merge.
            Assert.IsTrue(OptionsCrossbar.Merge(new Profile(), new Profile { ShowSelectionSize = false }, ImportType.OtherSettingsReplace));
            Assert.IsTrue(OptionsCrossbar.Merge(new Profile(), new Profile { ShadeUnusedArea = true }, ImportType.OtherSettingsReplace));
            Assert.IsTrue(OptionsCrossbar.Merge(new Profile(), new Profile { CenterScreen = true }, ImportType.OtherSettingsReplace));
            Assert.IsTrue(OptionsCrossbar.Merge(new Profile(), new Profile { FitScreen = true }, ImportType.OtherSettingsReplace));
            Assert.IsTrue(OptionsCrossbar.Merge(new Profile(), new Profile { DisableAnimations = false }, ImportType.OtherSettingsReplace));
        }

        /// <summary>
        /// Create a profile with the opposite of each default.
        /// </summary>
        /// <returns>New profile.</returns>
        private static Profile Inverted()
        {
            return new Profile
            {
                ShowSelectionSize = false,
                ShadeUnusedArea = true,
                CenterScreen = true,
                FitScreen = true,
                DisableAnimations = false,
            };
        }

        /// <summary>
        /// Verify that a profile has the opposite of each default.
        /// </summary>
        /// <param name="profile">Profile to verify.</param>
        private static void VerifyInverted(Profile profile)
        {
            Assert.IsFalse(profile.ShowSelectionSize);
            Assert.IsTrue(profile.ShadeUnusedArea);
            Assert.IsTrue(profile.CenterScreen);
            Assert.IsTrue(profile.FitScreen);
            Assert.IsFalse(profile.DisableAnimations);
        }
    }
}
