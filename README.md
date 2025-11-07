# Solvit HTTP-STDIO Bridge

A .NET-based HTTP-to-STDIO bridge solution for Model Context Protocol (MCP) servers, enabling HTTP clients to communicate with MCP servers that use STDIO transport.

## Overview

This solution provides a bridge that allows HTTP clients to interact with MCP servers that communicate via STDIO (Standard Input/Output). The bridge translates HTTP requests to STDIO messages and vice versa, enabling web applications and HTTP-based tools to work with MCP servers seamlessly.

## Architecture

The solution consists of:

- **McpHttpBridge**: The main .NET application that implements the HTTP-to-STDIO bridge
- **Docker Support**: Containerization for easy deployment
- **Terraform Infrastructure**: Azure infrastructure provisioning scripts

## Project Structure

├── McpHttpBridge/ # Main .NET application
│ ├── Program.cs # Application entry point
│ ├── McpHttpBridge.csproj # Project file
│ ├── appsettings.json # Application configuration
│ ├── appsettings.Development.json # Development configuration
│ ├── McpHttpBridge.http # HTTP test requests
│ └── Properties/
│ └── launchSettings.json # Launch configuration
├── terraform/ # Infrastructure as Code
│ └── azure-service-principal.tf # Azure service principal setup
├── docker-compose.yml # Docker composition
├── dockerfile # Docker image definition
└── solvit-http-stdio-bridge.sln # Visual Studio solution file

## Features

- **HTTP-to-STDIO Bridge**: Seamless translation between HTTP requests and STDIO communication
- **MCP Protocol Support**: Full compatibility with Model Context Protocol specifications
- **RESTful API**: HTTP endpoints for easy integration with web applications
- **Docker Support**: Containerized deployment for consistent environments
- **Azure Integration**: Terraform scripts for Azure cloud deployment
- **Development Tools**: Configured for easy debugging and testing

## Getting Started

### Prerequisites

- .NET 10.0 or later
- Docker (optional, for containerized deployment)
- Terraform (optional, for Azure deployment)

### Local Development

1. **Clone the repository:**
   ```bash
   git clone https://github.com/BrettOJ/solvit-http-stdio-bridge.git
   cd solvit-http-stdio-bridge
   ```


2 Run the application: 
```
cd McpHttpBridge
dotnet run
```

Test the API:
Use the provided McpHttpBridge.http file in VS Code with the REST Client extension, or use any HTTP client to test the endpoints.

Docker Deployment
Build and run with Docker Compose:

```
docker-compose up --build
```
Or build and run manually:

```
docker build -t solvit-http-stdio-bridge .
docker run -p 8080:8080 solvit-http-stdio-bridge
```
### Configuration
Application Settings
Configure the application through appsettings.json:

```
{
  "Logging": {
    "LogLevel": {
      "Default": "Information",
      "Microsoft.AspNetCore": "Warning"
    }
  },
  "AllowedHosts": "*"
}
```
Environment Variables
The following environment variables can be used to configure the application:

ASPNETCORE_ENVIRONMENT: Set the environment (Development, Production)
ASPNETCORE_URLS: Configure the URLs the application listens on
MCP_SERVER_PATH: Path to the MCP server executable (if applicable)
API Endpoints
The bridge exposes RESTful endpoints that correspond to MCP protocol operations:

Health Check
GET /health - Application health status
MCP Operations
POST /mcp/tools - Execute MCP tools
GET /mcp/tools - List available tools
POST /mcp/resources - Access MCP resources
GET /mcp/resources - List available resources
Note: Specific endpoint documentation will depend on the MCP server being bridged.

Azure Deployment
Prerequisites
Azure CLI installed and configured
Terraform installed
Azure subscription with appropriate permissions

Deployment Steps

1 - Initialize Terraform:
```
cd terraform
terraform init
```

2 - Plan the deployment:

```
terraform plan
```
3 - Apply the infrastructure:

```
terraform apply
```

The Terraform configuration will set up:

Azure Service Principal for authentication
Required Azure resources for hosting the application
Development
IDE Support
The solution is optimized for:

Visual Studio 2022
Visual Studio Code
JetBrains Rider
Launch Profiles
The launchSettings.json includes profiles for:

IIS Express
Self-hosted Kestrel server
Docker
Testing
Use the included McpHttpBridge.http file for manual testing of HTTP endpoints.

MCP Protocol Integration
This bridge implements the Model Context Protocol (MCP) specification, providing:

Transport Layer: HTTP-to-STDIO translation
Message Routing: Proper routing of MCP messages between HTTP clients and STDIO servers
Error Handling: Comprehensive error handling and logging
Authentication: Support for MCP authentication mechanisms
Logging and Monitoring
The application uses structured logging with:

Console output for development
File logging (configurable)
Application Insights integration (when deployed to Azure)
Contributing
Fork the repository
Create a feature branch (git checkout -b feature/amazing-feature)
Commit your changes (git commit -m 'Add some amazing feature')
Push to the branch (git push origin feature/amazing-feature)
Open a Pull Request
Troubleshooting
Common Issues
Port conflicts: Ensure the configured ports are available
MCP server connectivity: Verify the MCP server is running and accessible
Docker issues: Check Docker daemon is running and ports are properly exposed
Debugging
Enable detailed logging by setting the log level to Debug in appsettings.json:

```
{
  "Logging": {
    "LogLevel": {
      "Default": "Debug"
    }
  }
}
```
### License
This project is licensed under the MIT License - see the LICENSE file for details.

Support
For support and questions:

Create an issue in the GitHub repository
Contact the maintainer: BrettOJ
Related Projects
Model Context Protocol (MCP) - Official MCP specification and SDKs
Azure MCP Server - Azure-specific MCP server implementation
Note: This bridge enables HTTP clients to work with MCP servers seamlessly, making it easier to integrate MCP capabilities into web applications and HTTP-based tools.

