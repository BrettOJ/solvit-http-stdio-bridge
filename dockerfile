###---------- Stage 1: Get the MCP server executable
FROM mcr.microsoft.com/azure-sdk/azure-mcp:latest AS mcp-server


### -------- Stage 2: Build & Publish --------
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src



### Copy project file for restore caching
COPY McpHttpBridge/McpHttpBridge.csproj McpHttpBridge/
RUN dotnet restore McpHttpBridge/McpHttpBridge.csproj

### Copy the rest of the project and publish
COPY McpHttpBridge/ McpHttpBridge/
RUN dotnet publish McpHttpBridge/McpHttpBridge.csproj -c Release -o /app/publish /p:UseAppHost=false

### -------- Stage 3: Runtime --------
FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
WORKDIR /app

RUN apk add --no-cache libc6-compat
### Copy the published output from Stage 1
COPY --from=mcp-server /azuremcpserver /azuremcpserver
COPY --from=build /app/publish ./

### Expose port 8080
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

### Set the entrypoint to run your app
ENTRYPOINT ["dotnet", "McpHttpBridge.dll"]
