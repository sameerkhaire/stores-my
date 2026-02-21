using Common.Models;
using Couchbase;

namespace StoreWeb.Components.Services
{
    public partial class ButtonConfigurationService
    {
        private readonly IBucket _bucket;

        public ButtonConfigurationService(IBucket bucket)
        {
            _bucket = bucket;
        }

        private const string DocumentIdForConfigList = "button_config_list";
        private const string DocumentIdForNewConfig = "new_button_config";
        private const string ScopeName = "ButtonConfigurations";
        private const string CollectionName = "button_configs";

        public async Task<List<ButtonLayoutConfigurationModel>> GetButtonConfigurationsAsync()
        {
            var result = await _bucket.Scope(ScopeName)
                .Collection(CollectionName)
                .GetAsync(DocumentIdForConfigList);

            return result.ContentAs<List<ButtonLayoutConfigurationModel>>() ?? new List<ButtonLayoutConfigurationModel>();
        }
        
        public async Task<ButtonLayoutConfigurationModel?> GetNewButtonConfigurationsAsync()
        {
            var result = await _bucket.Scope(ScopeName)
                .Collection(CollectionName)
                .GetAsync(DocumentIdForNewConfig);

            return result.ContentAs<ButtonLayoutConfigurationModel>();
        }

        public async Task<bool> AddButtonConfigurationAsync(ButtonLayoutConfigurationModel newConfig)
        {
            var existingDoc = await GetButtonConfigurationsAsync();

            existingDoc.Add(newConfig); // Add the new configuration to the existing list

            var updateResult = await _bucket.Scope(ScopeName)
                .Collection(CollectionName)
                .UpsertAsync(DocumentIdForConfigList, new { ButtonConfigurations = existingDoc });

            return updateResult!=null;
        }

        public async Task<bool> UpdateButtonConfigurationAsync(int configId, ButtonLayoutConfigurationModel updatedConfig)
        {
            var existingConfigs = await GetButtonConfigurationsAsync();
            var index = existingConfigs.FindIndex(c => c.Id == configId); // Assuming each config has an Id

            if (index < 0)
            {
                // Handle case where the configuration does not exist
                return false;
            }

            existingConfigs[index] = updatedConfig; // Update the configuration

            var updateResult = await _bucket.Scope(ScopeName)
                .Collection(CollectionName)
                .UpsertAsync(DocumentIdForConfigList, new { ButtonConfigurations = existingConfigs });

            return updateResult!=null;
        }

        public async Task<bool> DeleteButtonConfigurationAsync(int configId)
        {
            var existingConfigs = await GetButtonConfigurationsAsync();
            var index = existingConfigs.FindIndex(c => c.Id == configId);

            if (index < 0)
            {
                // Handle case where the configuration does not exist
                return false;
            }

            existingConfigs.RemoveAt(index); // Remove the configuration

            var updateResult = await _bucket.Scope(ScopeName)
                .Collection(CollectionName)
                .UpsertAsync(DocumentIdForConfigList, new { ButtonConfigurations = existingConfigs });

            return updateResult!=null;
        }

    }
}
