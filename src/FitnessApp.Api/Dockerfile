FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["FitnessApp.Api/FitnessApp.Api.csproj", "FitnessApp.Api/"]
COPY ["FitnessApp.Core/FitnessApp.Core.csproj", "FitnessApp.Core/"]
COPY ["FitnessApp.Infrastructure/FitnessApp.Infrastructure.csproj", "FitnessApp.Infrastructure/"]
RUN dotnet restore "FitnessApp.Api/FitnessApp.Api.csproj"
COPY . .
WORKDIR "/src/FitnessApp.Api"
RUN dotnet publish -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "FitnessApp.Api.dll"]
