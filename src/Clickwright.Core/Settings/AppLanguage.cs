using System.Text.Json.Serialization;

namespace Clickwright.Core.Settings;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum AppLanguage
{
    English,
    German,
    Russian,
    Ukrainian
}