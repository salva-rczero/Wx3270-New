// <copyright file="SerialPassthru.cs" company="Paul Mattes">
//     Copyright (c) Paul Mattes. All rights reserved.
// </copyright>

namespace Wx3270
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    using Wx3270.Contracts;

    /// <summary>
    /// Runs asynchronous pass-through actions one at a time.
    /// </summary>
    /// <remarks>
    /// These actions query the emulator and then act on the answer, so the ones from an auto-repeating key cannot overlap.
    /// </remarks>
    public class SerialPassthru
    {
        /// <summary>
        /// Application context.
        /// </summary>
        private readonly Wx3270App app;

        /// <summary>
        /// Pass-through tags and start methods of the requests. The first one is running and the others are waiting for it.
        /// </summary>
        private readonly Queue<Tuple<string, Action>> requests = new Queue<Tuple<string, Action>>();

        /// <summary>
        /// Initializes a new instance of the <see cref="SerialPassthru"/> class.
        /// </summary>
        /// <param name="app">Application context.</param>
        public SerialPassthru(Wx3270App app)
        {
            this.app = app;
        }

        /// <summary>
        /// Run a 3270-mode request when the previous ones are complete.
        /// </summary>
        /// <param name="actionName">Action name, for error messages.</param>
        /// <param name="tag">Pass-through tag.</param>
        /// <param name="start">Method to start the request, which must end with a call to <see cref="Complete"/>.</param>
        /// <param name="result">Returned result.</param>
        /// <returns>Pass-through result.</returns>
        public PassthruResult Run(string actionName, string tag, Action start, out string result)
        {
            if (Wx3270App.ModifierModeFromConnectionState(this.app.ConnectionState) != KeyboardModifier.Mode3270)
            {
                result = actionName + " is only valid in 3270 mode";
                return PassthruResult.Failure;
            }

            result = string.Empty;
            this.requests.Enqueue(new Tuple<string, Action>(tag, start));
            if (this.requests.Count == 1)
            {
                this.Start();
            }

            return PassthruResult.Pending;
        }

        /// <summary>
        /// Complete the current request and start the next one.
        /// </summary>
        /// <param name="success">True if the request succeeded.</param>
        /// <param name="result">Result text.</param>
        public void Complete(bool success, string result)
        {
            this.app.BackEnd.PassthruComplete(success, result, this.requests.Dequeue().Item1);
            if (this.requests.Any())
            {
                this.Start();
            }
        }

        /// <summary>
        /// Start the first request in the queue.
        /// </summary>
        private void Start()
        {
            if (this.app.OiaState.Lock != Lock.Unlocked)
            {
                // Nothing can be done now.
                this.Complete(true, string.Empty);
                return;
            }

            this.requests.Peek().Item2();
        }
    }
}
