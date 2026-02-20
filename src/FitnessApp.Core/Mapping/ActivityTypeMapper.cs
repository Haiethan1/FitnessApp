using FitnessApp.Core.Entities;

namespace FitnessApp.Core.Mapping;

public static class ActivityTypeMapper
{
    public record MappedActivity(WorkoutCategory Category, string ActivityType);

    private static readonly MappedActivity DefaultMapping = new(WorkoutCategory.Other, "Workout");

    // Strava activity type string → our (Category, ActivityType)
    // Full list: https://developers.strava.com/docs/reference/#api-models-SportType
    private static readonly Dictionary<string, MappedActivity> StravaMap = new(StringComparer.OrdinalIgnoreCase)
    {
        // Cardio — Running
        ["Run"] = new(WorkoutCategory.Cardio, "Run"),
        ["TrailRun"] = new(WorkoutCategory.Cardio, "Trail Run"),
        ["VirtualRun"] = new(WorkoutCategory.Cardio, "Virtual Run"),

        // Cardio — Cycling
        ["Ride"] = new(WorkoutCategory.Cardio, "Ride"),
        ["EBikeRide"] = new(WorkoutCategory.Cardio, "E-Bike Ride"),
        ["GravelRide"] = new(WorkoutCategory.Cardio, "Gravel Ride"),
        ["MountainBikeRide"] = new(WorkoutCategory.Cardio, "Mountain Bike Ride"),
        ["VirtualRide"] = new(WorkoutCategory.Cardio, "Virtual Ride"),
        ["Handcycle"] = new(WorkoutCategory.Cardio, "Handcycle"),
        ["Velomobile"] = new(WorkoutCategory.Cardio, "Velomobile"),

        // Cardio — Walking / Hiking
        ["Walk"] = new(WorkoutCategory.Cardio, "Walk"),
        ["Hike"] = new(WorkoutCategory.Cardio, "Hike"),

        // Cardio — Other
        ["Elliptical"] = new(WorkoutCategory.Cardio, "Elliptical"),
        ["StairStepper"] = new(WorkoutCategory.Cardio, "Stair Stepper"),
        ["Rowing"] = new(WorkoutCategory.Cardio, "Rowing"),
        ["RockClimbing"] = new(WorkoutCategory.Cardio, "Rock Climbing"),
        ["Skateboard"] = new(WorkoutCategory.Cardio, "Skateboard"),
        ["InlineSkate"] = new(WorkoutCategory.Cardio, "Inline Skate"),
        ["RollerSki"] = new(WorkoutCategory.Cardio, "Roller Ski"),
        ["Wheelchair"] = new(WorkoutCategory.Cardio, "Wheelchair"),
        ["JumpRope"] = new(WorkoutCategory.Cardio, "Jump Rope"),

        // Strength
        ["WeightTraining"] = new(WorkoutCategory.Strength, "Weight Training"),
        ["Crossfit"] = new(WorkoutCategory.Strength, "CrossFit"),
        ["Workout"] = new(WorkoutCategory.Strength, "General Workout"),

        // Racket Sports
        ["Pickleball"] = new(WorkoutCategory.Racket, "Pickleball"),
        ["Tennis"] = new(WorkoutCategory.Racket, "Tennis"),
        ["Badminton"] = new(WorkoutCategory.Racket, "Badminton"),
        ["TableTennis"] = new(WorkoutCategory.Racket, "Table Tennis"),
        ["Squash"] = new(WorkoutCategory.Racket, "Squash"),
        ["Racquetball"] = new(WorkoutCategory.Racket, "Racquetball"),

        // Water Sports
        ["Swim"] = new(WorkoutCategory.Water, "Swim"),
        ["Canoeing"] = new(WorkoutCategory.Water, "Canoeing"),
        ["Kayaking"] = new(WorkoutCategory.Water, "Kayaking"),
        ["Kitesurf"] = new(WorkoutCategory.Water, "Kitesurf"),
        ["Sail"] = new(WorkoutCategory.Water, "Sailing"),
        ["StandUpPaddling"] = new(WorkoutCategory.Water, "Stand-Up Paddling"),
        ["Surfing"] = new(WorkoutCategory.Water, "Surfing"),
        ["Windsurf"] = new(WorkoutCategory.Water, "Windsurf"),

        // Winter Sports
        ["AlpineSki"] = new(WorkoutCategory.Winter, "Alpine Ski"),
        ["BackcountrySki"] = new(WorkoutCategory.Winter, "Backcountry Ski"),
        ["NordicSki"] = new(WorkoutCategory.Winter, "Nordic Ski"),
        ["Snowboard"] = new(WorkoutCategory.Winter, "Snowboard"),
        ["Snowshoe"] = new(WorkoutCategory.Winter, "Snowshoe"),
        ["IceSkate"] = new(WorkoutCategory.Winter, "Ice Skate"),

        // Flexibility
        ["Yoga"] = new(WorkoutCategory.Flexibility, "Yoga"),
        ["Pilates"] = new(WorkoutCategory.Flexibility, "Pilates"),

        // Team Sports
        ["Soccer"] = new(WorkoutCategory.Team, "Soccer"),
        ["Golf"] = new(WorkoutCategory.Team, "Golf"),
    };

    // Apple Health HKWorkoutActivityType → our (Category, ActivityType)
    // Types prefixed with "HKWorkoutActivityType" — we match on the suffix
    private static readonly Dictionary<string, MappedActivity> AppleHealthMap = new(StringComparer.OrdinalIgnoreCase)
    {
        // Cardio
        ["Running"] = new(WorkoutCategory.Cardio, "Run"),
        ["Cycling"] = new(WorkoutCategory.Cardio, "Ride"),
        ["Walking"] = new(WorkoutCategory.Cardio, "Walk"),
        ["Hiking"] = new(WorkoutCategory.Cardio, "Hike"),
        ["Elliptical"] = new(WorkoutCategory.Cardio, "Elliptical"),
        ["StairClimbing"] = new(WorkoutCategory.Cardio, "Stair Stepper"),
        ["Rowing"] = new(WorkoutCategory.Cardio, "Rowing"),
        ["Climbing"] = new(WorkoutCategory.Cardio, "Rock Climbing"),
        ["JumpRope"] = new(WorkoutCategory.Cardio, "Jump Rope"),
        ["HighIntensityIntervalTraining"] = new(WorkoutCategory.Cardio, "HIIT"),
        ["Dance"] = new(WorkoutCategory.Cardio, "Dance"),
        ["StepTraining"] = new(WorkoutCategory.Cardio, "Step Training"),

        // Strength
        ["FunctionalStrengthTraining"] = new(WorkoutCategory.Strength, "Functional Strength"),
        ["TraditionalStrengthTraining"] = new(WorkoutCategory.Strength, "Weight Training"),
        ["CrossTraining"] = new(WorkoutCategory.Strength, "Cross Training"),
        ["CoreTraining"] = new(WorkoutCategory.Strength, "Core Training"),

        // Racket Sports
        ["Badminton"] = new(WorkoutCategory.Racket, "Badminton"),
        ["Tennis"] = new(WorkoutCategory.Racket, "Tennis"),
        ["TableTennis"] = new(WorkoutCategory.Racket, "Table Tennis"),
        ["Pickleball"] = new(WorkoutCategory.Racket, "Pickleball"),
        ["Squash"] = new(WorkoutCategory.Racket, "Squash"),
        ["Racquetball"] = new(WorkoutCategory.Racket, "Racquetball"),

        // Water Sports
        ["Swimming"] = new(WorkoutCategory.Water, "Swim"),
        ["PaddleSports"] = new(WorkoutCategory.Water, "Paddle Sports"),
        ["Sailing"] = new(WorkoutCategory.Water, "Sailing"),
        ["SurfingSports"] = new(WorkoutCategory.Water, "Surfing"),
        ["WaterFitness"] = new(WorkoutCategory.Water, "Water Fitness"),
        ["WaterPolo"] = new(WorkoutCategory.Water, "Water Polo"),
        ["WaterSports"] = new(WorkoutCategory.Water, "Water Sports"),

        // Winter Sports
        ["DownhillSkiing"] = new(WorkoutCategory.Winter, "Alpine Ski"),
        ["CrossCountrySkiing"] = new(WorkoutCategory.Winter, "Nordic Ski"),
        ["Snowboarding"] = new(WorkoutCategory.Winter, "Snowboard"),
        ["SnowSports"] = new(WorkoutCategory.Winter, "Snow Sports"),
        ["SkatingSports"] = new(WorkoutCategory.Winter, "Skating"),

        // Flexibility
        ["Yoga"] = new(WorkoutCategory.Flexibility, "Yoga"),
        ["Pilates"] = new(WorkoutCategory.Flexibility, "Pilates"),
        ["Flexibility"] = new(WorkoutCategory.Flexibility, "Flexibility"),
        ["MindAndBody"] = new(WorkoutCategory.Flexibility, "Mind & Body"),
        ["TaiChi"] = new(WorkoutCategory.Flexibility, "Tai Chi"),

        // Team Sports
        ["Soccer"] = new(WorkoutCategory.Team, "Soccer"),
        ["Basketball"] = new(WorkoutCategory.Team, "Basketball"),
        ["Baseball"] = new(WorkoutCategory.Team, "Baseball"),
        ["AmericanFootball"] = new(WorkoutCategory.Team, "American Football"),
        ["Volleyball"] = new(WorkoutCategory.Team, "Volleyball"),
        ["Hockey"] = new(WorkoutCategory.Team, "Hockey"),
        ["Lacrosse"] = new(WorkoutCategory.Team, "Lacrosse"),
        ["Rugby"] = new(WorkoutCategory.Team, "Rugby"),
        ["Cricket"] = new(WorkoutCategory.Team, "Cricket"),
        ["Handball"] = new(WorkoutCategory.Team, "Handball"),
        ["Golf"] = new(WorkoutCategory.Team, "Golf"),

        // Other
        ["Boxing"] = new(WorkoutCategory.Other, "Boxing"),
        ["Kickboxing"] = new(WorkoutCategory.Other, "Kickboxing"),
        ["MartialArts"] = new(WorkoutCategory.Other, "Martial Arts"),
        ["Wrestling"] = new(WorkoutCategory.Other, "Wrestling"),
        ["Fencing"] = new(WorkoutCategory.Other, "Fencing"),
        ["Archery"] = new(WorkoutCategory.Other, "Archery"),
        ["Bowling"] = new(WorkoutCategory.Other, "Bowling"),
    };

    public static MappedActivity FromStrava(string stravaType)
    {
        return StravaMap.TryGetValue(stravaType, out var mapped)
            ? mapped
            : new MappedActivity(WorkoutCategory.Other, FormatUnknownType(stravaType));
    }

    public static MappedActivity FromAppleHealth(string hkWorkoutActivityType)
    {
        // Strip the "HKWorkoutActivityType" prefix if present
        var suffix = hkWorkoutActivityType.StartsWith("HKWorkoutActivityType", StringComparison.OrdinalIgnoreCase)
            ? hkWorkoutActivityType["HKWorkoutActivityType".Length..]
            : hkWorkoutActivityType;

        return AppleHealthMap.TryGetValue(suffix, out var mapped)
            ? mapped
            : new MappedActivity(WorkoutCategory.Other, FormatUnknownType(suffix));
    }

    public static MappedActivity FromString(string activityType)
    {
        // Try Strava map first, then Apple Health, then default
        if (StravaMap.TryGetValue(activityType, out var stravaMapped))
            return stravaMapped;

        if (AppleHealthMap.TryGetValue(activityType, out var appleMapped))
            return appleMapped;

        return new MappedActivity(WorkoutCategory.Other, FormatUnknownType(activityType));
    }

    private static string FormatUnknownType(string rawType)
    {
        if (string.IsNullOrWhiteSpace(rawType))
            return "Unknown";

        // Insert spaces before uppercase letters for PascalCase strings
        var formatted = System.Text.RegularExpressions.Regex.Replace(rawType, "(?<!^)([A-Z])", " $1");
        return formatted.Trim();
    }
}
