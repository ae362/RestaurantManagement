# Cloud Deployment Guide

This repository can be deployed live using **either** option below:

## Option A — Free .NET 10 + SQL Server Hosting (MonsterASP.NET)
1. Create a free account on [MonsterASP.NET](https://www.monsterasp.net/).
2. Provision a free SQL Server database and copy its connection string.
3. Set the connection string environment variable `ConnectionStrings__DefaultConnection` (or update your host `appsettings.Production.json`).
4. Publish via Visual Studio Web Deploy or `dotnet publish RestaurantManagement/RestaurantManagement.csproj -c Release`.
5. On first startup, `Program.cs` automatically runs EF Core migrations (`MigrateAsync`) and seeds demo staff, dishes, and floor tables (`DbSeeder`).

## Option B — Docker Container (Render / Railway / Azure Container Apps)
Build and run with the included root `Dockerfile` and pass your SQL Server connection string via environment variable:

```bash
docker build -t restaurant-management .
docker run -p 8080:8080 -e ConnectionStrings__DefaultConnection="<YOUR_SQL_SERVER_CONNECTION_STRING>" restaurant-management
```
