variable "region" {
  description = "AWS region for everything. Cognito, DynamoDB and S3 must all be here."
  type        = string
  default     = "af-south-1"
}

variable "web_origins" {
  description = "Origins the web app is served from. Used for the Cognito callback and logout URLs and for the image bucket's CORS. Add http://localhost:4200 and http://localhost:8080 to sign in from a local run against this real pool."
  type        = list(string)
  default     = ["https://stockflow.khumo.cloud"]

  validation {
    condition     = length(var.web_origins) > 0 && alltrue([for o in var.web_origins : can(regex("^https?://[^/]+$", o))])
    error_message = "Each origin must look like https://host[:port], with no path and no trailing slash."
  }
}

variable "cognito_domain_prefix" {
  description = "Prefix of the hosted sign-in domain (https://<prefix>.auth.<region>.amazoncognito.com). Must be unique across AWS in the region."
  type        = string

  validation {
    condition     = can(regex("^[a-z0-9](?:[a-z0-9-]{0,61}[a-z0-9])?$", var.cognito_domain_prefix))
    error_message = "Use lowercase letters, digits and hyphens only."
  }
}

variable "images_bucket_name" {
  description = "Name of the private product images bucket. Must match S3__BucketName in the Inventory service."
  type        = string
  default     = "stockflow-product-images"
}

variable "protect_data" {
  description = "Guard against accidental deletion: deletion protection on the DynamoDB tables and the user pool, and a bucket that refuses to be destroyed while it holds images. Set to false only to tear down a throwaway environment."
  type        = bool
  default     = true
}

variable "point_in_time_recovery" {
  description = "Continuous backups for the DynamoDB tables (restore to any second in the last 35 days). Small extra cost."
  type        = bool
  default     = true
}
