// <copyright file="Extensions.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Windows.Forms;

    /// <summary>
    /// Various extensions.
    /// </summary>
    public static class Extensions
    {
        /// <summary>
        /// The live forms that hide without a transition.
        /// </summary>
        private static readonly HashSet<Form> TransitionForms = new HashSet<Form>();

        /// <summary>
        /// True if transitions are disabled.
        /// </summary>
        private static bool transitionsDisabled = true;

        /// <summary>
        /// Disable the Desktop Window Manager transitions (animations) for a form, unless the user wants them.
        /// </summary>
        /// <param name="form">Form to modify.</param>
        /// <remarks>
        /// This works around a Windows 11 bug. If an owned window is hidden with a transition, it still appears in the
        /// full-size preview of its owner that is displayed when hovering over the owner's taskbar thumbnail.
        /// It should be called for any owned form that is hidden, rather than destroyed, when it is closed.
        /// </remarks>
        public static void DisableTransitions(this Form form)
        {
            // The handle can be re-created during the lifetime of the form, so set the attribute each time that happens.
            form.HandleCreated += (sender, e) => SetTransitionsDisabled(form);
            form.Disposed += (sender, e) => TransitionForms.Remove(form);
            TransitionForms.Add(form);
            if (form.IsHandleCreated)
            {
                SetTransitionsDisabled(form);
            }
        }

        /// <summary>
        /// Change whether transitions are disabled, for all of the forms that called <see cref="DisableTransitions"/>.
        /// </summary>
        /// <param name="disabled">True to disable transitions.</param>
        public static void ChangeTransitions(bool disabled)
        {
            transitionsDisabled = disabled;
            foreach (var form in TransitionForms.Where(f => f.IsHandleCreated))
            {
                SetTransitionsDisabled(form);
            }
        }

        /// <summary>
        /// Join folder names in a tree node's path.
        /// </summary>
        /// <param name="treeNode">Tree node.</param>
        /// <returns>Joined path.</returns>
        /// <remarks>
        /// This is used as the name of each TreeView node. It compresses folder nodes into a single component,
        /// separated by the TreeView's separator character '*' from the optional profile and host names.
        /// </remarks>
        public static string JoinedFullPath(this TreeNode treeNode)
        {
            // Create a stack of the nodes, all the way from the root.
            var stack = new Stack<TreeNode>();
            var node = treeNode;
            do
            {
                stack.Push(node);
                node = node.Parent;
            }
            while (node != null);

            // Join the folders with the system directory separator, and everything else with the TreeView path separator.
            return string.Join(
                treeNode.TreeView.PathSeparator,
                new[]
                {
                    string.Join(Path.DirectorySeparatorChar.ToString(), stack.TakeWhile(n => n is FolderTreeNode).Select(n => n.Text)),
                }.Concat(stack.SkipWhile(n => n is FolderTreeNode).Select(n => n.Text)));
        }

        /// <summary>
        /// Remove a control from a parent.
        /// </summary>
        /// <param name="control">Control to remove.</param>
        public static void RemoveFromParent(this Control control)
        {
            control.Parent?.Controls.Remove(control);
        }

        /// <summary>
        /// Remove a tool strip menu item from its owner.
        /// </summary>
        /// <param name="item">Item to remove.</param>
        public static void RemoveFromOwner(this ToolStripMenuItem item)
        {
            item.Owner?.Items.Remove(item);
        }

        /// <summary>
        /// Set the Desktop Window Manager attribute that controls transitions.
        /// </summary>
        /// <param name="form">Form to modify.</param>
        private static void SetTransitionsDisabled(Form form)
        {
            // Failure is harmless, so the result is ignored.
            var disabled = transitionsDisabled ? 1 : 0;
            _ = NativeMethods.DwmSetWindowAttribute(form.Handle, NativeMethods.DWMWA_TRANSITIONS_FORCEDISABLED, ref disabled, sizeof(int));
        }
    }
}
