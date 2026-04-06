using System.Text.Json;
using System.Text.Json.Serialization;

namespace Homework.IO.Core;

public sealed class UserProfile
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("full_name")]
    public string FullName { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("registered_utc")]
    public DateTimeOffset RegisteredUtc { get; set; }

    [JsonIgnore]
    public bool IsInternal { get; set; }

    [JsonPropertyName("phone")]
    public string Phone { get; set; } = "n/a";

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Extra { get; set; }
}

public static class UserProfileJsonStore
{
    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = null
    };

    public static (bool Success, string Message) SaveProfile(string path, UserProfile profile)
    {
        var validation = Validate(profile);
        if (!validation.Success)
        {
            return validation;
        }

        profile.RegisteredUtc = profile.RegisteredUtc.ToUniversalTime();
        var json = JsonSerializer.Serialize(profile, WriteOptions);
        File.WriteAllText(path, json);
        return (true, "Profile saved.");
    }

    public static (bool Success, string Message) SaveProfiles(string path, IReadOnlyList<UserProfile> profiles)
    {
        foreach (var profile in profiles)
        {
            var validation = Validate(profile);
            if (!validation.Success)
            {
                return validation;
            }

            profile.RegisteredUtc = profile.RegisteredUtc.ToUniversalTime();
        }

        var json = JsonSerializer.Serialize(profiles, WriteOptions);
        File.WriteAllText(path, json);
        return (true, "Profiles saved.");
    }

    public static UserProfile LoadProfile(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<UserProfile>(json) ?? new UserProfile();
    }

    public static IReadOnlyList<UserProfile> LoadProfiles(string path)
    {
        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<List<UserProfile>>(json) ?? [];
    }

    public static (bool Success, string Message) Validate(UserProfile profile)
    {
        if (string.IsNullOrWhiteSpace(profile.Email))
        {
            return (false, "Email must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(profile.FullName))
        {
            return (false, "FullName must not be empty.");
        }

        return (true, "OK");
    }
}
