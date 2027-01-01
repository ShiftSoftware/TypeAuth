using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;
using ShiftSoftware.TypeAuth.Core;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;

namespace ShiftSoftware.TypeAuth.Blazor.Services
{
    internal class BlazorTypeAuthService : TypeAuthContext, ITypeAuthService
    {
        private readonly AuthenticationStateProvider authStateProvider;
        private readonly TypeAuthBlazorOptions options;

        public BlazorTypeAuthService(AuthenticationStateProvider authStateProvider, IOptions<TypeAuthBlazorOptions> options)
        {
            this.authStateProvider = authStateProvider;
            this.options = options.Value;


            BuildTypeAuthConext();

            AddFirst(authStateProvider, RebuildTypeAuthContext);
            authStateProvider.AuthenticationStateChanged += ThrowIfTheRebuildFailed;
        }

        private ExceptionDispatchInfo? rebuildError;

        private void RebuildTypeAuthContext(Task<AuthenticationState> task)
        {
            rebuildError = null;

            try
            {
                BuildTypeAuthConext();
            }
            catch (Exception exception)
            {
                // Nobody knows who the user is now, so nothing is allowed. Blazor must still hear about the change and draw the pages again.
                // So the error waits for ThrowIfTheRebuildFailed.
                rebuildError = ExceptionDispatchInfo.Capture(exception);
                base.Init([], options.ActionTrees.ToArray());
            }
        }

        private void ThrowIfTheRebuildFailed(Task<AuthenticationState> task) => rebuildError?.Throw();

        /// <summary>
        /// Blazor draws the pages again on the same event, and the handlers of an event run in the order in which they were added.
        /// This service is made when the first page asks for it, and Blazor added its own handler before that. So without this step
        /// the pages would draw themselves with the permissions from before the sign-in.
        /// </summary>
        private static void AddFirst(AuthenticationStateProvider provider, AuthenticationStateChangedHandler handler)
        {
            ref var handlers = ref Handlers(provider);
            AuthenticationStateChangedHandler? current;

            // .NET adds a handler in the same way, so that a handler which another thread adds at the same time is not lost.
            do
                current = handlers;
            while (!ReferenceEquals(Interlocked.CompareExchange(ref handlers, handler + current, current), current));
        }

        // The list of handlers is private in .NET, and .NET has no public way to add a handler at the front.
        // The tests in BlazorSignIn.cs fail if a new version of .NET changes it.
        [UnsafeAccessor(UnsafeAccessorKind.Field, Name = nameof(AuthenticationStateProvider.AuthenticationStateChanged))]
        private static extern ref AuthenticationStateChangedHandler? Handlers(AuthenticationStateProvider provider);

        private bool disableTypeAuthBuild = false;
        private void BuildTypeAuthConext()
        {
            if (disableTypeAuthBuild)
                return;

            disableTypeAuthBuild = true;

            try
            {
                var state = authStateProvider.GetAuthenticationStateAsync().Result;
                var accessTrees = state.User?.Claims?
                    .Where(c => c.Type == TypeAuthClaimTypes.AccessTree)
                    .Select(x => x.Value).ToList();

                if (options.ActionTrees is not null && accessTrees is not null)
                    base.Init(accessTrees, options.ActionTrees.ToArray());
            }
            finally
            {
                disableTypeAuthBuild = false;
            }
        }
    }
}
