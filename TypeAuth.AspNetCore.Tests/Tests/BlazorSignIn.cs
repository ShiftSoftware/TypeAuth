using System.Security.Claims;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using MyShop;
using ShiftSoftware.TypeAuth.Blazor.Extensions;
using ShiftSoftware.TypeAuth.Core;

namespace ShiftSoftware.TypeAuth.AspNetCore.Tests.Tests;

/// <summary>
/// A page that is on the screen shows the new permissions after a sign-in and a sign-out.
/// </summary>
public class BlazorSignIn
{
    private const string CanSave = """{ "ShopActions": { "Invoices": ["r", "w"] } }""";

    /// <summary>The ways to give the sign-in state to the pages. Each one draws a page that uses the state again after a sign-in.</summary>
    public enum App { Component, ServiceBeforeTypeAuth, ServiceAfterTypeAuth, PageAfterSignIn }

    [Theory]
    [InlineData(App.Component)]
    [InlineData(App.ServiceBeforeTypeAuth)]
    [InlineData(App.ServiceAfterTypeAuth)]
    public async Task ThePageShowsTheNewPermissions(App app)
    {
        await using var screen = await Screen.Open(app);
        Assert.Equal("No button", screen.Text);

        await screen.SignIn(CanSave);
        Assert.Equal("Save", screen.Text);

        await screen.SignIn();
        Assert.Equal("No button", screen.Text);

        await screen.SignIn(CanSave);
        Assert.Equal("Save", screen.Text);
    }

    [Theory]
    [InlineData(App.Component)]
    [InlineData(App.ServiceBeforeTypeAuth)]
    [InlineData(App.ServiceAfterTypeAuth)]
    public async Task ASignInBeforeTheFirstPageCounts(App app)
    {
        await using var screen = await Screen.Open(app, accessTrees: CanSave);

        Assert.Equal("Save", screen.Text);
    }

    [Fact]
    public async Task APageThatOpensWithTheSignInStartsWithTheNewPermissions()
    {
        // A page can load data or go to another page when it starts, and it starts only one time.
        await using var screen = await Screen.Open(App.PageAfterSignIn);
        Assert.Equal("No button", screen.Text);

        await screen.SignIn(CanSave);
        Assert.Equal("Save, and it started with Save", screen.Text);
    }

    [Fact]
    public async Task TheOtherListenersStillHearEachSignInOneTime()
    {
        await using var services = Services(App.Component).BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var state = (SignInState)scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>();
        var heard = new List<string>();
        ITypeAuthService? typeAuth = null;

        state.AuthenticationStateChanged += _ => heard.Add("first " + typeAuth!.CanWrite(ShopActions.Invoices));
        state.AuthenticationStateChanged += _ => heard.Add("second " + typeAuth!.CanWrite(ShopActions.Invoices));
        typeAuth = scope.ServiceProvider.GetRequiredService<ITypeAuthService>();
        state.AuthenticationStateChanged += _ => heard.Add("third " + typeAuth.CanWrite(ShopActions.Invoices));

        state.Change(CanSave);

        Assert.Equal(["first True", "second True", "third True"], heard);
    }

    [Theory]
    [InlineData(App.Component)]
    [InlineData(App.ServiceBeforeTypeAuth)]
    [InlineData(App.ServiceAfterTypeAuth)]
    public async Task ABrokenSignInAllowsNothingAndThePageShowsIt(App app)
    {
        await using var screen = await Screen.Open(app, accessTrees: CanSave);
        Assert.Equal("Save", screen.Text);

        // The provider gets the error, as with each other listener that fails.
        await Assert.ThrowsAnyAsync<Exception>(() => screen.SignIn(CanSave, "not JSON"));
        Assert.Equal("No button", screen.Text);

        await screen.SignIn(CanSave);
        Assert.Equal("Save", screen.Text);
    }

    [Fact]
    public async Task ASignOutOnAnotherThreadCounts()
    {
        // On a server, a check in the background can sign a user out.
        await using var screen = await Screen.Open(App.Component, accessTrees: CanSave);

        await Task.Run(screen.SignOutOutsideTheRenderer);

        Assert.Equal("No button", screen.Text);
    }

    [Fact]
    public async Task AListenerThatAnotherThreadAddsIsNotLost()
    {
        await using var services = Services(App.Component).BuildServiceProvider();

        for (var round = 0; round < 5_000; round++)
        {
            await using var scope = services.CreateAsyncScope();
            var state = (SignInState)scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>();
            var heard = 0;
            using var start = new Barrier(2);
            var other = Task.Run(() =>
            {
                start.SignalAndWait();
                for (var i = 0; i < 20; i++)
                    state.AuthenticationStateChanged += _ => heard++;
            });

            start.SignalAndWait();
            scope.ServiceProvider.GetRequiredService<ITypeAuthService>();
            await other;
            state.Change();

            Assert.Equal(20, heard);
        }
    }

    [Fact]
    public async Task ItWorksWithoutAPage()
    {
        await using var services = new ServiceCollection()
            .AddScoped<AuthenticationStateProvider, SignInState>()
            .AddTypeAuth(o => o.AddActionTree<ShopActions>())
            .BuildServiceProvider();
        await using var scope = services.CreateAsyncScope();
        var typeAuth = scope.ServiceProvider.GetRequiredService<ITypeAuthService>();
        var state = (SignInState)scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>();

        Assert.False(typeAuth.CanWrite(ShopActions.Invoices));

        state.Change(CanSave);

        Assert.True(typeAuth.CanWrite(ShopActions.Invoices));
    }

    [Fact]
    public async Task EachUserOnAServerHasTheirOwnPermissions()
    {
        await using var services = Services(App.Component).BuildServiceProvider();
        await using var first = await Screen.Open(services, App.Component);
        await using var second = await Screen.Open(services, App.Component);

        await first.SignIn(CanSave);

        Assert.Equal("Save", first.Text);
        Assert.Equal("No button", second.Text);
    }

    private static ServiceCollection Services(App app)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddScoped<AuthenticationStateProvider, SignInState>();

        if (app == App.ServiceBeforeTypeAuth)
            services.AddCascadingAuthenticationState();

        services.AddTypeAuth(o => o.AddActionTree<ShopActions>());

        if (app == App.ServiceAfterTypeAuth)
            services.AddCascadingAuthenticationState();

        return services;
    }

    /// <summary>One user with one page open.</summary>
    private sealed class Screen(AsyncServiceScope scope, HtmlRenderer renderer, ServiceProvider? owned) : IAsyncDisposable
    {
        private HtmlRootComponentText? page;

        public string Text => renderer.Dispatcher.InvokeAsync(() => page!.Read()).Result;

        public static Task<Screen> Open(App app, params string[] accessTrees)
        {
            var provider = Services(app).BuildServiceProvider(validateScopes: true);

            return Open(provider, app, provider, accessTrees);
        }

        public static async Task<Screen> Open(ServiceProvider services, App app, ServiceProvider? owned = null, params string[] accessTrees)
        {
            var scope = services.CreateAsyncScope();
            ((SignInState)scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>()).Change(accessTrees);

            var screen = new Screen(scope, new HtmlRenderer(scope.ServiceProvider, NullLoggerFactory.Instance), owned);
            await screen.Draw(app);

            return screen;
        }

        private Task Draw(App app) => renderer.Dispatcher.InvokeAsync(async () =>
        {
            var root = app switch
            {
                App.Component => await renderer.RenderComponentAsync<AppWithComponent<Page>>(),
                App.PageAfterSignIn => await renderer.RenderComponentAsync<AppWithComponent<PageAfterSignIn>>(),
                _ => await renderer.RenderComponentAsync<Page>(),
            };
            page = new(root.ToHtmlString);
        });

        /// <summary>Signs in with these access trees. No access tree is a sign-out.</summary>
        public Task SignIn(params string[] accessTrees) =>
            renderer.Dispatcher.InvokeAsync(() => ((SignInState)scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>()).Change(accessTrees));

        public void SignOutOutsideTheRenderer() => ((SignInState)scope.ServiceProvider.GetRequiredService<AuthenticationStateProvider>()).Change();

        public async ValueTask DisposeAsync()
        {
            await renderer.DisposeAsync();
            await scope.DisposeAsync();

            if (owned is not null)
                await owned.DisposeAsync();
        }
    }

    private sealed record HtmlRootComponentText(Func<string> Read);

    private sealed class SignInState : AuthenticationStateProvider
    {
        private AuthenticationState current = new(new ClaimsPrincipal(new ClaimsIdentity()));

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(current);

        public void Change(params string[] accessTrees)
        {
            var claims = accessTrees.Select(x => new Claim(TypeAuthClaimTypes.AccessTree, x));
            current = new(new ClaimsPrincipal(new ClaimsIdentity(claims, accessTrees.Length > 0 ? "Test" : null)));

            NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
        }
    }

    private sealed class AppWithComponent<TPage> : ComponentBase where TPage : IComponent
    {
        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<CascadingAuthenticationState>(0);
            builder.AddAttribute(1, nameof(CascadingAuthenticationState.ChildContent), (RenderFragment)(child =>
            {
                child.OpenComponent<TPage>(0);
                child.CloseComponent();
            }));
            builder.CloseComponent();
        }
    }

    private sealed class Page : ComponentBase
    {
        [Inject]
        private ITypeAuthService TypeAuth { get; set; } = default!;

        [CascadingParameter]
        private Task<AuthenticationState>? SignIn { get; set; }

        protected override void BuildRenderTree(RenderTreeBuilder builder) =>
            builder.AddContent(0, TypeAuth.CanWrite(ShopActions.Invoices) ? "Save" : "No button");
    }

    /// <summary>As with a login page: the page itself opens only after the sign-in.</summary>
    private sealed class PageAfterSignIn : ComponentBase
    {
        [CascadingParameter]
        private Task<AuthenticationState> SignIn { get; set; } = default!;

        protected override void BuildRenderTree(RenderTreeBuilder builder)
        {
            builder.OpenComponent<Page>(0);
            builder.CloseComponent();

            if (SignIn.Result.User.Identity?.IsAuthenticated == true)
            {
                builder.OpenComponent<Started>(1);
                builder.CloseComponent();
            }
        }
    }

    private sealed class Started : ComponentBase
    {
        private bool canSave;

        [Inject]
        private ITypeAuthService TypeAuth { get; set; } = default!;

        protected override void OnInitialized() => canSave = TypeAuth.CanWrite(ShopActions.Invoices);

        protected override void BuildRenderTree(RenderTreeBuilder builder) =>
            builder.AddContent(0, canSave ? ", and it started with Save" : ", and it started with No button");
    }
}
