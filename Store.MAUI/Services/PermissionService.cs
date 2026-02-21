namespace Store.MAUI.Services
{
    public class PermissionService
    {
        public async Task<PermissionStatus> CheckAndRequestPermissionAsync<T>() where T : Permissions.BasePermission, new()
        {
            // Check the current status of the permission
            var status = await Permissions.CheckStatusAsync<T>();

            if (status == PermissionStatus.Granted)
            {
                return status;
            }

            // If the permission is not granted, request it
            status = await Permissions.RequestAsync<T>();
            return status;
        }

        public async Task<bool> HasPermission<T>() where T : Permissions.BasePermission, new()
        {
            var status = await Permissions.CheckStatusAsync<T>();
            return status == PermissionStatus.Granted;
        }
    }
}
