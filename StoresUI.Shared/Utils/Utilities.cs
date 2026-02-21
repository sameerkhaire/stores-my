using System.Text.Json;
using Common.Utility.Models.GeneralModels;
using Common.Utility.Models.Inventory.Item;
using Common.Utility.Models.ScreenLayoutModels;
using EmbeddedApiInterface.Helpers.Marketplace_Api.Security;
using Newtonsoft.Json;
using StoreInterface.Enums;
using StoresUI.Shared.Resources;
using JsonSerializer = System.Text.Json.JsonSerializer;

namespace StoresUI.Shared.Utils
{
    public class Utilities
    {
        /// <summary>
        /// <para><b>What is use of this method.</b></para>
        /// Returns a fully-qualified URL to the sample import file for a given store URL. The method normalizes and validates the input,
        /// enforces the "i3store.com" domain, determines an environment subdomain (dev, qa, beta or www) based on the host prefix,
        /// and composes the final sample file link using `Strings.ImportSampleLinkPathAndFileName`.
        /// <para><b>From where it is being called.</b></para>
        /// Called from import-related UI or services that need to display or download the sample import file (for example the import item dialog or any place that needs the canonical sample file link).
        /// </summary>
        /// <param name="url">The store URL or host to derive the environment from. May be null, empty, a hostname, or a full absolute URI.
        /// <para><b>What are the parameters that are accepted</b></para>
        /// Accepts a single string parameter `url`. If null or whitespace, a fallback URL `https://www.i3store.com` is returned. The value may be a bare host or a full URI; the method attempts to parse and normalize it.
        /// </param>
        /// <returns>
        /// <para><b>What is the return type of the method</b></para>
        /// Returns a `string` containing the absolute URL to the sample import file. If the input is invalid or not an `i3store.com` host, returns the fallback `https://www.i3store.com`.
        /// </returns>
        public static string ObtainFullSampleFileLinkForImport(string url)
        {
            const string domain = "i3store.com";
            var fallback = $"https://www.{domain}";

            if (string.IsNullOrWhiteSpace(url))
                return fallback;

            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri))
            {
                if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                    !url.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                {
                    if (!Uri.TryCreate("https://" + url, UriKind.Absolute, out uri))
                        return fallback;
                }
                else
                {
                    return fallback;
                }
            }

            var host = uri.Host.ToLowerInvariant();

            if (!host.EndsWith(domain, StringComparison.OrdinalIgnoreCase))
                return fallback;

            var prefix = host.Substring(0, host.Length - domain.Length).TrimEnd('.');
            var parts = prefix.Split('.', StringSplitOptions.RemoveEmptyEntries);
            var env = parts.Length > 0 ? parts[^1] : string.Empty;

            var knownEnvs = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "dev", "qa", "beta" };
            var chosen = knownEnvs.Contains(env) ? env.ToLowerInvariant() : "www";

            return $"https://{chosen}.{domain}{Strings.ImportSampleLinkPathAndFileName}";
        }

        /// <summary>
        /// This method is bound with the Item text present on the button layout in grid.
        /// 
        /// This function will check for certain characters of string post that, will add ellipsis.
        /// Making long statement like "Concession...".
        /// </summary>
        /// 
        /// <param name="itemName">
        /// Here, itemName is string and could be of any size, if count is more than 9, the string
        /// will automatically ellipsised.
        /// </param>
        /// 
        /// <returns>
        /// if string is larger then 9 characters, it will return string with ellipsis.
        /// 
        /// else itemName without any change will be returned.
        /// </returns>
        public static string GetButtonNameForGridWithEllipsis(string itemName, int charLength = 9)
        {
            string processedString = string.Empty;
            if (itemName.Count() > charLength)
            {
                for (int i = 0; i < itemName.Count(); i++)
                {
                    if (i == charLength)
                    {
                        processedString += Strings.Ellipsis;
                        break;
                    }
                    processedString += itemName[i];
                }
            }
            else
            {
                processedString = itemName;
            }
            return processedString;
        }

        /// <summary>
        /// Returns a UTC DateTime. If the input is default(0001-01-01), returns DateTime.MinValue (UTC).
        /// If Kind is Unspecified, assumes UTC (server-provided).
        /// </summary>
        public static DateTime AsUtcOrMin(DateTime dt)
        {
            if (dt == default) return DateTime.SpecifyKind(DateTime.MinValue, DateTimeKind.Utc);
            if (dt.Kind == DateTimeKind.Utc) return dt;
            if (dt.Kind == DateTimeKind.Unspecified) return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
            return dt.ToUniversalTime();
        }

        /// <summary>
        /// This method takes Any object type of model, converts using
        /// JsonSerialize and DeSerialize the same instance before returning
        /// the instance.
        /// 
        /// This method is important to avoid soft copy effect.
        /// 
        /// This method will create new instance with new memory reference to 
        /// avoid changes in the main list shared across.
        /// </summary>
        /// 
        /// <typeparam name="T">
        /// Type of parameter needs to be definded to pass that particular type 
        /// as param to the method.
        /// </typeparam>
        /// 
        /// <param name="item">
        /// Object passed in method which will have its new memory reference created
        /// with the purpose of copy data.
        /// </param>
        /// 
        /// <returns>
        /// This will return the same data with new memory reference.
        /// </returns>
        public static T? Clone<T>(T item)
        {
            var jsonString = JsonConvert.SerializeObject(item);
            var newInstance = JsonConvert.DeserializeObject<T>(jsonString);
            return newInstance; 
        }

        /// <summary>
        /// This method is responsible for actually generating the 
        /// variants from provided Attributes and values.
        /// 
        /// this method creates the combinations of variants present 
        /// in the variant name i.e. (green-small-casual).
        /// 
        /// From provided values generated VariantsList is returned.
        /// </summary>
        /// 
        /// <param name="attributesAndValues">
        /// This param contains the attributes and values inserted by the
        /// user in the UI.
        /// </param>
        /// 
        /// <returns>
        /// As a result, it returns the Variants created through logical 
        /// operation.
        /// </returns>
        public static List<VariantsList> GenerateVariantsList(List<AttributesAndValue> attributesAndValues)
        {
            List<VariantsList> variantsList = new List<VariantsList>();
            List<string> currentCombination = new List<string>();

            void Combine(int depth)
            {
                if (depth == attributesAndValues.Count)
                {
                    VariantsList variantList = new VariantsList
                    {
                        Attributes = currentCombination
                            .Select((value, index) => new KeyValuePair<string, string>(
                                attributesAndValues[index].AttributeName ?? string.Empty, value))
                            .ToDictionary(kvp => kvp.Key, kvp => kvp.Value)
                    };
                    variantsList.Add(variantList);
                    return;
                }

                foreach (var value in attributesAndValues[depth].Values)
                {
                    currentCombination.Add(value);
                    Combine(depth + 1);
                    currentCombination.RemoveAt(currentCombination.Count - 1);
                }
            }
            Combine(0);
            return variantsList;
        }

        public static string SerializedModelDataToString<T>(T data)
        {
            var serializedModel = JsonSerializer.Serialize<T>(data, new JsonSerializerOptions { WriteIndented = true });
            return serializedModel;
        }

        public static T? DeserializedStringToModelData<T>(string data)
        {
            var newInstance = JsonConvert.DeserializeObject<T>(data);
            return newInstance;
        }

        public static List<WizardStepModel> GetImportItemDialogWizardData(bool isCurrentlyOnFirstStep)
        {
            if (isCurrentlyOnFirstStep)
            {
                return new List<WizardStepModel>()
                {
                    new WizardStepModel()
                    {
                        WizardStepIndex = 1,
                        WizardStepStatus = (int)WizardStepStatusEnum.InProgress,
                        WizardStepTitle = Strings.Configure,
                    },
                    new WizardStepModel()
                    {
                        WizardStepIndex = 2,
                        WizardStepStatus = (int)WizardStepStatusEnum.Pending,
                        WizardStepTitle = Strings.ReviewAndConfirm,
                    }
                };
            }
            else
            {
                return new List<WizardStepModel>()
                {
                    new WizardStepModel()
                    {
                        WizardStepIndex = 1,
                        WizardStepStatus = (int)WizardStepStatusEnum.Completed,
                        WizardStepTitle = Strings.Configure,
                    },
                    new WizardStepModel()
                    {
                        WizardStepIndex = 2,
                        WizardStepStatus = (int)WizardStepStatusEnum.InProgress,
                        WizardStepTitle = Strings.ReviewAndConfirm,
                    }
                };
            }
        }

        /// <summary>
        /// This method will convert the provided byte array to 
        /// base 64 string.
        /// </summary>
        /// 
        /// <param name="fileBytes">
        /// This param contains file Bytes which are either 
        /// provided from outside or  being fethed from the file 
        /// picker.
        /// </param>
        /// 
        /// <returns>
        /// This method' response string contains the base 64 string 
        /// of the file bytes.
        /// </returns>
        public static string GetImageBase64FromBytes(byte[] fileBytes) => Convert.ToBase64String(fileBytes);

        public static string GetImageFromBase64(string? imageBase64)
        {
            if (imageBase64 == null || imageBase64.Equals(string.Empty))
            {
                return AppStrings.MediaUploadIconPath;
            }
            else
            {
                return $"data:image/png;base64,{imageBase64}";
            }
        }

        public static string GenerateImageUrlfromId(string baseUrl, string imageId,int imageWidth=0,int imageHeight = 0)
        {
            return $"{baseUrl}/image/{imageId}/download?width={imageWidth}&height={imageHeight}";
        }

        /// <summary>
        /// Converts a file size in bytes (as string) to a human-readable format (e.g., KB, MB, GB).
        /// </summary>
        /// <param name="sizeInBytes">The file size in bytes as a string.</param>
        /// <returns>Human-readable file size string (e.g., "1.25 MB") or "Invalid size" if conversion fails.</returns>
        public static string GetReadableFileSize(string sizeInBytes)
        {
            if (!long.TryParse(sizeInBytes, out long byteSize) || byteSize < 0)
                return "Invalid size";

            string[] units = { "bytes", "KB", "MB", "GB", "TB" };
            int unitIndex = 0;
            double size = byteSize;

            while (size >= 1024 && unitIndex < units.Length - 1)
            {
                size /= 1024;
                unitIndex++;
            }

            return $"{size:F2} {units[unitIndex]}";
        }


        public static string GenerateRandom11Digits()
        {
            string digitsData = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
            string randomValue = new string(digitsData.Reverse().ToArray());
            return randomValue.Substring(0, 11);
        }

        public static bool IsBothInstancesSame<T>(T first, T second)
        {
            var firstSerializedModel = System.Text.Json.JsonSerializer.Serialize<T>(first);
            var secondSerializedModel = System.Text.Json.JsonSerializer.Serialize<T>(second);
            return firstSerializedModel == secondSerializedModel;
        }


        public static List<string> GetRequiredWidgets()
        {
            return new List<string> { "Item List", "Cart" };
        }

        public static string BuildValidationMessage(List<string> missingScreens)
        {
            return string.Format(Strings.RequiredWidgetValidationMessage, FormatList(missingScreens, ", "));
        }

        private static string FormatList(List<string> items, string formatter)
        {
            return items.Count switch
            {
                0 => string.Empty,
                1 => items[0],
                _ => string.Join(formatter, items)
            };
        }

        public static bool IsValidUPCA(string barcode)
        {
            // Ensure the input is numeric
            if (!barcode.All(char.IsDigit))
            {
                return false;
            }

            // If 13 digits and starts with 0, trim the first character
            if (barcode.Length == 13 && barcode.StartsWith("0"))
            {
                barcode = barcode.Substring(1);
            }

            // UPC-A should be exactly 12 digits
            if (barcode.Length != 12)
            {
                return false;
            }

            // Validate UPC-A checksum
            return IsValidUPCAChecksum(barcode);
        }

        private static bool IsValidUPCAChecksum(string barcode)
        {
            int sum = 0;

            for (int i = 0; i < 12; i++)
            {
                int digit = barcode[i] - '0';
                sum += (i % 2 == 0) ? digit * 3 : digit; // Multiply odd-positioned digits by 3
            }

            return sum % 10 == 0; // Valid if divisible by 10
        }

        public static int CalculateUPCAChecksum(string code)
        {
            int sumOdd = 0, sumEven = 0;

            for (int i = 0; i < 11; i++) // First 11 digits only
            {
                int digit = int.Parse(code[i].ToString());
                if (i % 2 == 0)
                    sumOdd += digit;  // Odd index (1st, 3rd, etc.)
                else
                    sumEven += digit; // Even index (2nd, 4th, etc.)
            }

            int total = (sumOdd * 3) + sumEven;
            int checkDigit = (10 - (total % 10)) % 10; // Get the last digit to make it a multiple of 10
            return checkDigit;
        }

        public static string GetFormatedPrice(string price)
        {
            if (!price.Contains("."))
            {
                return $"${price}.00";
            }
            else
            {
                string value = price;
                double doubleValue = Convert.ToDouble(value);
                var pricedata = doubleValue.ToString("F2");
                return $"${pricedata}";
            }
        }

        public static decimal? GetFormatedDecimalPrice(decimal? price)
        {
            if (price == null)
            {
                return price;
            }
            return Math.Round(price ?? 0m, 2, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// This method converts the vairant name in to the valid
        /// SKU value with "-" seperated name as SKU.
        /// 
        /// One thing to note is this method will fetch only first 20
        /// characters for the itemname. As SKU Has character limit of
        /// 20 characters only.
        /// </summary>
        /// 
        /// <param name="variantName">
        /// This param contains the variant name.
        /// </param>
        /// 
        /// <returns>
        /// returns the string value of SKU 
        /// 
        /// For Example:
        /// 
        /// Variant Name is: Item-12 (S)
        /// Same will be assigned to SKU.
        /// </returns>
        public static string GetSKUValueFromName(string itemName)
        {
            if (itemName != null && itemName.Length >= 20)
            {
                return itemName.Trim().Substring(0, 20);
            }
            else
            {
                return itemName?.Trim() ?? string.Empty;
            }
        }

        /// <summary>
        /// This method generates New ULID and fetches 20 characters for the SKU.
        /// </summary>
        /// <returns>
        /// SKU string to the calling method.
        /// </returns>
        public static string GenerateSku()
        {
            return Ulid.NewUlid().ToString().Substring(0, 20);
        }

        /// <summary>
        /// Formats a price or a price range for display using en-US currency formatting.
        /// 
        /// Behavior:
        /// - If both <paramref name="minPrice"/> and <paramref name="maxPrice"/> are null, 
        /// returns <see cref="Strings.Dash"/>.
        /// - If <paramref name="maxPrice"/> is null or equal to 0, returns a single formatted
        /// price using <paramref name="minPrice"/>. If <paramref name="minPrice"/> is null
        /// in this case, 0 is used.
        /// - Otherwise returns a range string in the form "{min} - {max}", where both values
        /// are formatted as en-US currency with two decimal places.
        /// </summary>
        /// 
        /// <param name="minPrice">The minimum price (nullable).</param>
        /// <param name="maxPrice">The maximum price (nullable). A null or 0 value is treated
        /// as unspecified and results in a single price output.</param>
        /// 
        /// <returns>A formatted currency string or a formatted currency range, or 
        /// <see cref="Strings.Dash"/> when no prices are provided.</returns>
        public static string GetPriceRange(decimal? minPrice, decimal? maxPrice)
        {
            string FormatPrice(decimal price)
            {
                return price.ToString("C2", System.Globalization.CultureInfo.GetCultureInfo("en-US"));
            }

            if (minPrice == null && maxPrice == null)
            {
                return Strings.Dash;
            }
            else if (maxPrice == null || maxPrice == 0)
            {
                return $"{FormatPrice(minPrice ?? default)}";
            }
            else
            {
                return $"{FormatPrice(minPrice ?? default)} - {FormatPrice(maxPrice.Value)}";
            }
        }

        /// <summary>
        /// Converts a comma-separated string into a list of strings, trimming whitespace and removing empty entries.
        /// </summary>
        /// <param name="input">The comma-separated string.</param>
        /// <returns>List of strings, or an empty list if input is null or empty.</returns>
        public static List<string> ToStringList(string input)
        {
            return input?
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => s.Trim())
                .Where(s => !string.IsNullOrEmpty(s))
                .ToList()
                ?? new List<string>();
        }

        /// <summary>
        /// Converts a list of strings to a single comma-separated string.
        /// </summary>
        /// <param name="list">The list of strings.</param>
        /// <returns>Comma-separated string, or empty string if the list is null or empty.</returns>
        public static string ToCommaSeparatedString(List<string> list)
        {
            return list == null ? "" : string.Join(",", list.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()));
        }

        public static bool IsTokenAlreadyExpired(string token)
        {
            Dictionary<string, string> claims = JwtDecoder.DecodeJwtTokenToDictionary(token);
            int exp = int.Parse(claims.GetValueOrDefault("exp", "0"));
            var tokenExpiration = UnixTimeStampToDateTime(exp);

            // Check if the token expiration time is in the past
            return tokenExpiration <= DateTime.UtcNow;
        }

        public static bool IsTokenExpiringSoon(string token)
        {
            Dictionary<string, string> claims = JwtDecoder.DecodeJwtTokenToDictionary(token);
            int exp = int.Parse(claims.GetValueOrDefault("exp", "0"));
            var tokenExpiration = UnixTimeStampToDateTime(exp);

            // Check if less than two hours remain before the token expires
            return tokenExpiration <= DateTime.UtcNow.AddHours(2);
        }
        public static DateTime UnixTimeStampToDateTime(double unixTimeStamp)
        {
            return new DateTime(1970, 1, 1, 0, 0, 0, 0, DateTimeKind.Utc).AddSeconds(unixTimeStamp);
        }

        /// <summary>
        ///     This will return the list of font size.
        /// </summary>
        /// <returns></returns>
        public static List<string> GetFontSize()
        {
            var fontSizeList = new List<string>();
            var fontSize = 12;

            while (fontSize <= 48)
            {
                fontSizeList.Add($"{fontSize}px");
                fontSize += 2;
            }
            return fontSizeList;
        }

        public static string GetSettingIconColor(ScreenLayoutDetailsModel ScreenLayoutData)
        {
            return $"position:absolute;top:0px;right:0px;z-index:6;color:{ScreenLayoutData.LayoutSwitchModel?.FontSelectedColor?.Value}";
        }

        public static string GetButtonWidthHeight(ScreenLayoutDetailsModel ScreenLayoutData)
        {
            return $"width: 100%; height: 100%; background-color:{ScreenLayoutData.LayoutSwitchModel?.BackgroundSelectedColor?.Value}; color:{ScreenLayoutData.LayoutSwitchModel?.FontSelectedColor?.Value}; font-size:{ScreenLayoutData.LayoutSwitchModel?.FontSize}";
        }

        public static string GetIconStyle(ScreenLayoutDetailsModel ScreenLayoutData)
        {
            return $"margin-left:6px;color:{ScreenLayoutData.LayoutSwitchModel?.FontSelectedColor?.Value};font-size:{ScreenLayoutData.LayoutSwitchModel?.FontSize}";

        }

        public static List<Tuple<ModifierType, string>> GetTypesOfModifier()
        {
            return new List<Tuple<ModifierType, string>>
            {
                new Tuple<ModifierType, string>(ModifierType.Single, Strings.SingleSelect),
                new Tuple<ModifierType, string>(ModifierType.Multi, Strings.MultiSelect),
                new Tuple<ModifierType, string>(ModifierType.Text, Strings.Textbox)
            };
        }

        /// <summary>
        /// Extracts matching enum values from a CSV string and a source list.
        /// The CSV string is split, parsed to TEnum, and only values present in the source list are returned.
        /// </summary>
        /// <typeparam name="TEnum">Enum type to match.</typeparam>
        /// <param name="csv">CSV string of enum values.</param>
        /// <param name="sourceList">Source list of enum values.</param>
        /// <returns>List of matching enum values from the source list.</returns>
        public static List<TEnum> ExtractMatchingSources<TEnum>(string csv, List<TEnum> sourceList)
        where TEnum : struct, Enum
        {
            if (string.IsNullOrWhiteSpace(csv) || sourceList == null || sourceList.Count == 0)
                return new List<TEnum>();

            var csvSources = csv
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(s => Enum.TryParse<TEnum>(s, true, out var source) ? source : default)
                .Where(e => Enum.IsDefined(typeof(TEnum), e))
                .ToList();

            return sourceList.Intersect(csvSources).ToList();
        }
    }

    public static class ValidationResultExtensions
    {
        /// <summary>
        /// Extension method for FluentValidation.Results.ValidationResult to get the error message for a specific property.
        /// </summary>
        /// <param name="result">The ValidationResult instance.</param>
        /// <param name="propertyName">The property name to search for errors.</param>
        /// <returns>Error message for the property, or empty string if none found.</returns>
        public static string GetErrorForProperty(this FluentValidation.Results.ValidationResult result, string propertyName)
        {
            var errorMessage = result.Errors.FirstOrDefault(e => e.PropertyName == propertyName)?.ErrorMessage ?? string.Empty;
            if (string.IsNullOrEmpty(errorMessage))
            {
                errorMessage = result.Errors.FirstOrDefault(e => e.PropertyName.StartsWith(propertyName))?.ErrorMessage ?? string.Empty;
            }
            return errorMessage;
        }
    }
}
