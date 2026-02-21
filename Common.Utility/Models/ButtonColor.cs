using System.Formats.Asn1;
using System.Text.Json.Serialization;
using System.Text.Json;

namespace Common.Utility.Models
{
    public class ButtonColor
    {
        public string ColorName { get; set; }
        public string ColorCode { get; set; }
    }

    public class ColorConverter : JsonConverter<ButtonColor>
    {
        public override ButtonColor Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            // Initialize a new ButtonColor object
            var buttonColor = new ButtonColor();

            // Parse the JSON object
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                while (reader.Read())
                {
                    if (reader.TokenType == JsonTokenType.EndObject)
                        break;

                    if (reader.TokenType == JsonTokenType.PropertyName)
                    {
                        string propertyName = reader.GetString();
                        reader.Read();

                        if (propertyName == nameof(ButtonColor.ColorName))
                        {
                            buttonColor.ColorName = reader.GetString();
                        }
                        else if (propertyName == nameof(ButtonColor.ColorCode))
                        {
                            string colorCode = reader.GetString();

                            // Remove the '#' if it exists
                            if (!string.IsNullOrEmpty(colorCode) && colorCode.StartsWith("#"))
                            {
                                colorCode = colorCode.Substring(1);
                            }
                            buttonColor.ColorCode = colorCode;
                        }
                    }
                }
            }
            return buttonColor;
        }

        public override void Write(Utf8JsonWriter writer, ButtonColor value, JsonSerializerOptions options)
        {
            writer.WriteStartObject();

            // Write ColorName as-is
            writer.WriteString(nameof(ButtonColor.ColorName), value.ColorName);

            // Write ColorCode without adding the '#'
            if (!string.IsNullOrEmpty(value.ColorCode))
            {
                writer.WriteString(nameof(ButtonColor.ColorCode), value.ColorCode);
            }

            writer.WriteEndObject();
        }
    }
}
