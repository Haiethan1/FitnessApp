using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Discord;
using Discord.Net;
using Discord.WebSocket;
using FitnessApp.Core.DTOs;
using FitnessApp.Core.Entities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        var config = new DiscordSocketConfig
        {
            GatewayIntents = GatewayIntents.Guilds | GatewayIntents.GuildMembers | GatewayIntents.MessageContent
        };
        services.AddSingleton(config);
        services.AddSingleton<DiscordSocketClient>(sp => new DiscordSocketClient(sp.GetRequiredService<DiscordSocketConfig>()));

        // Redis
        var redisConnection = context.Configuration["Redis:ConnectionString"] ?? "localhost:6379";
        services.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect(redisConnection));

        // HttpClient for calling the fitness API
        var apiBaseUrl = context.Configuration["Api:BaseUrl"] ?? "http://fitness-api:8080";
        services.AddHttpClient("FitnessApi", client =>
        {
            client.BaseAddress = new Uri(apiBaseUrl);
        });

        services.AddHostedService<BotService>();
    })
    .Build();

await host.RunAsync();

public class BotService : IHostedService
{
    private readonly DiscordSocketClient _client;
    private readonly IConnectionMultiplexer _redis;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ILogger<BotService> _logger;
    private readonly string _botToken;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public BotService(
        DiscordSocketClient client,
        IConnectionMultiplexer redis,
        IHttpClientFactory httpClientFactory,
        ILogger<BotService> logger,
        IHostApplicationLifetime lifetime,
        Microsoft.Extensions.Configuration.IConfiguration configuration)
    {
        _client = client;
        _redis = redis;
        _httpClientFactory = httpClientFactory;
        _logger = logger;
        _botToken = configuration["Discord:BotToken"] ?? throw new InvalidOperationException("Discord:BotToken is required");
    }

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        _client.Log += msg =>
        {
            _logger.LogInformation("[Discord] {Message}", msg.ToString());
            return Task.CompletedTask;
        };

        _client.Ready += OnReady;
        _client.SlashCommandExecuted += OnSlashCommandExecuted;
        _client.ButtonExecuted += OnButtonExecuted;

        await _client.LoginAsync(TokenType.Bot, _botToken);
        await _client.StartAsync();
    }

    public async Task StopAsync(CancellationToken cancellationToken)
    {
        await _client.StopAsync();
    }

    private async Task OnReady()
    {
        _logger.LogInformation("Bot is ready. Connected as {User} to {GuildCount} guild(s)",
            _client.CurrentUser.Username, _client.Guilds.Count);

        // Register slash commands globally
        try
        {
            var connectCommand = new SlashCommandBuilder()
                .WithName("connect")
                .WithDescription("Connect your Strava account to receive workout notifications");

            var channelsCommand = new SlashCommandBuilder()
                .WithName("channels")
                .WithDescription("Manage which channels receive your workout notifications")
                .AddOption(new SlashCommandOptionBuilder()
                    .WithName("add")
                    .WithDescription("Add a channel to receive your workout notifications")
                    .WithType(ApplicationCommandOptionType.SubCommand)
                    .AddOption("channel", ApplicationCommandOptionType.Channel, "The channel to send notifications to", isRequired: true))
                .AddOption(new SlashCommandOptionBuilder()
                    .WithName("remove")
                    .WithDescription("Remove a channel from your workout notifications")
                    .WithType(ApplicationCommandOptionType.SubCommand)
                    .AddOption("channel", ApplicationCommandOptionType.Channel, "The channel to stop sending notifications to", isRequired: true))
                .AddOption(new SlashCommandOptionBuilder()
                    .WithName("list")
                    .WithDescription("List channels receiving your workout notifications")
                    .WithType(ApplicationCommandOptionType.SubCommand));

            var deleteCommand = new SlashCommandBuilder()
                .WithName("delete-account")
                .WithDescription("Delete your account and all associated data");

            await _client.BulkOverwriteGlobalApplicationCommandsAsync(new[]
            {
                connectCommand.Build(),
                channelsCommand.Build(),
                deleteCommand.Build()
            });

            _logger.LogInformation("Slash commands registered");
        }
        catch (HttpException ex)
        {
            _logger.LogError(ex, "Failed to register slash commands");
        }

        // Subscribe to Redis new-workout channel
        var subscriber = _redis.GetSubscriber();
        await subscriber.SubscribeAsync(RedisChannel.Literal("new-workout"), async (_, message) =>
        {
            try
            {
                await HandleNewWorkoutMessage(message!);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error handling new-workout message");
            }
        });

        _logger.LogInformation("Subscribed to Redis 'new-workout' channel");
    }

    private async Task OnSlashCommandExecuted(SocketSlashCommand command)
    {
        try
        {
            switch (command.CommandName)
            {
                case "connect":
                    await HandleConnect(command);
                    break;
                case "channels":
                    await HandleChannels(command);
                    break;
                case "delete-account":
                    await HandleDeleteAccount(command);
                    break;
                default:
                    await command.RespondAsync("Unknown command.", ephemeral: true);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling slash command {Command}", command.CommandName);
            try
            {
                await command.RespondAsync("An error occurred. Please try again later.", ephemeral: true);
            }
            catch { /* Already responded */ }
        }
    }

    private async Task HandleConnect(SocketSlashCommand command)
    {
        await command.DeferAsync(ephemeral: true);

        var http = _httpClientFactory.CreateClient("FitnessApi");
        var discordId = command.User.Id.ToString();
        var username = command.User.Username;

        // Ensure user exists
        var createResponse = await http.PostAsJsonAsync("/api/discord/users", new { discordId, username });
        if (!createResponse.IsSuccessStatusCode)
        {
            await command.FollowupAsync("Failed to register your account. Please try again.", ephemeral: true);
            return;
        }

        // Get OAuth URL
        var oauthResponse = await http.GetAsync($"/api/discord/oauth-url?discordId={discordId}");
        if (!oauthResponse.IsSuccessStatusCode)
        {
            await command.FollowupAsync("Failed to generate Strava link. Please try again.", ephemeral: true);
            return;
        }

        var oauthResult = await oauthResponse.Content.ReadFromJsonAsync<OAuthUrlResponse>(JsonOptions);

        var embed = new EmbedBuilder()
            .WithTitle("Connect Strava")
            .WithDescription($"[Click here to connect your Strava account]({oauthResult!.Url})")
            .WithColor(Color.Orange)
            .WithFooter("This link is unique to you — do not share it.")
            .Build();

        await command.FollowupAsync(embed: embed, ephemeral: true);
    }

    private async Task HandleChannels(SocketSlashCommand command)
    {
        var subCommand = command.Data.Options.First();
        switch (subCommand.Name)
        {
            case "add":
                await HandleChannelAdd(command, subCommand);
                break;
            case "remove":
                await HandleChannelRemove(command, subCommand);
                break;
            case "list":
                await HandleChannelList(command);
                break;
        }
    }

    private async Task HandleChannelAdd(SocketSlashCommand command, SocketSlashCommandDataOption subCommand)
    {
        await command.DeferAsync(ephemeral: true);

        var channel = (SocketGuildChannel)subCommand.Options.First().Value;
        var http = _httpClientFactory.CreateClient("FitnessApi");
        var discordId = command.User.Id.ToString();

        // Ensure user exists
        await http.PostAsJsonAsync("/api/discord/users", new { discordId, username = command.User.Username });

        var response = await http.PostAsJsonAsync("/api/discord/channel-mappings", new
        {
            discordUserId = discordId,
            guildId = command.GuildId?.ToString() ?? "",
            channelId = channel.Id.ToString()
        });

        if (response.IsSuccessStatusCode)
        {
            await command.FollowupAsync($"Workout notifications will now be sent to <#{channel.Id}>.", ephemeral: true);
        }
        else
        {
            var error = await response.Content.ReadAsStringAsync();
            _logger.LogWarning("Failed to add channel mapping: {Error}", error);
            await command.FollowupAsync("Failed to add channel. You may have already added it.", ephemeral: true);
        }
    }

    private async Task HandleChannelRemove(SocketSlashCommand command, SocketSlashCommandDataOption subCommand)
    {
        await command.DeferAsync(ephemeral: true);

        var channel = (SocketGuildChannel)subCommand.Options.First().Value;
        var http = _httpClientFactory.CreateClient("FitnessApi");
        var discordId = command.User.Id.ToString();

        // Get current mappings to find the right one
        var listResponse = await http.GetAsync($"/api/discord/channel-mappings?discordUserId={discordId}");
        if (!listResponse.IsSuccessStatusCode)
        {
            await command.FollowupAsync("Failed to fetch your channel mappings.", ephemeral: true);
            return;
        }

        var mappings = await listResponse.Content.ReadFromJsonAsync<List<ChannelMappingResponse>>(JsonOptions);
        var mapping = mappings?.FirstOrDefault(m => m.ChannelId == channel.Id.ToString() && m.GuildId == command.GuildId?.ToString());

        if (mapping is null)
        {
            await command.FollowupAsync($"<#{channel.Id}> is not in your notification channels.", ephemeral: true);
            return;
        }

        var deleteResponse = await http.DeleteAsync($"/api/discord/channel-mappings/{mapping.Id}");
        if (deleteResponse.IsSuccessStatusCode)
        {
            await command.FollowupAsync($"<#{channel.Id}> will no longer receive your workout notifications.", ephemeral: true);
        }
        else
        {
            await command.FollowupAsync("Failed to remove channel mapping.", ephemeral: true);
        }
    }

    private async Task HandleChannelList(SocketSlashCommand command)
    {
        await command.DeferAsync(ephemeral: true);

        var http = _httpClientFactory.CreateClient("FitnessApi");
        var discordId = command.User.Id.ToString();

        var response = await http.GetAsync($"/api/discord/channel-mappings?discordUserId={discordId}");
        if (!response.IsSuccessStatusCode)
        {
            await command.FollowupAsync("Failed to fetch your channel mappings.", ephemeral: true);
            return;
        }

        var mappings = await response.Content.ReadFromJsonAsync<List<ChannelMappingResponse>>(JsonOptions);

        if (mappings is null || mappings.Count == 0)
        {
            await command.FollowupAsync("You have no channels configured. Use `/channels add` to get started.", ephemeral: true);
            return;
        }

        // Filter to current guild if in a guild
        var guildMappings = command.GuildId.HasValue
            ? mappings.Where(m => m.GuildId == command.GuildId.Value.ToString()).ToList()
            : mappings;

        if (!guildMappings.Any())
        {
            await command.FollowupAsync("You have no channels configured in this server. Use `/channels add` to get started.", ephemeral: true);
            return;
        }

        var channelList = string.Join("\n", guildMappings.Select(m => $"• <#{m.ChannelId}>"));

        var embed = new EmbedBuilder()
            .WithTitle("Your Notification Channels")
            .WithDescription(channelList)
            .WithColor(Color.Blue)
            .Build();

        await command.FollowupAsync(embed: embed, ephemeral: true);
    }

    private async Task HandleDeleteAccount(SocketSlashCommand command)
    {
        var embed = new EmbedBuilder()
            .WithTitle("Delete Account")
            .WithDescription("This will permanently delete your account and **all** associated data (workouts, Strava connection, channel mappings). This cannot be undone.")
            .WithColor(Color.Red)
            .Build();

        var buttons = new ComponentBuilder()
            .WithButton("Yes, delete everything", "confirm-delete", ButtonStyle.Danger)
            .WithButton("Cancel", "cancel-delete", ButtonStyle.Secondary)
            .Build();

        await command.RespondAsync(embed: embed, components: buttons, ephemeral: true);
    }

    private async Task OnButtonExecuted(SocketMessageComponent component)
    {
        switch (component.Data.CustomId)
        {
            case "confirm-delete":
                await HandleConfirmDelete(component);
                break;
            case "cancel-delete":
                await component.UpdateAsync(msg =>
                {
                    msg.Embed = new EmbedBuilder()
                        .WithTitle("Cancelled")
                        .WithDescription("Your account was **not** deleted.")
                        .WithColor(Color.Green)
                        .Build();
                    msg.Components = new ComponentBuilder().Build();
                });
                break;
        }
    }

    private async Task HandleConfirmDelete(SocketMessageComponent component)
    {
        var http = _httpClientFactory.CreateClient("FitnessApi");
        var discordId = component.User.Id.ToString();

        var response = await http.DeleteAsync($"/api/discord/users/{discordId}");

        if (response.IsSuccessStatusCode)
        {
            await component.UpdateAsync(msg =>
            {
                msg.Embed = new EmbedBuilder()
                    .WithTitle("Account Deleted")
                    .WithDescription("Your account and all associated data have been permanently deleted.")
                    .WithColor(Color.DarkGrey)
                    .Build();
                msg.Components = new ComponentBuilder().Build();
            });
        }
        else
        {
            await component.UpdateAsync(msg =>
            {
                msg.Embed = new EmbedBuilder()
                    .WithTitle("Error")
                    .WithDescription("Failed to delete your account. Please try again later.")
                    .WithColor(Color.Red)
                    .Build();
                msg.Components = new ComponentBuilder().Build();
            });
        }
    }

    private async Task HandleNewWorkoutMessage(string message)
    {
        NewWorkoutMessage? workout;
        try
        {
            workout = JsonSerializer.Deserialize<NewWorkoutMessage>(message, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to deserialize new-workout message");
            return;
        }

        if (workout is null || workout.Channels.Count == 0)
        {
            _logger.LogDebug("No channels to notify for workout {WorkoutId}", workout?.WorkoutId);
            return;
        }

        var embed = BuildWorkoutEmbed(workout);

        foreach (var target in workout.Channels)
        {
            try
            {
                var guild = _client.GetGuild(ulong.Parse(target.GuildId));
                if (guild is null)
                {
                    _logger.LogWarning("Guild {GuildId} not found, skipping", target.GuildId);
                    continue;
                }

                var channel = guild.GetTextChannel(ulong.Parse(target.ChannelId));
                if (channel is null)
                {
                    _logger.LogWarning("Channel {ChannelId} not found in guild {GuildId}, skipping", target.ChannelId, target.GuildId);
                    continue;
                }

                await channel.SendMessageAsync(embed: embed);
                _logger.LogInformation("Sent workout notification to {GuildName}/#{ChannelName}", guild.Name, channel.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send notification to guild {GuildId} channel {ChannelId}", target.GuildId, target.ChannelId);
            }
        }
    }

    private static Embed BuildWorkoutEmbed(NewWorkoutMessage workout)
    {
        var color = workout.Category switch
        {
            WorkoutCategory.Cardio => Color.Red,
            WorkoutCategory.Strength => Color.DarkBlue,
            WorkoutCategory.Racket => Color.Green,
            WorkoutCategory.Water => Color.Blue,
            WorkoutCategory.Winter => Color.LighterGrey,
            WorkoutCategory.Flexibility => Color.Purple,
            WorkoutCategory.Team => Color.Gold,
            _ => Color.Default
        };

        var source = workout.Source switch
        {
            WorkoutSource.Strava => "Strava",
            WorkoutSource.AppleHealth => "Apple Health",
            WorkoutSource.GPX => "GPX Import",
            WorkoutSource.CSV => "CSV Import",
            _ => "Unknown"
        };

        var builder = new EmbedBuilder()
            .WithTitle($"{workout.ActivityType} — {source}")
            .WithColor(color)
            .WithTimestamp(workout.StartDate)
            .WithFooter($"Source: {source}");

        // Duration
        var duration = TimeSpan.FromSeconds(workout.DurationSeconds);
        builder.AddField("Duration", duration.TotalHours >= 1
            ? $"{(int)duration.TotalHours}h {duration.Minutes}m {duration.Seconds}s"
            : $"{duration.Minutes}m {duration.Seconds}s", inline: true);

        // Distance
        if (workout.DistanceMeters.HasValue && workout.DistanceMeters > 0)
        {
            var km = workout.DistanceMeters.Value / 1000.0;
            var mi = km * 0.621371;
            builder.AddField("Distance", $"{km:F2} km ({mi:F2} mi)", inline: true);
        }

        // Elevation
        if (workout.ElevationGainMeters.HasValue && workout.ElevationGainMeters > 0)
        {
            var ft = workout.ElevationGainMeters.Value * 3.28084;
            builder.AddField("Elevation", $"{workout.ElevationGainMeters.Value:F0} m ({ft:F0} ft)", inline: true);
        }

        // Heart rate
        if (workout.AvgHeartRate.HasValue)
        {
            var hrText = workout.MaxHeartRate.HasValue
                ? $"{workout.AvgHeartRate} avg / {workout.MaxHeartRate} max bpm"
                : $"{workout.AvgHeartRate} avg bpm";
            builder.AddField("Heart Rate", hrText, inline: true);
        }

        // Calories
        if (workout.CaloriesBurned.HasValue && workout.CaloriesBurned > 0)
        {
            builder.AddField("Calories", $"{workout.CaloriesBurned} kcal", inline: true);
        }

        return builder.Build();
    }
}

// Response DTOs for API calls
public record OAuthUrlResponse(string Url);

public record ChannelMappingResponse(
    Guid Id,
    string GuildId,
    string ChannelId,
    DateTime CreatedAt);
