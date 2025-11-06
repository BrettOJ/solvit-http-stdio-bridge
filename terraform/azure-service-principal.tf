// Terraform configuration to create an Azure Entra ID Application (app registration),
// an Enterprise Application (service principal) and a service principal password (client secret).
// Outputs expose the client id and the client secret (marked sensitive).

terraform {
	required_providers {
		azuread = {
			source  = "hashicorp/azuread"
			# Choose a version compatible with your environment; update as needed
			version = ">= 2.0"
		}
		random = {
			source  = "hashicorp/random"
			version = ">= 3.0"
		}
        azurerm = {
			source  = "hashicorp/azurerm"
			version = "4.51.0"
		}
	}
}

provider "azurerm" {
    tenant_id                  = "f3c9952d-3ea5-4539-bd9a-7e1093f8a1b6" #konjur tenant id
    subscription_id            = "95328200-66a3-438f-9641-aeeb101e5e37"
    features {}
}

// Variables
variable "application_name" {
	type        = string
	description = "Display name for the Entra app registration"
	default     = "solvit-http-bridge-app"
}

variable "secret_length" {
	type        = number
	description = "Length of the generated client secret"
	default     = 32
}

variable "secret_expiration_hours" {
	type        = number
	description = "Lifetime of the client secret in hours (relative)"
	default     = 8760 // 1 year
}
data "azurerm_client_config" "current" {}
data "azurerm_subscription" "primary" {}

// Create the App Registration (Entra application)
resource "azuread_application" "this" {
	display_name = var.application_name
}

// Create the Enterprise Application (service principal) tied to the application
resource "azuread_service_principal" "this" {
	client_id = azuread_application.this.client_id
}

// Find the built-in Reader role definition at subscription scope
data "azurerm_role_definition" "reader" {
	name  = "Reader"
	scope = data.azurerm_subscription.primary.id
}

// Random UUID for role assignment name
resource "random_uuid" "role_assignment" {}

// Assign the Reader role to the service principal at the subscription scope
resource "azurerm_role_assignment" "sp_reader" {
	name               = random_uuid.role_assignment.result
	scope              = data.azurerm_subscription.primary.id
	role_definition_id = data.azurerm_role_definition.reader.id
	principal_id       = azuread_service_principal.this.object_id
}

// Generate a random client secret
resource "random_password" "client_secret" {
	length  = var.secret_length
	special = true
}

// Create the service principal password (client secret) using the generated value
resource "azuread_service_principal_password" "this" {
	service_principal_id = azuread_service_principal.this.id
	#value                = random_password.client_secret.result
	# end_date_relative is deprecated in some provider versions; set explicit end_date if needed
}

// Outputs
output "client_id" {
	description = "The application (client) id for the created app registration"
	value       = azuread_application.this.client_id
}

output "client_secret" {
	description = "The generated client secret (service principal password). Sensitive."
	value       = random_password.client_secret.result
	sensitive   = true
}

