# Этап 1: сборка и публикация API
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY OnlineCourses.sln .
COPY src/OnlineCourses.Data/OnlineCourses.Data.csproj src/OnlineCourses.Data/
COPY src/OnlineCourses.Api/OnlineCourses.Api.csproj src/OnlineCourses.Api/
RUN dotnet restore src/OnlineCourses.Api/OnlineCourses.Api.csproj
COPY src ./src
RUN dotnet publish src/OnlineCourses.Api -c Release -o /app --no-restore

# Этап 2: только среда выполнения ASP.NET Core
FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "OnlineCourses.Api.dll"]
