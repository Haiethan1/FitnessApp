FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["FitnessApp.Discord/FitnessApp.Discord.csproj", "FitnessApp.Discord/"]
COPY ["FitnessApp.Core/FitnessApp.Core.csproj", "FitnessApp.Core/"]
RUN dotnet restore "FitnessApp.Discord/FitnessApp.Discord.csproj"
COPY . .
WORKDIR "/src/FitnessApp.Discord"
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "FitnessApp.Discord.dll"]
