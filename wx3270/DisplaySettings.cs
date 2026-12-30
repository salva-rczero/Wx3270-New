// <copyright file="DisplaySettings.cs" company="Paul Mattes">
// Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System;
    using System.Windows.Forms;
    using I18nBase;

    /// <summary>
    /// The Display tab in the settings dialog.
    /// </summary>
    public partial class Settings
    {
        /// <summary>
        /// Static localization.
        /// </summary>
        [I18nInit]
        public static void LocalizeDisplaySettings()
        {
            // Set up the tour.
#pragma warning disable SA1118 // Parameter should not span multiple lines
#pragma warning disable SA1137 // Elements should have the same indentation

            // Global instructions.
            I18n.LocalizeGlobal(Tour.TitleKey(nameof(Settings), nameof(displayTab)), "Tour: Display settings");
            I18n.LocalizeGlobal(
                Tour.BodyKey(nameof(Settings), nameof(displayTab)),
@"Use this tab to change how wx3270 displays the 3270 screen and its own windows.");

#pragma warning restore SA1137 // Elements should have the same indentation
#pragma warning restore SA1118 // Parameter should not span multiple lines
        }

        /// <summary>
        /// Set a display option in a profile.
        /// </summary>
        /// <param name="profile">Profile to modify.</param>
        /// <param name="settingName">Setting name.</param>
        /// <param name="value">New value.</param>
        private static void SetDisplayOption(Profile profile, string settingName, bool value)
        {
            switch (settingName)
            {
                case ChangeKeyword.ShowSelectionSize:
                    profile.ShowSelectionSize = value;
                    break;
                case ChangeKeyword.ShadeUnusedArea:
                    profile.ShadeUnusedArea = value;
                    break;
                case ChangeKeyword.CenterScreen:
                    profile.CenterScreen = value;
                    break;
                case ChangeKeyword.FitScreen:
                    profile.FitScreen = value;
                    break;
                case ChangeKeyword.DisableAnimations:
                    profile.DisableAnimations = value;
                    break;
            }
        }

        /// <summary>
        /// Initialize the Display tab.
        /// </summary>
        private void DisplayTabInit()
        {
            this.ProfileManager.AddChangeTo(this.DisplayProfileChange);

            // Register our tour.
            var nodes = new[]
            {
                ((Control)this.displayTab, (int?)null, Orientation.Centered),
            };
            this.RegisterTour(this.displayTab, nodes);
        }

        /// <summary>
        /// The profile changed. Set up the display options.
        /// </summary>
        /// <param name="oldProfile">Old profile.</param>
        /// <param name="newProfile">New profile.</param>
        private void DisplayProfileChange(Profile oldProfile, Profile newProfile)
        {
            this.displayTab.Enabled = newProfile.ProfileType == ProfileType.Full;
            var checkBoxes = new[]
            {
                (this.showSelectionSizeCheckBox, newProfile.ShowSelectionSize),
                (this.shadeUnusedAreaCheckBox, newProfile.ShadeUnusedArea),
                (this.centerScreenCheckBox, newProfile.CenterScreen),
                (this.fitScreenCheckBox, newProfile.FitScreen),
                (this.disableAnimationsCheckBox, newProfile.DisableAnimations),
            };
            foreach (var box in checkBoxes)
            {
                this.SafeControlModify(box.Item1, () => box.Item1.Checked = box.Item2);
            }
        }

        /// <summary>
        /// One of the display option checkboxes changed state.
        /// </summary>
        /// <param name="sender">Event sender.</param>
        /// <param name="e">Event arguments.</param>
        private void DisplayCheckBoxChanged(object sender, EventArgs e)
        {
            // Ignore changes that did not come from the user.
            if (!(sender is CheckBox checkBox) || this.lockedControls.Contains(checkBox))
            {
                return;
            }

            var settingName = (string)checkBox.Tag;
            this.ProfileManager.PushAndSave(
                (current) => SetDisplayOption(current, settingName, checkBox.Checked),
                ChangeName(settingName));
        }
    }
}
