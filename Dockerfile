# Multi-stage Docker build for RestaurantManagement (ASP.NET Core 10 MVC)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY RestaurantManagement/RestaurantManagement.csproj RestaurantManagement/
RUN dotnet restore RestaurantManagement/RestaurantManagement.csproj

COPY RestaurantManagement/ RestaurantManagement/
RUN dotnet publish RestaurantManagement/RestaurantManagement.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Fonts required for QuestPDF invoice generation on Linux
RUN apt-get update && apt-get install -y --no-install-recommends \
    fontconfig \
    libfontconfig1 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://+:${PORT:-8080} dotnet RestaurantManagement.dll"]
