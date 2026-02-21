namespace Store.WebAssembly
{
    /// <summary>
    /// Provides a static holder for the root <see cref="IServiceProvider"/> in the WebAssembly project.
    /// </summary>
    /// <remarks>
    /// This is mainly used to expose the application's dependency injection container to static 
    /// methods (e.g., JSInvokable methods) that cannot use constructor injection directly.
    /// <para>
    /// The <see cref="Services"/> property is initialized once in <c>Program.cs</c> after 
    /// the application host is built:
    /// <code>
    /// AppServices.Services = host.Services;
    /// </code>
    /// </para>
    /// </remarks>
    public static class AppServices
    {
        public static IServiceProvider Services { get; set; } = default!;
    }
}
