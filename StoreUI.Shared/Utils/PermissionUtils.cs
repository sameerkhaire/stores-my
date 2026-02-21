using StoreApi;
using StoreInterface.Enums;
using System;
using System.Threading;

namespace StoreUI.Pages.Utils
{
    /// <summary>
    /// Utility singleton for permission-related helpers.
    /// Prefer registering with DI: builder.Services.AddSingleton<PermissionUtils>();
    /// </summary>
    public sealed class PermissionUtils
    {
        // Lazy, thread-safe instance (creates once, published once).
        private static readonly Lazy<PermissionUtils> _instance =
            new(() => new PermissionUtils(), LazyThreadSafetyMode.ExecutionAndPublication);

        /// <summary>
        /// Access the singleton instance.
        /// </summary>
        public static PermissionUtils Instance => _instance.Value;

        /// <summary>
        /// Backward compatible accessor. Use Instance instead.
        /// </summary>
        [Obsolete("Use PermissionUtils.Instance property instead of GetInstance().")]
        public static PermissionUtils GetInstance() => Instance;

        // Private constructor prevents external instantiation.
        private PermissionUtils() { }


        /// <summary>
        /// Checks if the current user has the specified permission.
        /// </summary>
        public bool HasPermission(Permission permission)
        {
            var permissions = new Permission[]
            {
            permission,
            };
            return TerminalData.DataApi.StoreUser.HasAllPermissions(permissions);
        }

        /// <summary>
        /// Checks if the current user has any of the specified permissions.
        /// </summary>
        public bool HasAnyPermission(params Permission[] permissions) => TerminalData.DataApi.StoreUser.HasAnyPermissions(permissions);

    }
}
