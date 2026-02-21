using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Reflection;
using Common.Utility.Attributes;
using System.Web;
using System.Net.Mime;
using Common.Utility.Models.PaymentPlugin.Response;
using Common.Utility.Models.ErrorDetail;

namespace Common.Utility.Network
{
    public class HttpClientHelper : IHttpClientHelper
    {
        private readonly HttpClient _httpClient;

        public HttpClientHelper(HttpClient httpClient)
        {
            this._httpClient = httpClient;
        }

        Task<(O? Result, string? ErrorMessage)> IHttpClientHelper.DeleteItem<O>(string apiUrl) where O : default
        {
            throw new NotImplementedException();
        }

        /// <summary>
        /// Get http method call using api.
        /// </summary>
        /// <typeparam name="O">Output data type</typeparam>
        /// <param name="apiUrl"> api url</param>
        /// <returns> tuple of output data type and error message</returns>
        public async Task<(O? Result, string? ErrorMessage)> GetItem<O>(string apiUrl)
        {
            try
            {
                var response = await _httpClient.GetAsync(apiUrl);
               return await HandleResponse<O>(response, "Error While Fetching Data!");
            }
            catch (Exception ex)
            {
                return (default(O), ex.Message);
            }
        }

        /// <summary>
        /// Get http method call using api url and input data.
        /// </summary>
        /// <typeparam name="I">input data type</typeparam>
        /// <typeparam name="O">Output data type</typeparam>
        /// <param name="data">input data</param>
        /// <param name="apiUrl">api url</param>
        /// <returns></returns>
        public async Task<(O? Result, string? ErrorMessage)> GetItem<I, O>(I data, string apiUrl)
        {
            try
            {
                HttpResponseMessage response = await SendAsync(data, HttpMethod.Get, apiUrl);
                return await HandleResponse<O>(response, "Error While Fetching Data!");
            }
            catch (Exception ex)
            {
                return (default(O), ex.Message);
            }
        }
        /// <summary>
        /// Patch http method call using api url and input data.
        /// </summary>
        /// <typeparam name="I">input data type</typeparam>
        /// <typeparam name="O">Output data type</typeparam>
        /// <param name="data">input data</param>
        /// <param name="apiUrl">api url</param>
        /// <returns> tuple of output data type and error message</returns>
        public async Task<(O? Result, string? ErrorMessage)> PatchItem<I, O>(I data, string apiUrl)
        {
            try
            {
                HttpResponseMessage response = await SendAsync(data, HttpMethod.Patch, apiUrl);
                return await HandleResponse<O>(response, "Error While updating Data!");
            }
            catch (Exception ex)
            {
                return (default(O), ex.Message);
            }
        }

        /// <summary>
        /// Post http method call using api url and input data.
        /// </summary>
        /// <typeparam name="I">input data type</typeparam>
        /// <typeparam name="O">Output data type</typeparam>
        /// <param name="data">input data</param>
        /// <param name="apiUrl">api url</param>
        /// <returns></returns>
        public async Task<(O? Result, string? ErrorMessage)> PostItem<I, O>(I data, string apiUrl)
        {
            try
            {
                HttpResponseMessage response = await SendAsync(data, HttpMethod.Post, apiUrl);
                return await HandleResponse<O>(response, "Error While Inserting!");
            }
            catch (Exception ex)
            {
                return (default(O), ex.Message);
            }
        }

        /// <summary>
        /// Post http method call using api url and no input.
        /// </summary>
        /// <typeparam name="O">Output data type</typeparam>
        /// <param name="apiUrl">api url</param>
        /// <returns> tuple of output data type and error message</returns>
        public async Task<(O? Result, string? ErrorMessage)> PostItem<O>(string apiUrl)
        {
            try
            {
                HttpContent content = null;
                var response = await _httpClient.PostAsync(apiUrl, content);
                return await HandleResponse<O>(response, "Error While Inserting!");
            }
            catch (Exception ex)
            {
                return (default(O), ex.Message);
            }
        }
        /// <summary>
        /// Post http method call using api url and input data.
        /// </summary>
        /// <typeparam name="I">input data type</typeparam>
        /// <typeparam name="O">Output data type</typeparam>
        /// <param name="data">input data</param>
        /// <param name="apiUrl">api url</param>
        /// <returns> tuple of output data type and error message</returns>
        public async Task<(O? Result, string? ErrorMessage)> PutItem<I, O>(I data, string apiUrl)
        {
            try
            {
                HttpResponseMessage response = await SendAsync(data, HttpMethod.Put, apiUrl);
                return await HandleResponse<O>(response, "Error While Inserting!");
            }
            catch (Exception ex)
            {
                return (default(O), ex.Message);
            }
        }
        /// <summary>
        /// This is a centeralized method to handle http Client response.
        /// </summary>
        /// <typeparam name="O">Response return type</typeparam>
        /// <param name="response">HttpClient HttpResponseMessage </param>
        /// <returns></returns>
        private static async Task<(O? Result, string? ErrorMessage)> HandleResponse<O>(HttpResponseMessage response, string alternateMessage)
        {
            if (response.IsSuccessStatusCode)
            {
                var responseContent = await response.Content.ReadAsStringAsync();

                // Check if A is a generic type and is constructed from Test<T>
                if (typeof(O).IsGenericType && typeof(O).GetGenericTypeDefinition() == typeof(StandardPagedResponse<>))
                {
                    // Get the type argument (T) of Test<T>
                    Type dataType = typeof(O).GetGenericArguments()[0];
                    var tempResponse = JsonConvert.DeserializeObject(responseContent, dataType);
                    // Create an instance of PagedResult<T> and set the deserialized data
                    var pagedResult = Activator.CreateInstance(typeof(O), new object[] { tempResponse }) as dynamic;
                    //pagedResult.Value = tempResponse;
                    //responseData = pagedResult;
                    BindHeaderProperties(response, pagedResult);

                    return ((O)pagedResult, null);
                }
                else
                {
                    O responseData = JsonConvert.DeserializeObject<O>(responseContent);
                    BindHeaderProperties(response, responseData);

                    return (responseData, null);
                }


            }
            else
            {
                var errorResponseContent = await response.Content.ReadAsStringAsync();

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                var errorResponse = System.Text.Json.JsonSerializer.Deserialize<ErrorResponse>(errorResponseContent, options);

                if (response.StatusCode == HttpStatusCode.GatewayTimeout)
                {
                    return (default(O), "It looks like the connection is taking too long to respond. Please try again in a few minutes.");
                }
                else if (errorResponse != null)
                {
                    var sb = new StringBuilder();
                    var mainErrors = errorResponse.Message.Split(',');
                   var message = errorResponse.Message;

                    foreach (var error in mainErrors)
                    {
                        sb.AppendLine($"• {error.Trim()}<br />");
                    }
                    return (default(O), sb.ToString());
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    return (default(O), errorResponseContent);
                }
                else
                {
                    return (default(O), alternateMessage);
                }
            }
        }


        /// <summary>
        /// This reads response headers and binds response Data property having ToHeader attribute.
        /// </summary>
        /// <typeparam name="O">Response return type</typeparam>
        /// <param name="response">HttpClient HttpResponseMessage </param>
        /// <param name="responseData"> object having ToHeader attribute</param>
        private static void BindHeaderProperties<O>(HttpResponseMessage response, O? responseData)
        {
            // Get all properties of the specified type `I`
            var properties = typeof(O).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy)
                .Where(prop => Attribute.IsDefined(prop, typeof(ToHeader)));
            foreach (var header in response.Headers)
            {
                Console.WriteLine($"header:{header.Key}: {string.Join(", ", header.Value)}");
            }
            foreach (var header in response.Headers.NonValidated.Where(a => a.Key != "yt"))
            {
                Console.WriteLine($"NonValidated:{header.Key}: {string.Join(", ", header.Value)}");
            }
            foreach (var header in response.Content.Headers)
            {
                Console.WriteLine($"Content:{header.Key}: {string.Join(", ", header.Value)}");
            }

            foreach (var property in properties)
            {
                // Check if the property has the XyzAttribute
                var attribute = property.GetCustomAttribute<ToHeader>();
                if (attribute != null && !string.IsNullOrEmpty(attribute.Name) && response.Headers.TryGetValues(attribute.Name, out var values))
                {
                    if (response.Headers.Contains(attribute.Name))
                    {
                        // Get the header value and set it on the property
                        var headerValue = values.FirstOrDefault();
                        if (headerValue != null)
                        {
                            property.SetValue(responseData, Convert.ChangeType(headerValue, property.PropertyType));
                        }
                    }
                    if (response.Content.Headers.Contains(attribute.Name))
                    {
                        // Get the header value and set it on the property
                        var headerValue = values.FirstOrDefault();
                        if (headerValue != null)
                        {
                            property.SetValue(responseData, Convert.ChangeType(headerValue, property.PropertyType));
                        }
                    }
                }

            }
        }

        /// <summary>
        /// builds reads properties with ToQuery and ToHeader attributes buid url and header and does http call
        /// </summary>
        /// <typeparam name="I"></typeparam>
        /// <param name="data"></param>
        /// <param name="medhod"></param>
        /// <param name="apiUrl"></param>
        /// <returns></returns>
        private async Task<HttpResponseMessage> SendAsync<I>(I data, HttpMethod medhod, string apiUrl)
        {
            Uri uri = GetUriWithQueryStrings(data, apiUrl);
            var requestMessage = new HttpRequestMessage(medhod, uri);
            var HeaderStrings = GetAttributeStings<I, ToHeader>(data);
            foreach (var item in HeaderStrings)
            {
                // Set headers for this specific request
                requestMessage.Headers.Add(item.Key, item.Value);
            }
            if (medhod == HttpMethod.Post || medhod == HttpMethod.Put || medhod == HttpMethod.Patch)
            {
                var jsonContent = data is string ? data?.ToString() : JsonConvert.SerializeObject(data);
                var content = new StringContent(jsonContent, Encoding.UTF8, MediaTypeNames.Application.Json);
                requestMessage.Content = content;
            }
            var response = await _httpClient.SendAsync(requestMessage);
            return response;
        }
        /// <summary>
        /// this reads input type and reads all the properties having "ToQuery" attributes and build uri with querysting
        /// </summary>
        /// <typeparam name="I"></typeparam>
        /// <param name="data"></param>
        /// <param name="apiUrl"></param>
        /// <returns></returns>
        private static Uri GetUriWithQueryStrings<I>(I data, string apiUrl)
        {
            var queryStringCollection = GetAttributeStings<I, ToQuery>(data);

            // Create a URI builder based on the request's existing URI
            UriBuilder uriBuilder = new UriBuilder(apiUrl);
            // Parse the existing query string and add the new parameter
            var queryStrings = HttpUtility.ParseQueryString(uriBuilder.Query);
            foreach (var item in queryStringCollection)
            {
                queryStrings[item.Key] = item.Value;
            }

            // Assign the updated query string back to the UriBuilder
            uriBuilder.Query = queryStrings.ToString();
            Uri uri = uriBuilder.Uri;
            return uri;
        }
        /// <summary>
        /// creates  List<KeyValuePair<string, string>> by reading data properties having attrinbute implemented INameAttribute interface
        /// e.g. ToQuery, ToHeader
        /// </summary>
        /// <typeparam name="I"></typeparam>
        /// <typeparam name="A"></typeparam>
        /// <param name="data"></param>
        /// <returns></returns>
        private static List<KeyValuePair<string, string>> GetAttributeStings<I, A>(I data) where A : Attribute, INameAttribute
        {
            var result = new List<KeyValuePair<string, string>>();
            // Get all properties of the specified type `I`
            var properties = typeof(I).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.FlattenHierarchy)
            .Where(prop => Attribute.IsDefined(prop, typeof(A)));
            foreach (var property in properties)
            {
                // Check if the property has the XyzAttribute
                var attribute = property.GetCustomAttribute<A>();
                if (attribute != null && !string.IsNullOrEmpty(attribute.Name))
                {
                    // Get the value of the property from the instance
                    var propertyValue = property.GetValue(data);

                    if (propertyValue != null && !string.IsNullOrEmpty(propertyValue?.ToString()))
                    {
                        // Add the attribute's Name as the key and the property value as the value
                        result.Add(new KeyValuePair<string, string>(key: attribute.Name, value: propertyValue.ToString()));
                    }
                }
            }
            return result;
        }
    }
}
