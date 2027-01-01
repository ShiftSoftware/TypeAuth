using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.Options;
using ShiftSoftware.TypeAuth.Core;
using System.Runtime.CompilerServices;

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

            authStateProvider.AuthenticationStateChanged += AuthStateProvider_AuthenticationStateChanged;
            MoveToFront(AuthStateProvider_AuthenticationStateChanged);
        }

        /// <summary>
        /// Blazor draws the pages again on the same event, and the handlers of an event run in the order in which they were added.
        /// This service is made when the first page asks for it, and Blazor added its own handler before that. So without this step
        /// the pages would draw themselves with the permissions from before the sign-in.
        /// </summary>
        private void MoveToFront(AuthenticationStateChangedHandler handler)
        {
            ref var handlers = ref Handlers(authStateProvider);

            handlers = handler + (handlers - handler);
        }

        // The list of handlers is private in .NET, and .NET has no public way to add a handler at the front.
        // The tests in BlazorSignIn.cs fail if a new version of .NET changes it.
        [UnsafeAccessor(UnsafeAccessorKind.Field, Name = nameof(AuthenticationStateProvider.AuthenticationStateChanged))]
        private static extern ref AuthenticationStateChangedHandler? Handlers(AuthenticationStateProvider provider);

        private void AuthStateProvider_AuthenticationStateChanged(Task<AuthenticationState> task)
        {
            BuildTypeAuthConext();
        }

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
