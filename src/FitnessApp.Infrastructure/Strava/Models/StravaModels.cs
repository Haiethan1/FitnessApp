using System.Text.Json.Serialization;

namespace FitnessApp.Infrastructure.Strava.Models;

public class StravaTokenResponse
{
    [JsonPropertyName("access_token")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("refresh_token")]
    public string RefreshToken { get; set; } = string.Empty;

    [JsonPropertyName("expires_at")]
    public long ExpiresAt { get; set; }

    [JsonPropertyName("athlete")]
    public StravaAthlete? Athlete { get; set; }
}

public class StravaAthlete
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("firstname")]
    public string FirstName { get; set; } = string.Empty;

    [JsonPropertyName("lastname")]
    public string LastName { get; set; } = string.Empty;

    [JsonPropertyName("profile")]
    public string? ProfileImageUrl { get; set; }
}

public class StravaActivity
{
    [JsonPropertyName("id")]
    public long Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("sport_type")]
    public string SportType { get; set; } = string.Empty;

    [JsonPropertyName("start_date")]
    public DateTime StartDate { get; set; }

    [JsonPropertyName("elapsed_time")]
    public int ElapsedTime { get; set; }

    [JsonPropertyName("moving_time")]
    public int MovingTime { get; set; }

    [JsonPropertyName("distance")]
    public double Distance { get; set; }

    [JsonPropertyName("total_elevation_gain")]
    public double TotalElevationGain { get; set; }

    [JsonPropertyName("average_speed")]
    public double AverageSpeed { get; set; }

    [JsonPropertyName("max_speed")]
    public double MaxSpeed { get; set; }

    [JsonPropertyName("average_heartrate")]
    public double? AverageHeartrate { get; set; }

    [JsonPropertyName("max_heartrate")]
    public double? MaxHeartrate { get; set; }

    [JsonPropertyName("calories")]
    public double? Calories { get; set; }

    [JsonPropertyName("map")]
    public StravaMap? Map { get; set; }
}

public class StravaActivityDetail : StravaActivity
{
    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

public class StravaMap
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("summary_polyline")]
    public string? SummaryPolyline { get; set; }

    [JsonPropertyName("polyline")]
    public string? Polyline { get; set; }
}

public class StravaStream
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public List<object>? Data { get; set; }

    [JsonPropertyName("series_type")]
    public string SeriesType { get; set; } = string.Empty;

    [JsonPropertyName("original_size")]
    public int OriginalSize { get; set; }

    [JsonPropertyName("resolution")]
    public string Resolution { get; set; } = string.Empty;
}

public class StravaWebhookEvent
{
    [JsonPropertyName("object_type")]
    public string ObjectType { get; set; } = string.Empty;

    [JsonPropertyName("object_id")]
    public long ObjectId { get; set; }

    [JsonPropertyName("aspect_type")]
    public string AspectType { get; set; } = string.Empty;

    [JsonPropertyName("owner_id")]
    public long OwnerId { get; set; }

    [JsonPropertyName("subscription_id")]
    public int SubscriptionId { get; set; }

    [JsonPropertyName("event_time")]
    public long EventTime { get; set; }

    [JsonPropertyName("updates")]
    public Dictionary<string, string>? Updates { get; set; }
}

public class StravaWebhookValidation
{
    [JsonPropertyName("hub.mode")]
    public string? Mode { get; set; }

    [JsonPropertyName("hub.challenge")]
    public string? Challenge { get; set; }

    [JsonPropertyName("hub.verify_token")]
    public string? VerifyToken { get; set; }
}
